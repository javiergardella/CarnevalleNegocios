using CarnevalleNegocios.Application.Common.Exceptions;
using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Application.Common.Security;
using CarnevalleNegocios.Domain.Entities;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Listings.Commands.ListingPhotos;

public record PhotoUpload(string FileName, long Length, Stream Content);

[Authorize(Permissions = Permissions.ManageListings)]
public record AddListingPhotosCommand(int ListingId, IReadOnlyList<PhotoUpload> Files) : IRequest<IReadOnlyCollection<ListingPhotoDto>>;

public class AddListingPhotosCommandValidator : AbstractValidator<AddListingPhotosCommand>
{
    public const int MaxFiles = 20;
    public const long MaxFileLength = 15 * 1024 * 1024;

    public AddListingPhotosCommandValidator()
    {
        RuleFor(v => v.Files)
            .NotEmpty()
            .WithMessage("Seleccioná al menos una foto.")
            .Must(files => files.Count <= MaxFiles)
            .WithMessage($"Se pueden subir hasta {MaxFiles} fotos por vez.")
            .Must(files => files.All(f => f.Length <= MaxFileLength))
            .WithMessage("Cada foto puede pesar hasta 15 MB.");
    }
}

public class AddListingPhotosCommandHandler : IRequestHandler<AddListingPhotosCommand, IReadOnlyCollection<ListingPhotoDto>>
{
    public const int MaxPhotosPerListing = 30;

    private readonly IApplicationDbContext _context;
    private readonly IPhotoStore _photoStore;

    public AddListingPhotosCommandHandler(IApplicationDbContext context, IPhotoStore photoStore)
    {
        _context = context;
        _photoStore = photoStore;
    }

    public async Task<IReadOnlyCollection<ListingPhotoDto>> Handle(AddListingPhotosCommand request, CancellationToken cancellationToken)
    {
        var listing = await _context.Listings
            .Include(l => l.Photos)
            .FirstOrDefaultAsync(l => l.Id == request.ListingId, cancellationToken);

        Guard.Against.NotFound(request.ListingId, listing);

        if (listing.Photos.Count + request.Files.Count > MaxPhotosPerListing)
        {
            throw ValidationFailures.For(nameof(request.Files), $"Una publicación admite hasta {MaxPhotosPerListing} fotos.");
        }

        var stored = new List<StoredPhoto>();

        foreach (var file in request.Files)
        {
            var photo = await _photoStore.SaveAsync(file.Content, cancellationToken);

            if (photo is null)
            {
                await _photoStore.DeleteAsync(stored.SelectMany(p => new[] { p.ThumbnailName, p.MediumName }), cancellationToken);

                throw ValidationFailures.For(nameof(request.Files), $"\"{file.FileName}\" no es una imagen válida.");
            }

            stored.Add(photo);
        }

        var order = listing.Photos.Count == 0 ? 0 : listing.Photos.Max(p => p.SortOrder) + 1;

        foreach (var photo in stored)
        {
            listing.Photos.Add(new ListingPhoto
            {
                ThumbnailName = photo.ThumbnailName,
                MediumName = photo.MediumName,
                SortOrder = order++
            });
        }

        await _context.SaveChangesAsync(cancellationToken);

        return ListingMapper.ToPhotos(listing.Photos);
    }
}

[Authorize(Permissions = Permissions.ManageListings)]
public record ReorderListingPhotosCommand(int ListingId, IReadOnlyList<int> PhotoIds) : IRequest<IReadOnlyCollection<ListingPhotoDto>>;

public class ReorderListingPhotosCommandHandler : IRequestHandler<ReorderListingPhotosCommand, IReadOnlyCollection<ListingPhotoDto>>
{
    private readonly IApplicationDbContext _context;

    public ReorderListingPhotosCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyCollection<ListingPhotoDto>> Handle(ReorderListingPhotosCommand request, CancellationToken cancellationToken)
    {
        var listing = await _context.Listings
            .Include(l => l.Photos)
            .FirstOrDefaultAsync(l => l.Id == request.ListingId, cancellationToken);

        Guard.Against.NotFound(request.ListingId, listing);

        var positions = request.PhotoIds
            .Select((id, index) => new { id, index })
            .GroupBy(x => x.id)
            .ToDictionary(g => g.Key, g => g.First().index);

        var ordered = listing.Photos
            .OrderBy(p => positions.TryGetValue(p.Id, out var index) ? index : positions.Count + p.SortOrder)
            .ThenBy(p => p.Id)
            .ToList();

        for (var order = 0; order < ordered.Count; order++)
        {
            ordered[order].SortOrder = order;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return ListingMapper.ToPhotos(listing.Photos);
    }
}

[Authorize(Permissions = Permissions.ManageListings)]
public record DeleteListingPhotoCommand(int ListingId, int PhotoId) : IRequest<IReadOnlyCollection<ListingPhotoDto>>;

public class DeleteListingPhotoCommandHandler : IRequestHandler<DeleteListingPhotoCommand, IReadOnlyCollection<ListingPhotoDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IPhotoStore _photoStore;

    public DeleteListingPhotoCommandHandler(IApplicationDbContext context, IPhotoStore photoStore)
    {
        _context = context;
        _photoStore = photoStore;
    }

    public async Task<IReadOnlyCollection<ListingPhotoDto>> Handle(DeleteListingPhotoCommand request, CancellationToken cancellationToken)
    {
        var listing = await _context.Listings
            .Include(l => l.Photos)
            .FirstOrDefaultAsync(l => l.Id == request.ListingId, cancellationToken);

        Guard.Against.NotFound(request.ListingId, listing);

        var photo = listing.Photos.FirstOrDefault(p => p.Id == request.PhotoId);

        Guard.Against.NotFound(request.PhotoId, photo);

        listing.Photos.Remove(photo);
        _context.ListingPhotos.Remove(photo);

        var order = 0;

        foreach (var remaining in listing.Photos.OrderBy(p => p.SortOrder).ThenBy(p => p.Id))
        {
            remaining.SortOrder = order++;
        }

        await _context.SaveChangesAsync(cancellationToken);

        await _photoStore.DeleteAsync([photo.ThumbnailName, photo.MediumName], cancellationToken);

        return ListingMapper.ToPhotos(listing.Photos);
    }
}
