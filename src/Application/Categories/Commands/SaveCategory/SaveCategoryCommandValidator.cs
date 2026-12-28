using CarnevalleNegocios.Application.Common.Text;
using CarnevalleNegocios.Domain.Enums;

namespace CarnevalleNegocios.Application.Categories.Commands.SaveCategory;

public class SaveCategoryCommandValidator : AbstractValidator<SaveCategoryCommand>
{
    public SaveCategoryCommandValidator()
    {
        RuleFor(v => v.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(v => v.Slug)
            .MaximumLength(120);

        RuleFor(v => v.Icon)
            .MaximumLength(50);

        RuleFor(v => v.Description)
            .MaximumLength(500);

        RuleFor(v => v.Attributes)
            .NotNull()
            .Must(attributes => attributes is null || attributes
                .Select(a => a.Key?.Trim() ?? string.Empty)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() == attributes.Count)
            .WithMessage("Cada característica necesita una clave única.");

        RuleForEach(v => v.Attributes).ChildRules(attribute =>
        {
            attribute.RuleFor(a => a.Key)
                .NotEmpty()
                .MaximumLength(50)
                .Matches("^[a-zA-Z][a-zA-Z0-9]*$")
                .WithMessage("La clave de una característica solo admite letras y números, y empieza con una letra.");

            attribute.RuleFor(a => a.Name)
                .NotEmpty()
                .MaximumLength(100);

            attribute.RuleFor(a => a.Type)
                .Must(type => EnumText.TryParse<AttributeType>(type, out _))
                .WithMessage("El tipo de la característica no es válido.");

            attribute.RuleFor(a => a.Unit)
                .MaximumLength(20);

            attribute.RuleForEach(a => a.Options)
                .MaximumLength(100);
        });
    }
}
