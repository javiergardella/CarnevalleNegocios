namespace CarnevalleNegocios.Application.Common.Text;

public static class EnumText
{
    public static string ToLowerText<TEnum>(this TEnum value) where TEnum : struct, Enum
    {
        return value.ToString().ToLowerInvariant();
    }

    public static bool TryParse<TEnum>(string? text, out TEnum value) where TEnum : struct, Enum
    {
        value = default;

        return !string.IsNullOrWhiteSpace(text)
            && !int.TryParse(text, out _)
            && Enum.TryParse(text, ignoreCase: true, out value)
            && Enum.IsDefined(value);
    }

    public static TEnum Parse<TEnum>(string? text) where TEnum : struct, Enum
    {
        return TryParse<TEnum>(text, out var value) ? value : default;
    }
}
