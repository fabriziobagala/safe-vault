using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SafeVault.Entities;

namespace SafeVault.Endpoints;

/// <summary>
/// Extension methods for <see cref="IEndpointRouteBuilder"/> to map admin-related endpoints.
/// </summary>
public static class AdminEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        /// <summary>
        /// Maps admin-related endpoints under the <c>/admin</c> route. This includes:
        /// <list type="bullet">
        /// <item><c>GET /admin/dashboard</c>: Accessible only to users with the <c>Admin</c> role, returns a welcome message and timestamp.</item>
        /// <item><c>GET /admin/profile</c>: Accessible to all authenticated users, returns the user's profile information including username, email, roles, and account creation date.</item>
        /// </list>
        /// </summary>
        /// <returns>The <see cref="IEndpointRouteBuilder"/> instance for chaining.</returns>
        public IEndpointRouteBuilder MapAdminEndpoints()
        {
            var group = app.MapGroup("/admin")
                           .WithTags("Admin")
                           .RequireAuthorization();
            
            // Accessible only to Admins
            group.MapGet("/dashboard", (ClaimsPrincipal principal) =>
            {
                var username = principal.Identity?.Name ?? "Unknown";
                return Results.Ok(new
                {
                    Message = $"Welcome to the Admin Dashboard, {username}!",
                    Timestamp = DateTime.UtcNow
                });
            })
            .RequireAuthorization(policy => policy.RequireRole("Admin"))
            .WithSummary("Admin dashboard — restricted to Admin role")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

            // Accessible to all authenticated users
            group.MapGet("/profile", async (
                ClaimsPrincipal principal,
                [FromServices] UserManager<ApplicationUser> userManager) =>
            {
                var userId = principal.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
                var user = await userManager.FindByIdAsync(userId ?? string.Empty);

                if (user is null)
                    return Results.NotFound("User not found.");

                var roles = await userManager.GetRolesAsync(user);

                return Results.Ok(new
                {
                    user.UserName,
                    user.Email,
                    Roles = roles,
                    user.CreatedAt
                });
            })
            .WithSummary("User profile — restricted to authenticated users")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

            return app;
        }
    }
}
