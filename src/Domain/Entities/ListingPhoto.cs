namespace CarnevalleNegocios.Domain.Entities;

public class ListingPhoto : BaseEntity
{
    public int ListingId { get; set; }

    public Listing Listing { get; set; } = null!;

    public string ThumbnailName { get; set; } = string.Empty;

    public string MediumName { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}
