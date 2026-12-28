using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Listings.Queries.SearchListings;

public record SearchListingsQuery : IRequest<ListingsPageDto>
{
    public string? Category { get; init; }

    public string? Q { get; init; }

    public string? Location { get; init; }

    public decimal? MinPrice { get; init; }

    public decimal? MaxPrice { get; init; }

    public bool Featured { get; init; }

    public string? Sort { get; init; }

    public IReadOnlyDictionary<string, string> Attributes { get; init; } = new Dictionary<string, string>();
}

public class SearchListingsQueryHandler : IRequestHandler<SearchListingsQuery, ListingsPageDto>
{
    private readonly IApplicationDbContext _context;

    public SearchListingsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ListingsPageDto> Handle(SearchListingsQuery request, CancellationToken cancellationToken)
    {
        var published = await _context.Listings
            .AsNoTrackingWithIdentityResolution()
            .WithDetails()
            .Where(l => l.Status == ListingStatus.Published)
            .ToListAsync(cancellationToken);

        var items = ListingFilter.Apply(published, request)
            .Select(ListingMapper.ToSummary)
            .ToList();

        return new ListingsPageDto { Items = items, Total = items.Count };
    }
}
