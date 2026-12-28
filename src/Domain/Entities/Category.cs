namespace CarnevalleNegocios.Domain.Entities;

public class Category : BaseAuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Icon { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public List<AttributeDefinition> Attributes { get; private set; } = [];

    public List<Listing> Listings { get; private set; } = [];
}
