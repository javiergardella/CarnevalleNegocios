using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Common.Interfaces;

public interface IUser
{
    string? Id { get; }
    List<string>? Roles { get; }
    Permissions Permissions { get; }
}
