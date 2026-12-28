using CarnevalleNegocios.Application.Common.Text;
using CarnevalleNegocios.Domain.Entities;

namespace CarnevalleNegocios.Application.Categories;

public class AttributeDefinitionDto
{
    public int Id { get; init; }

    public int CategoryId { get; init; }

    public string Key { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;

    public string? Unit { get; init; }

    public IReadOnlyCollection<string> Options { get; init; } = [];

    public bool IsFilter { get; init; }

    public bool ShowOnCard { get; init; }

    public int SortOrder { get; init; }
}

public class CategoryDto
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string Icon { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public int SortOrder { get; init; }

    public int ListingCount { get; init; }

    public IReadOnlyCollection<AttributeDefinitionDto> Attributes { get; init; } = [];

    public static CategoryDto From(Category category, int listingCount)
    {
        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Slug = category.Slug,
            Icon = category.Icon,
            Description = category.Description,
            SortOrder = category.SortOrder,
            ListingCount = listingCount,
            Attributes = category.Attributes
                .OrderBy(a => a.SortOrder)
                .Select(a => new AttributeDefinitionDto
                {
                    Id = a.Id,
                    CategoryId = a.CategoryId,
                    Key = a.Key,
                    Name = a.Name,
                    Type = a.Type.ToLowerText(),
                    Unit = a.Unit,
                    Options = a.Options.ToList(),
                    IsFilter = a.IsFilter,
                    ShowOnCard = a.ShowOnCard,
                    SortOrder = a.SortOrder
                })
                .ToList()
        };
    }
}
