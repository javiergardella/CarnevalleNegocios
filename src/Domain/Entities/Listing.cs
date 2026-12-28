namespace CarnevalleNegocios.Domain.Entities;

public class Listing : BaseAuditableEntity
{
    public string Title { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public string Description { get; set; } = string.Empty;

    public decimal? Price { get; set; }

    public Currency Currency { get; set; }

    public string? PriceNote { get; set; }

    public string Location { get; set; } = string.Empty;

    public ListingStatus Status { get; set; }

    public bool IsFeatured { get; set; }

    public List<ListingAttributeValue> AttributeValues { get; private set; } = [];

    public List<ListingPhoto> Photos { get; private set; } = [];
}
