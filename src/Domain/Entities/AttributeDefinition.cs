namespace CarnevalleNegocios.Domain.Entities;

public class AttributeDefinition : BaseEntity
{
    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public AttributeType Type { get; set; }

    public string? Unit { get; set; }

    public List<string> Options { get; set; } = [];

    public bool IsFilter { get; set; }

    public bool ShowOnCard { get; set; }

    public int SortOrder { get; set; }
}
