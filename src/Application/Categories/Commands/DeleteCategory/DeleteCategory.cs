using CarnevalleNegocios.Application.Common.Exceptions;
using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Application.Common.Security;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Categories.Commands.DeleteCategory;

[Authorize(Permissions = Permissions.ManageCategories)]
public record DeleteCategoryCommand(int Id) : IRequest;

public class DeleteCategoryCommandHandler : IRequestHandler<DeleteCategoryCommand>
{
    private readonly IApplicationDbContext _context;

    public DeleteCategoryCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        Guard.Against.NotFound(request.Id, category);

        if (await _context.Listings.AnyAsync(l => l.CategoryId == request.Id, cancellationToken))
        {
            throw ValidationFailures.For("Error", "El rubro tiene publicaciones y no se puede eliminar.");
        }

        _context.Categories.Remove(category);

        await _context.SaveChangesAsync(cancellationToken);
    }
}
