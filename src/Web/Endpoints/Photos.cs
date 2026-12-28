using System.Text.RegularExpressions;
using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Application.Listings;

namespace CarnevalleNegocios.Web.Endpoints;

public partial class Photos : IEndpointGroup
{
    public static string? RoutePrefix => ListingMapper.PhotoRoute.TrimEnd('/');

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapGet(GetPhoto, "{name}").ExcludeFromDescription();
    }

    public static async Task<IResult> GetPhoto(HttpContext context, IPhotoStore photoStore, string name, CancellationToken cancellationToken)
    {
        if (!PhotoName().IsMatch(name))
        {
            return TypedResults.NotFound();
        }

        var content = await photoStore.OpenReadAsync(name, cancellationToken);

        if (content is null)
        {
            return TypedResults.NotFound();
        }

        context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";

        return TypedResults.Stream(content, "image/jpeg");
    }

    [GeneratedRegex("^[a-f0-9]{32}-[mt]\\.jpg$")]
    private static partial Regex PhotoName();
}
