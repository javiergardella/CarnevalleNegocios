using CarnevalleNegocios.Application.Inquiries;
using CarnevalleNegocios.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CarnevalleNegocios.Web.Endpoints;

public record SetInquiryStatusRequest(string? Status);

public class Inquiries : IEndpointGroup
{
    public const string RateLimitPolicy = "inquiries";

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapPost(CreateInquiry).RequireRateLimiting(RateLimitPolicy);
        groupBuilder.MapGet(GetInquiries).RequirePermission(Permissions.ManageInquiries);
        groupBuilder.MapPut(SetInquiryStatus, "{id:int}/status").RequirePermission(Permissions.ManageInquiries);
        groupBuilder.MapDelete(DeleteInquiry, "{id:int}").RequirePermission(Permissions.ManageInquiries);
    }

    [EndpointSummary("Create an Inquiry")]
    [EndpointDescription("Stores an inquiry sent from the public site, optionally about a published listing.")]
    public static async Task<Ok<InquiryDto>> CreateInquiry(ISender sender, CreateInquiryCommand command)
    {
        return TypedResults.Ok(await sender.Send(command));
    }

    [EndpointSummary("Get all Inquiries")]
    [EndpointDescription("Returns every inquiry, newest first.")]
    public static async Task<Ok<IReadOnlyCollection<InquiryDto>>> GetInquiries(ISender sender)
    {
        return TypedResults.Ok(await sender.Send(new GetInquiriesQuery()));
    }

    [EndpointSummary("Set the status of an Inquiry")]
    [EndpointDescription("Marks an inquiry as new or handled.")]
    public static async Task<Ok<InquiryDto>> SetInquiryStatus(ISender sender, int id, SetInquiryStatusRequest request)
    {
        return TypedResults.Ok(await sender.Send(new SetInquiryStatusCommand(id, request.Status)));
    }

    [EndpointSummary("Delete an Inquiry")]
    [EndpointDescription("Deletes the inquiry with the specified ID.")]
    public static async Task<NoContent> DeleteInquiry(ISender sender, int id)
    {
        await sender.Send(new DeleteInquiryCommand(id));

        return TypedResults.NoContent();
    }
}
