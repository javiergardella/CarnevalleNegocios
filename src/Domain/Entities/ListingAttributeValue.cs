namespace CarnevalleNegocios.Domain.Entities;

public class ListingAttributeValue : BaseEntity
{
    public int ListingId { get; set; }

    public Listing Listing { get; set; } = null!;

    public int AttributeDefinitionId { get; set; }

    public AttributeDefinition AttributeDefinition { get; set; } = null!;

    public string Value { get; set; } = string.Empty;
}
