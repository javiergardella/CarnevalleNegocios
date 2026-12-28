using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Application.Common.Security;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Listings.Commands.DeleteListing;

[Authorize(Permissions = Permissions.ManageListings)]
public record DeleteListingCommand(int Id) : IRequest;

public class DeleteListingCommandHandler : IRequestHandler<DeleteListingCommand>
{
    private readonly IApplicationDbContext _context;
    private readonly IPhotoStore _photoStore;

    public DeleteListingCommandHandler(IApplicationDbContext context, IPhotoStore photoStore)
    {
        _context = context;
        _photoStore = photoStore;
    }

    public async Task Handle(DeleteListingCommand request, CancellationToken cancellationToken)
    {
        var listing = await _context.Listings
            .Include(l => l.Photos)
            .FirstOrDefaultAsync(l => l.Id == request.Id, cancellationToken);

        Guard.Against.NotFound(request.Id, listing);

        var names = listing.Photos.SelectMany(p => new[] { p.ThumbnailName, p.MediumName }).ToList();

        _context.Listings.Remove(listing);

        await _context.SaveChangesAsync(cancellationToken);

        await _photoStore.DeleteAsync(names, cancellationToken);
    }
}
