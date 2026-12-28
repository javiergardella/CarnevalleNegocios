using CarnevalleNegocios.Domain.Entities;

namespace CarnevalleNegocios.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Category> Categories { get; }

    DbSet<AttributeDefinition> AttributeDefinitions { get; }

    DbSet<Listing> Listings { get; }

    DbSet<ListingAttributeValue> ListingAttributeValues { get; }

    DbSet<ListingPhoto> ListingPhotos { get; }

    DbSet<Inquiry> Inquiries { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
