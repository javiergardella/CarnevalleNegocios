using FluentValidation.Results;

namespace CarnevalleNegocios.Application.Common.Exceptions;

public static class ValidationFailures
{
    public static ValidationException For(string property, string message)
    {
        return new ValidationException([new ValidationFailure(property, message)]);
    }
}
