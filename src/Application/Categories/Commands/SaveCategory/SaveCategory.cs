using CarnevalleNegocios.Application.Common.Exceptions;
using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Application.Common.Security;
using CarnevalleNegocios.Application.Common.Text;
using CarnevalleNegocios.Domain.Entities;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Categories.Commands.SaveCategory;

public record SaveAttributeDefinition
{
    public int Id { get; init; }

    public string? Key { get; init; }

    public string? Name { get; init; }

    public string? Type { get; init; }

    public string? Unit { get; init; }

    public List<string>? Options { get; init; }

    public bool IsFilter { get; init; }

    public bool ShowOnCard { get; init; }
}

[Authorize(Permissions = Permissions.ManageCategories)]
public record SaveCategoryCommand : IRequest<CategoryDto>
{
    public int? Id { get; init; }

    public string? Name { get; init; }

    public string? Slug { get; init; }

    public string? Icon { get; init; }

    public string? Description { get; init; }

    public int SortOrder { get; init; }

    public List<SaveAttributeDefinition> Attributes { get; init; } = [];
}

public class SaveCategoryCommandHandler : IRequestHandler<SaveCategoryCommand, CategoryDto>
{
    private readonly IApplicationDbContext _context;

    public SaveCategoryCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CategoryDto> Handle(SaveCategoryCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name!.Trim();
        var slug = TextNormalizer.Slugify(string.IsNullOrWhiteSpace(request.Slug) ? name : request.Slug);

        if (slug.Length == 0)
        {
            throw ValidationFailures.For(nameof(request.Slug), "El identificador del rubro no es válido.");
        }

        if (await _context.Categories.AnyAsync(c => c.Slug == slug && c.Id != request.Id, cancellationToken))
        {
            throw ValidationFailures.For(nameof(request.Slug), "Ya existe otro rubro con ese identificador.");
        }

        Category category;

        if (request.Id is null)
        {
            category = new Category();
            _context.Categories.Add(category);
        }
        else
        {
            var existing = await _context.Categories
                .Include(c => c.Attributes)
                .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

            Guard.Against.NotFound(request.Id.Value, existing);

            category = existing;
        }

        category.Name = name;
        category.Slug = slug;
        category.Icon = request.Icon?.Trim() ?? string.Empty;
        category.Description = request.Description?.Trim() ?? string.Empty;
        category.SortOrder = request.SortOrder;

        var kept = new List<AttributeDefinition>();

        for (var order = 0; order < request.Attributes.Count; order++)
        {
            var source = request.Attributes[order];
            var attribute = source.Id > 0 ? category.Attributes.FirstOrDefault(a => a.Id == source.Id) : null;

            if (attribute is null)
            {
                attribute = new AttributeDefinition();
                category.Attributes.Add(attribute);
            }

            var type = EnumText.Parse<AttributeType>(source.Type);

            attribute.Key = source.Key!.Trim();
            attribute.Name = source.Name!.Trim();
            attribute.Type = type;
            attribute.Unit = string.IsNullOrWhiteSpace(source.Unit) ? null : source.Unit.Trim();
            attribute.Options = type == AttributeType.Select
                ? (source.Options ?? []).Select(o => o.Trim()).Where(o => o.Length > 0).Distinct().ToList()
                : [];
            attribute.IsFilter = source.IsFilter;
            attribute.ShowOnCard = source.ShowOnCard;
            attribute.SortOrder = order;

            kept.Add(attribute);
        }

        foreach (var removed in category.Attributes.Except(kept).ToList())
        {
            category.Attributes.Remove(removed);
            _context.AttributeDefinitions.Remove(removed);
        }

        await _context.SaveChangesAsync(cancellationToken);

        var listingCount = await _context.Listings
            .CountAsync(l => l.CategoryId == category.Id && l.Status == ListingStatus.Published, cancellationToken);

        return CategoryDto.From(category, listingCount);
    }
}
