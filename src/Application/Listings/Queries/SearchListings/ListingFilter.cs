using System.Globalization;
using CarnevalleNegocios.Application.Common.Text;
using CarnevalleNegocios.Domain.Entities;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Listings.Queries.SearchListings;

public static class ListingFilter
{
    public static List<Listing> Apply(IEnumerable<Listing> listings, SearchListingsQuery query)
    {
        var result = listings;

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            result = result.Where(l => l.Category.Slug == query.Category);
        }

        var words = TextNormalizer.Normalize(query.Q).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        if (words.Length > 0)
        {
            result = result.Where(l =>
            {
                var haystack = TextNormalizer.Normalize(string.Join(' ',
                    new[] { l.Title, l.Description, l.Location, l.Category.Name }.Concat(l.AttributeValues.Select(v => v.Value))));

                return words.All(haystack.Contains);
            });
        }

        var location = TextNormalizer.Normalize(query.Location).Trim();

        if (location.Length > 0)
        {
            result = result.Where(l => TextNormalizer.Normalize(l.Location).Contains(location));
        }

        if (query.MinPrice is not null)
        {
            result = result.Where(l => l.Price is not null && l.Price >= query.MinPrice);
        }

        if (query.MaxPrice is not null)
        {
            result = result.Where(l => l.Price is not null && l.Price <= query.MaxPrice);
        }

        if (query.Featured)
        {
            result = result.Where(l => l.IsFeatured);
        }

        foreach (var (name, expected) in query.Attributes)
        {
            if (string.IsNullOrWhiteSpace(expected))
            {
                continue;
            }

            var parts = name.Split('.', 2);
            var key = parts[0];
            var bound = parts.Length > 1 ? parts[1] : null;

            result = result.Where(l => MatchesAttribute(l, key, bound, expected));
        }

        return (query.Sort switch
        {
            "priceAsc" => result.OrderBy(l => l.Price is null).ThenBy(l => l.Price),
            "priceDesc" => result.OrderBy(l => l.Price is null).ThenByDescending(l => l.Price),
            _ => result.OrderByDescending(l => l.Created).ThenByDescending(l => l.Id)
        }).ToList();
    }

    public static decimal? ToNumber(string? value)
    {
        return decimal.TryParse(value?.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }

    private static bool MatchesAttribute(Listing listing, string key, string? bound, string expected)
    {
        var attribute = listing.Category.Attributes.FirstOrDefault(a => a.Key == key);

        if (attribute is null)
        {
            return false;
        }

        var value = listing.AttributeValues.FirstOrDefault(v => v.AttributeDefinitionId == attribute.Id)?.Value;

        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        if (bound is "min" or "max")
        {
            var number = ToNumber(value);
            var limit = ToNumber(expected);

            if (number is null || limit is null)
            {
                return false;
            }

            return bound == "min" ? number >= limit : number <= limit;
        }

        if (attribute.Type == AttributeType.Text)
        {
            return TextNormalizer.Normalize(value).Contains(TextNormalizer.Normalize(expected));
        }

        return value == expected;
    }
}
