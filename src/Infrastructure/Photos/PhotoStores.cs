using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using CarnevalleNegocios.Application.Common.Interfaces;
using SkiaSharp;

namespace CarnevalleNegocios.Infrastructure.Photos;

public abstract class PhotoStore : IPhotoStore
{
    public const int MediumSize = 1600;
    public const int ThumbnailSize = 640;
    public const string ContentType = "image/jpeg";

    public async Task<StoredPhoto?> SaveAsync(Stream content, CancellationToken cancellationToken)
    {
        using var source = new MemoryStream();

        await content.CopyToAsync(source, cancellationToken);

        using var data = SKData.CreateCopy(source.GetBuffer().AsSpan(0, (int)source.Length));
        using var codec = SKCodec.Create(data);

        if (codec is null)
        {
            return null;
        }

        using var decoded = SKBitmap.Decode(codec);

        if (decoded is null)
        {
            return null;
        }

        using var image = Normalise(decoded, codec.EncodedOrigin);

        var id = Guid.NewGuid().ToString("N");
        var stored = new StoredPhoto($"{id}-t.jpg", $"{id}-m.jpg");

        await WriteResizedAsync(image, MediumSize, stored.MediumName, cancellationToken);
        await WriteResizedAsync(image, ThumbnailSize, stored.ThumbnailName, cancellationToken);

        return stored;
    }

    public abstract Task<Stream?> OpenReadAsync(string name, CancellationToken cancellationToken);

    public abstract Task DeleteAsync(IEnumerable<string> names, CancellationToken cancellationToken);

    protected abstract Task WriteAsync(string name, Stream content, CancellationToken cancellationToken);

    private static SKBitmap Normalise(SKBitmap source, SKEncodedOrigin origin)
    {
        var swapped = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var result = new SKBitmap(new SKImageInfo(swapped ? source.Height : source.Width, swapped ? source.Width : source.Height, SKColorType.Rgba8888, SKAlphaType.Opaque));

        using var canvas = new SKCanvas(result);

        canvas.Clear(SKColors.White);

        switch (origin)
        {
            case SKEncodedOrigin.BottomRight or SKEncodedOrigin.BottomLeft:
                canvas.RotateDegrees(180, result.Width / 2f, result.Height / 2f);
                break;
            case SKEncodedOrigin.RightTop or SKEncodedOrigin.LeftTop:
                canvas.Translate(result.Width, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.LeftBottom or SKEncodedOrigin.RightBottom:
                canvas.Translate(0, result.Height);
                canvas.RotateDegrees(270);
                break;
        }

        using var snapshot = SKImage.FromBitmap(source);

        canvas.DrawImage(snapshot, 0, 0, SKSamplingOptions.Default);

        return result;
    }

    private async Task WriteResizedAsync(SKBitmap image, int maxSize, string name, CancellationToken cancellationToken)
    {
        var scale = Math.Min(1d, (double)maxSize / Math.Max(image.Width, image.Height));
        var size = new SKImageInfo(
            Math.Max(1, (int)Math.Round(image.Width * scale)),
            Math.Max(1, (int)Math.Round(image.Height * scale)),
            SKColorType.Rgba8888,
            SKAlphaType.Opaque);

        using var resized = scale < 1d
            ? image.Resize(size, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
            : image.Copy();

        using var buffer = new MemoryStream();

        resized.Encode(buffer, SKEncodedImageFormat.Jpeg, 82);

        buffer.Position = 0;

        await WriteAsync(name, buffer, cancellationToken);
    }
}

public class FileSystemPhotoStore : PhotoStore
{
    private readonly string _root;

    public FileSystemPhotoStore(string root)
    {
        _root = root;
    }

    public override Task<Stream?> OpenReadAsync(string name, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_root, name);

        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;

        return Task.FromResult(stream);
    }

    public override Task DeleteAsync(IEnumerable<string> names, CancellationToken cancellationToken)
    {
        foreach (var name in names)
        {
            File.Delete(Path.Combine(_root, name));
        }

        return Task.CompletedTask;
    }

    protected override async Task WriteAsync(string name, Stream content, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_root);

        await using var file = new FileStream(Path.Combine(_root, name), FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);

        await content.CopyToAsync(file, cancellationToken);
    }
}

public class AzureBlobPhotoStore : PhotoStore
{
    private readonly BlobContainerClient _container;
    private readonly SemaphoreSlim _initialising = new(1, 1);
    private bool _initialised;

    public AzureBlobPhotoStore(BlobContainerClient container)
    {
        _container = container;
    }

    public override async Task<Stream?> OpenReadAsync(string name, CancellationToken cancellationToken)
    {
        try
        {
            return await _container.GetBlobClient(name).OpenReadAsync(cancellationToken: cancellationToken);
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return null;
        }
    }

    public override async Task DeleteAsync(IEnumerable<string> names, CancellationToken cancellationToken)
    {
        foreach (var name in names)
        {
            await _container.DeleteBlobIfExistsAsync(name, cancellationToken: cancellationToken);
        }
    }

    protected override async Task WriteAsync(string name, Stream content, CancellationToken cancellationToken)
    {
        await EnsureContainerAsync(cancellationToken);

        await _container.GetBlobClient(name).UploadAsync(
            content,
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = ContentType } },
            cancellationToken);
    }

    private async Task EnsureContainerAsync(CancellationToken cancellationToken)
    {
        if (_initialised)
        {
            return;
        }

        await _initialising.WaitAsync(cancellationToken);

        try
        {
            if (!_initialised)
            {
                await _container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
                _initialised = true;
            }
        }
        finally
        {
            _initialising.Release();
        }
    }
}
