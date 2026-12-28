using CarnevalleNegocios.Application.Categories;
using CarnevalleNegocios.Application.Categories.Commands.DeleteCategory;
using CarnevalleNegocios.Application.Categories.Commands.SaveCategory;
using CarnevalleNegocios.Application.Categories.Queries.GetCategories;
using CarnevalleNegocios.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CarnevalleNegocios.Web.Endpoints;

public class Categories : IEndpointGroup
{
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapGet(GetCategories);
        groupBuilder.MapPost(CreateCategory).RequirePermission(Permissions.ManageCategories);
        groupBuilder.MapPut(UpdateCategory, "{id:int}").RequirePermission(Permissions.ManageCategories);
        groupBuilder.MapDelete(DeleteCategory, "{id:int}").RequirePermission(Permissions.ManageCategories);
    }

    [EndpointSummary("Get all Categories")]
    [EndpointDescription("Retrieves every category with its attribute definitions and the number of published listings.")]
    public static async Task<Ok<IReadOnlyCollection<CategoryDto>>> GetCategories(ISender sender)
    {
        return TypedResults.Ok(await sender.Send(new GetCategoriesQuery()));
    }

    [EndpointSummary("Create a Category")]
    [EndpointDescription("Creates a category with its attribute definitions and returns it.")]
    public static async Task<Ok<CategoryDto>> CreateCategory(ISender sender, SaveCategoryCommand command)
    {
        return TypedResults.Ok(await sender.Send(command with { Id = null }));
    }

    [EndpointSummary("Update a Category")]
    [EndpointDescription("Updates a category and replaces its attribute definitions. Values of removed attributes are deleted.")]
    public static async Task<Ok<CategoryDto>> UpdateCategory(ISender sender, int id, SaveCategoryCommand command)
    {
        return TypedResults.Ok(await sender.Send(command with { Id = id }));
    }

    [EndpointSummary("Delete a Category")]
    [EndpointDescription("Deletes a category. Categories with listings cannot be deleted.")]
    public static async Task<NoContent> DeleteCategory(ISender sender, int id)
    {
        await sender.Send(new DeleteCategoryCommand(id));

        return TypedResults.NoContent();
    }
}
