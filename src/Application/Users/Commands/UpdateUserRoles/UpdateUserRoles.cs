using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Application.Common.Models;
using CarnevalleNegocios.Application.Common.Security;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Users.Commands.UpdateUserRoles;

[Authorize(Permissions = Permissions.ManageSecurity)]
public record UpdateUserRolesCommand : IRequest
{
    public string Id { get; init; } = string.Empty;

    public IReadOnlyCollection<string> Roles { get; init; } = [];
}

public class UpdateUserRolesCommandValidator : AbstractValidator<UpdateUserRolesCommand>
{
    public UpdateUserRolesCommandValidator()
    {
        RuleFor(v => v.Id)
            .NotEmpty();
    }
}

public class UpdateUserRolesCommandHandler : IRequestHandler<UpdateUserRolesCommand>
{
    private readonly IIdentityService _identityService;

    public UpdateUserRolesCommandHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task Handle(UpdateUserRolesCommand request, CancellationToken cancellationToken)
    {
        var result = await _identityService.UpdateUserRolesAsync(request.Id, request.Roles);

        result.ThrowIfFailed();
    }
}
