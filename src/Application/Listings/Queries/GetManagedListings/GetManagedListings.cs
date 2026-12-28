using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Application.Common.Security;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Listings.Queries.GetManagedListings;

[Authorize(Permissions = Permissions.ManageListings)]
public record GetManagedListingsQuery : IRequest<IReadOnlyCollection<ListingSummaryDto>>;

public class GetManagedListingsQueryHandler : IRequestHandler<GetManagedListingsQuery, IReadOnlyCollection<ListingSummaryDto>>
{
    private readonly IApplicationDbContext _context;

    public GetManagedListingsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyCollection<ListingSummaryDto>> Handle(GetManagedListingsQuery request, CancellationToken cancellationToken)
    {
        var listings = await _context.Listings
            .AsNoTrackingWithIdentityResolution()
            .WithDetails()
            .OrderByDescending(l => l.Created)
            .ThenByDescending(l => l.Id)
            .ToListAsync(cancellationToken);

        return listings.Select(ListingMapper.ToSummary).ToList();
    }
}

[Authorize(Permissions = Permissions.ManageListings)]
public record GetManagedListingQuery(int Id) : IRequest<ListingDto>;

public class GetManagedListingQueryHandler : IRequestHandler<GetManagedListingQuery, ListingDto>
{
    private readonly IApplicationDbContext _context;

    public GetManagedListingQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ListingDto> Handle(GetManagedListingQuery request, CancellationToken cancellationToken)
    {
        var listing = await _context.Listings
            .AsNoTrackingWithIdentityResolution()
            .WithDetails()
            .FirstOrDefaultAsync(l => l.Id == request.Id, cancellationToken);

        Guard.Against.NotFound(request.Id, listing);

        return ListingMapper.ToDto(listing);
    }
}
