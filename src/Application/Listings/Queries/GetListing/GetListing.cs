using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Listings.Queries.GetListing;

public record GetListingQuery(int Id) : IRequest<ListingDto>;

public class GetListingQueryHandler : IRequestHandler<GetListingQuery, ListingDto>
{
    private readonly IApplicationDbContext _context;

    public GetListingQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ListingDto> Handle(GetListingQuery request, CancellationToken cancellationToken)
    {
        var listing = await _context.Listings
            .AsNoTrackingWithIdentityResolution()
            .WithDetails()
            .FirstOrDefaultAsync(l => l.Id == request.Id && l.Status == ListingStatus.Published, cancellationToken);

        Guard.Against.NotFound(request.Id, listing);

        return ListingMapper.ToDto(listing);
    }
}
