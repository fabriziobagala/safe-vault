using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SafeVault.Entities;

namespace SafeVault.Data;

/// <summary>
/// The application database context that manages the identity tables.
/// </summary>
/// <param name="options">The options to be used by a <see cref="IdentityDbContext{TUser}"/>.</param>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
}
