using Microsoft.AspNetCore.Identity;

namespace Medical.Infrastructure.Identity;

/// <summary>A sign-in account. Clinical profiles (doctor, patient) reference it by id.</summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public DateTimeOffset CreatedAt { get; set; }

    public bool IsActive { get; set; } = true;
}
