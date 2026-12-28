using CarnevalleNegocios.Application.Common.Text;
using CarnevalleNegocios.Domain.Entities;

namespace CarnevalleNegocios.Application.Listings;

public class ListingPhotoDto
{
    public int Id { get; init; }

    public string ThumbnailUrl { get; init; } = string.Empty;

    public string MediumUrl { get; init; } = string.Empty;

    public int SortOrder { get; init; }
}

public class ListingAttributeValueDto
{
    public int AttributeId { get; init; }

    public string Key { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;

    public string? Unit { get; init; }

    public string Value { get; init; } = string.Empty;
}

public class ListingSummaryDto
{
    public int Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public int CategoryId { get; init; }

    public string CategoryName { get; init; } = string.Empty;

    public string CategorySlug { get; init; } = string.Empty;

    public decimal? Price { get; init; }

    public string Currency { get; init; } = string.Empty;

    public string? PriceNote { get; init; }

    public string Location { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public bool IsFeatured { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public string? CoverUrl { get; init; }

    public IReadOnlyCollection<ListingAttributeValueDto> Highlights { get; init; } = [];
}

public class ListingDto : ListingSummaryDto
{
    public string Description { get; init; } = string.Empty;

    public IReadOnlyCollection<ListingPhotoDto> Photos { get; init; } = [];

    public IReadOnlyCollection<ListingAttributeValueDto> Attributes { get; init; } = [];
}

public class ListingsPageDto
{
    public IReadOnlyCollection<ListingSummaryDto> Items { get; init; } = [];

    public int Total { get; init; }
}

public static class ListingMapper
{
    public const string PhotoRoute = "/photos/";

    public static IQueryable<Listing> WithDetails(this IQueryable<Listing> listings)
    {
        return listings
            .Include(l => l.Category).ThenInclude(c => c.Attributes)
            .Include(l => l.AttributeValues)
            .Include(l => l.Photos);
    }

    public static IReadOnlyCollection<ListingPhotoDto> ToPhotos(IEnumerable<ListingPhoto> photos)
    {
        return photos
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Id)
            .Select(p => new ListingPhotoDto
            {
                Id = p.Id,
                ThumbnailUrl = PhotoRoute + p.ThumbnailName,
                MediumUrl = PhotoRoute + p.MediumName,
                SortOrder = p.SortOrder
            })
            .ToList();
    }

    public static ListingSummaryDto ToSummary(Listing listing)
    {
        var attributes = ToAttributes(listing);
        var cardIds = listing.Category.Attributes.Where(a => a.ShowOnCard).Select(a => a.Id).ToHashSet();

        return new ListingSummaryDto
        {
            Id = listing.Id,
            Title = listing.Title,
            Slug = TextNormalizer.Slugify(listing.Title),
            CategoryId = listing.CategoryId,
            CategoryName = listing.Category.Name,
            CategorySlug = listing.Category.Slug,
            Price = listing.Price,
            Currency = listing.Currency.ToString(),
            PriceNote = listing.PriceNote,
            Location = listing.Location,
            Status = listing.Status.ToLowerText(),
            IsFeatured = listing.IsFeatured,
            CreatedAt = listing.Created,
            CoverUrl = ToPhotos(listing.Photos).FirstOrDefault()?.ThumbnailUrl,
            Highlights = attributes.Where(a => cardIds.Contains(a.AttributeId)).ToList()
        };
    }

    public static ListingDto ToDto(Listing listing)
    {
        var summary = ToSummary(listing);

        return new ListingDto
        {
            Id = summary.Id,
            Title = summary.Title,
            Slug = summary.Slug,
            CategoryId = summary.CategoryId,
            CategoryName = summary.CategoryName,
            CategorySlug = summary.CategorySlug,
            Price = summary.Price,
            Currency = summary.Currency,
            PriceNote = summary.PriceNote,
            Location = summary.Location,
            Status = summary.Status,
            IsFeatured = summary.IsFeatured,
            CreatedAt = summary.CreatedAt,
            CoverUrl = summary.CoverUrl,
            Highlights = summary.Highlights,
            Description = listing.Description,
            Photos = ToPhotos(listing.Photos),
            Attributes = ToAttributes(listing)
        };
    }

    private static List<ListingAttributeValueDto> ToAttributes(Listing listing)
    {
        var values = listing.AttributeValues
            .Where(v => !string.IsNullOrEmpty(v.Value))
            .GroupBy(v => v.AttributeDefinitionId)
            .ToDictionary(g => g.Key, g => g.First().Value);

        return listing.Category.Attributes
            .OrderBy(a => a.SortOrder)
            .Where(a => values.ContainsKey(a.Id))
            .Select(a => new ListingAttributeValueDto
            {
                AttributeId = a.Id,
                Key = a.Key,
                Name = a.Name,
                Type = a.Type.ToLowerText(),
                Unit = a.Unit,
                Value = values[a.Id]
            })
            .ToList();
    }
}
