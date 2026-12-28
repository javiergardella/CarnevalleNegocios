using System.ComponentModel;

namespace CarnevalleNegocios.Domain.Enums;

[Flags]
public enum Permissions
{
    None = 0,

    [Description("Manage security")]
    ManageSecurity = 16,

    [Description("Manage listings")]
    ManageListings = 32,

    [Description("Manage categories")]
    ManageCategories = 64,

    [Description("Manage inquiries")]
    ManageInquiries = 128,

    All = ~None
}
