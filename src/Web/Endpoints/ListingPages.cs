using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using CarnevalleNegocios.Application.Listings;
using CarnevalleNegocios.Application.Listings.Queries.GetListing;

namespace CarnevalleNegocios.Web.Endpoints;

public partial class ListingPages : IEndpointGroup
{
    public const string PublicUrlSetting = "App:PublicUrl";
    public const string SiteName = "Daniel Carnevale Negocios";

    public static string? RoutePrefix => "/publicaciones";

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapGet(GetListingPage, "{id:int}/{slug?}").ExcludeFromDescription();
    }

    public static async Task<IResult> GetListingPage(HttpContext context, ISender sender, IWebHostEnvironment environment, IConfiguration configuration, int id)
    {
        var index = await ReadIndexAsync(environment, context.RequestAborted);

        ListingDto listing;

        try
        {
            listing = await sender.Send(new GetListingQuery(id), context.RequestAborted);
        }
        catch (NotFoundException)
        {
            return TypedResults.Content(index, "text/html", Encoding.UTF8);
        }

        var baseUrl = (configuration[PublicUrlSetting] ?? $"{context.Request.Scheme}://{context.Request.Host}").TrimEnd('/');
        var title = $"{listing.Title} | {SiteName}";
        var cover = listing.Photos.FirstOrDefault()?.MediumUrl;

        var tags = new StringBuilder();
        AppendMeta(tags, "property", "og:type", "website");
        AppendMeta(tags, "property", "og:site_name", SiteName);
        AppendMeta(tags, "property", "og:title", listing.Title);
        AppendMeta(tags, "property", "og:description", Describe(listing));
        AppendMeta(tags, "property", "og:url", $"{baseUrl}/publicaciones/{listing.Id}/{listing.Slug}");
        AppendMeta(tags, "name", "description", Describe(listing));

        if (cover is not null)
        {
            AppendMeta(tags, "property", "og:image", baseUrl + cover);
            AppendMeta(tags, "name", "twitter:card", "summary_large_image");
        }

        var html = TitleTag().Replace(index, _ => $"<title>{WebUtility.HtmlEncode(title)}</title>", 1);
        var head = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);

        html = head < 0 ? tags + html : html.Insert(head, tags.ToString());

        return TypedResults.Content(html, "text/html", Encoding.UTF8);
    }

    private static string Describe(ListingDto listing)
    {
        var parts = new List<string>();

        if (listing.Price is not null)
        {
            var symbol = listing.Currency == "ARS" ? "$" : listing.Currency;
            var amount = listing.Price.Value.ToString("#,0.##", CultureInfo.GetCultureInfo("es-AR"));

            parts.Add(string.IsNullOrEmpty(listing.PriceNote) ? $"{symbol} {amount}" : $"{symbol} {amount} {listing.PriceNote}");
        }

        if (listing.Location.Length > 0)
        {
            parts.Add(listing.Location);
        }

        if (listing.Description.Length > 0)
        {
            parts.Add(listing.Description.Length > 160 ? listing.Description[..157].TrimEnd() + "..." : listing.Description);
        }

        return string.Join(" · ", parts);
    }

    private static void AppendMeta(StringBuilder builder, string attribute, string name, string content)
    {
        builder.Append($"<meta {attribute}=\"{name}\" content=\"{WebUtility.HtmlEncode(content)}\" />\n");
    }

    private static async Task<string> ReadIndexAsync(IWebHostEnvironment environment, CancellationToken cancellationToken)
    {
        var file = environment.WebRootFileProvider.GetFileInfo("index.html");

        if (!file.Exists)
        {
            return $"<!DOCTYPE html>\n<html lang=\"es\">\n<head>\n<meta charset=\"utf-8\" />\n<title>{SiteName}</title>\n</head>\n<body></body>\n</html>\n";
        }

        await using var stream = file.CreateReadStream();
        using var reader = new StreamReader(stream, Encoding.UTF8);

        return await reader.ReadToEndAsync(cancellationToken);
    }

    [GeneratedRegex("<title>.*?</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex TitleTag();
}
