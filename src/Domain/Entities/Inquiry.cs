namespace CarnevalleNegocios.Domain.Entities;

public class Inquiry : BaseAuditableEntity
{
    public int? ListingId { get; set; }

    public Listing? Listing { get; set; }

    public string? ListingTitle { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public InquiryStatus Status { get; set; }
}
