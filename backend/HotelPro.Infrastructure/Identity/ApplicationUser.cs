using Microsoft.AspNetCore.Identity;

namespace HotelPro.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<int>
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}

public class ApplicationRole : IdentityRole<int>
{
    public string Description { get; set; } = string.Empty;
}
