using CarnevalleNegocios.Application.Common.Interfaces;
using CarnevalleNegocios.Application.Common.Models;
using CarnevalleNegocios.Application.Common.Security;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Users.Commands.SetUserEnabled;

[Authorize(Permissions = Permissions.ManageSecurity)]
public record SetUserEnabledCommand : IRequest
{
    public string Id { get; init; } = string.Empty;

    public bool Enabled { get; init; }
}

public class SetUserEnabledCommandValidator : AbstractValidator<SetUserEnabledCommand>
{
    public SetUserEnabledCommandValidator()
    {
        RuleFor(v => v.Id)
            .NotEmpty();
    }
}

public class SetUserEnabledCommandHandler : IRequestHandler<SetUserEnabledCommand>
{
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public SetUserEnabledCommandHandler(IIdentityService identityService, IUser user)
    {
        _identityService = identityService;
        _user = user;
    }

    public async Task Handle(SetUserEnabledCommand request, CancellationToken cancellationToken)
    {
        if (!request.Enabled && request.Id == _user.Id)
        {
            Result.Failure(["You cannot disable your own account."]).ThrowIfFailed();
        }

        var result = await _identityService.SetUserEnabledAsync(request.Id, request.Enabled);

        result.ThrowIfFailed();
    }
}
