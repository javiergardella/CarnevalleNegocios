namespace CarnevalleNegocios.Application.Common.Interfaces;

public record StoredPhoto(string ThumbnailName, string MediumName);

public interface IPhotoStore
{
    Task<StoredPhoto?> SaveAsync(Stream content, CancellationToken cancellationToken);

    Task<Stream?> OpenReadAsync(string name, CancellationToken cancellationToken);

    Task DeleteAsync(IEnumerable<string> names, CancellationToken cancellationToken);
}
