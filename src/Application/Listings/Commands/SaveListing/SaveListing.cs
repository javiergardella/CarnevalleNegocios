using CarnevalleNegocios.Application.Common.Exceptions;
using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Application.Common.Security;
using CarnevalleNegocios.Application.Common.Text;
using CarnevalleNegocios.Domain.Entities;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Listings.Commands.SaveListing;

public record SaveListingAttribute
{
    public int AttributeId { get; init; }

    public string? Value { get; init; }
}

[Authorize(Permissions = Permissions.ManageListings)]
public record SaveListingCommand : IRequest<ListingDto>
{
    public int? Id { get; init; }

    public string? Title { get; init; }

    public int CategoryId { get; init; }

    public string? Description { get; init; }

    public decimal? Price { get; init; }

    public string? Currency { get; init; }

    public string? PriceNote { get; init; }

    public string? Location { get; init; }

    public string? Status { get; init; }

    public bool IsFeatured { get; init; }

    public List<SaveListingAttribute>? Attributes { get; init; }
}

public class SaveListingCommandHandler : IRequestHandler<SaveListingCommand, ListingDto>
{
    private readonly IApplicationDbContext _context;

    public SaveListingCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ListingDto> Handle(SaveListingCommand request, CancellationToken cancellationToken)
    {
        var category = await _context.Categories
            .Include(c => c.Attributes)
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);

        if (category is null)
        {
            throw ValidationFailures.For(nameof(request.CategoryId), "El rubro es obligatorio.");
        }

        Listing listing;

        if (request.Id is null)
        {
            listing = new Listing();
            _context.Listings.Add(listing);
        }
        else
        {
            var existing = await _context.Listings
                .Include(l => l.AttributeValues)
                .Include(l => l.Photos)
                .FirstOrDefaultAsync(l => l.Id == request.Id, cancellationToken);

            Guard.Against.NotFound(request.Id.Value, existing);

            listing = existing;
        }

        listing.Title = request.Title!.Trim();
        listing.Category = category;
        listing.Description = request.Description?.Trim() ?? string.Empty;
        listing.Price = request.Price;
        listing.Currency = EnumText.Parse<Currency>(request.Currency);
        listing.PriceNote = string.IsNullOrWhiteSpace(request.PriceNote) ? null : request.PriceNote.Trim();
        listing.Location = request.Location?.Trim() ?? string.Empty;
        listing.Status = EnumText.Parse<ListingStatus>(request.Status);
        listing.IsFeatured = request.IsFeatured;

        var values = (request.Attributes ?? [])
            .Where(a => !string.IsNullOrWhiteSpace(a.Value) && category.Attributes.Any(d => d.Id == a.AttributeId))
            .GroupBy(a => a.AttributeId)
            .ToDictionary(g => g.Key, g => g.Last().Value!.Trim());

        foreach (var removed in listing.AttributeValues.Where(v => !values.ContainsKey(v.AttributeDefinitionId)).ToList())
        {
            listing.AttributeValues.Remove(removed);
            _context.ListingAttributeValues.Remove(removed);
        }

        foreach (var (attributeId, value) in values)
        {
            var current = listing.AttributeValues.FirstOrDefault(v => v.AttributeDefinitionId == attributeId);

            if (current is null)
            {
                listing.AttributeValues.Add(new ListingAttributeValue { AttributeDefinitionId = attributeId, Value = value });
            }
            else
            {
                current.Value = value;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return ListingMapper.ToDto(listing);
    }
}

public class SaveListingCommandValidator : AbstractValidator<SaveListingCommand>
{
    public SaveListingCommandValidator()
    {
        RuleFor(v => v.Title)
            .NotEmpty()
            .MaximumLength(150);

        RuleFor(v => v.Description)
            .MaximumLength(4000);

        RuleFor(v => v.Price)
            .GreaterThanOrEqualTo(0);

        RuleFor(v => v.PriceNote)
            .MaximumLength(50);

        RuleFor(v => v.Location)
            .MaximumLength(150);

        RuleFor(v => v.Currency)
            .Must(currency => EnumText.TryParse<Currency>(currency, out _))
            .WithMessage("La moneda no es válida.");

        RuleFor(v => v.Status)
            .Must(status => EnumText.TryParse<ListingStatus>(status, out _))
            .WithMessage("El estado no es válido.");

        RuleForEach(v => v.Attributes).ChildRules(attribute =>
            attribute.RuleFor(a => a.Value).MaximumLength(300));
    }
}
