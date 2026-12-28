using CarnevalleNegocios.Application.Listings;
using CarnevalleNegocios.Application.Listings.Commands.DeleteListing;
using CarnevalleNegocios.Application.Listings.Commands.ListingPhotos;
using CarnevalleNegocios.Application.Listings.Commands.SaveListing;
using CarnevalleNegocios.Application.Listings.Queries.GetListing;
using CarnevalleNegocios.Application.Listings.Queries.GetManagedListings;
using CarnevalleNegocios.Application.Listings.Queries.SearchListings;
using CarnevalleNegocios.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CarnevalleNegocios.Web.Endpoints;

public record ReorderPhotosRequest(List<int>? PhotoIds);

public class Listings : IEndpointGroup
{
    private const string AttributePrefix = "a.";
    private const long UploadLimit = 320L * 1024 * 1024;

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapGet(SearchListings);
        groupBuilder.MapGet(GetListing, "{id:int}");

        groupBuilder.MapGet(GetManagedListings, "manage").RequirePermission(Permissions.ManageListings);
        groupBuilder.MapGet(GetManagedListing, "manage/{id:int}").RequirePermission(Permissions.ManageListings);
        groupBuilder.MapPost(CreateListing).RequirePermission(Permissions.ManageListings);
        groupBuilder.MapPut(UpdateListing, "{id:int}").RequirePermission(Permissions.ManageListings);
        groupBuilder.MapDelete(DeleteListing, "{id:int}").RequirePermission(Permissions.ManageListings);

        groupBuilder.MapPost(AddListingPhotos, "{id:int}/photos")
            .RequirePermission(Permissions.ManageListings)
            .DisableAntiforgery()
            .WithFormOptions(multipartBodyLengthLimit: UploadLimit)
            .WithMetadata(new RequestSizeLimitAttribute(UploadLimit));
        groupBuilder.MapPut(ReorderListingPhotos, "{id:int}/photos/order").RequirePermission(Permissions.ManageListings);
        groupBuilder.MapDelete(DeleteListingPhoto, "{id:int}/photos/{photoId:int}").RequirePermission(Permissions.ManageListings);
    }

    [EndpointSummary("Search published Listings")]
    [EndpointDescription("Returns the published listings that match the query string: category, q, location, minPrice, maxPrice, featured, sort and attribute filters (a.<key>, a.<key>.min, a.<key>.max).")]
    public static async Task<Ok<ListingsPageDto>> SearchListings(ISender sender, HttpRequest request)
    {
        var query = request.Query;

        var page = await sender.Send(new SearchListingsQuery
        {
            Category = query["category"],
            Q = query["q"],
            Location = query["location"],
            MinPrice = ListingFilter.ToNumber(query["minPrice"]),
            MaxPrice = ListingFilter.ToNumber(query["maxPrice"]),
            Featured = string.Equals(query["featured"], "true", StringComparison.OrdinalIgnoreCase),
            Sort = query["sort"],
            Attributes = query
                .Where(pair => pair.Key.StartsWith(AttributePrefix, StringComparison.Ordinal))
                .ToDictionary(pair => pair.Key[AttributePrefix.Length..], pair => pair.Value.ToString())
        });

        return TypedResults.Ok(page);
    }

    [EndpointSummary("Get a published Listing")]
    [EndpointDescription("Returns a published listing with its photos and attributes.")]
    public static async Task<Ok<ListingDto>> GetListing(ISender sender, int id)
    {
        return TypedResults.Ok(await sender.Send(new GetListingQuery(id)));
    }

    [EndpointSummary("Get all Listings to manage")]
    [EndpointDescription("Returns every listing, whatever its status.")]
    public static async Task<Ok<IReadOnlyCollection<ListingSummaryDto>>> GetManagedListings(ISender sender)
    {
        return TypedResults.Ok(await sender.Send(new GetManagedListingsQuery()));
    }

    [EndpointSummary("Get a Listing to manage")]
    [EndpointDescription("Returns a listing, whatever its status, with its photos and attributes.")]
    public static async Task<Ok<ListingDto>> GetManagedListing(ISender sender, int id)
    {
        return TypedResults.Ok(await sender.Send(new GetManagedListingQuery(id)));
    }

    [EndpointSummary("Create a Listing")]
    [EndpointDescription("Creates a listing and returns it.")]
    public static async Task<Ok<ListingDto>> CreateListing(ISender sender, SaveListingCommand command)
    {
        return TypedResults.Ok(await sender.Send(command with { Id = null }));
    }

    [EndpointSummary("Update a Listing")]
    [EndpointDescription("Updates a listing and its attribute values.")]
    public static async Task<Ok<ListingDto>> UpdateListing(ISender sender, int id, SaveListingCommand command)
    {
        return TypedResults.Ok(await sender.Send(command with { Id = id }));
    }

    [EndpointSummary("Delete a Listing")]
    [EndpointDescription("Deletes a listing with its photos.")]
    public static async Task<NoContent> DeleteListing(ISender sender, int id)
    {
        await sender.Send(new DeleteListingCommand(id));

        return TypedResults.NoContent();
    }

    [EndpointSummary("Add photos to a Listing")]
    [EndpointDescription("Stores the uploaded images as a thumbnail and a medium version and returns the photos of the listing.")]
    public static async Task<Ok<IReadOnlyCollection<ListingPhotoDto>>> AddListingPhotos(ISender sender, int id, IFormFileCollection files)
    {
        var uploads = files
            .Select(file => new PhotoUpload(file.FileName, file.Length, file.OpenReadStream()))
            .ToList();

        return TypedResults.Ok(await sender.Send(new AddListingPhotosCommand(id, uploads)));
    }

    [EndpointSummary("Reorder the photos of a Listing")]
    [EndpointDescription("Sets the order of the photos. The first one is the cover.")]
    public static async Task<Ok<IReadOnlyCollection<ListingPhotoDto>>> ReorderListingPhotos(ISender sender, int id, ReorderPhotosRequest request)
    {
        return TypedResults.Ok(await sender.Send(new ReorderListingPhotosCommand(id, request.PhotoIds ?? [])));
    }

    [EndpointSummary("Delete a photo of a Listing")]
    [EndpointDescription("Deletes the photo and returns the remaining photos of the listing.")]
    public static async Task<Ok<IReadOnlyCollection<ListingPhotoDto>>> DeleteListingPhoto(ISender sender, int id, int photoId)
    {
        return TypedResults.Ok(await sender.Send(new DeleteListingPhotoCommand(id, photoId)));
    }
}
