using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SafeVault.Dtos;
using SafeVault.Entities;
using SafeVault.Services;

namespace SafeVault.Endpoints;

/// <summary>
/// Extension methods for <see cref="IEndpointRouteBuilder"/> to map authentication-related endpoints.
/// </summary>
public static class AuthEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        /// <summary>
        /// Maps authentication-related endpoints under the <c>/auth</c> route. This includes:
        /// <list type="bullet">
        /// <item><c>POST /auth/register</c>: Registers a new user with a specified role (defaulting to "User" if an invalid role is provided).</item>
        /// <item><c>POST /auth/login</c>: Authenticates a user and returns a JWT token along with the user's roles.</item>
        /// <item><c>POST /auth/logout</c>: Logs out the user by revoking the current JWT token.</item>
        /// </list>
        /// </summary>
        /// <returns>The <see cref="IEndpointRouteBuilder"/> instance for chaining.</returns>
        public IEndpointRouteBuilder MapAuthEndpoints()
        {
            var group = app.MapGroup("/auth")
                           .WithTags("Authentication");

            group.MapPost("/register", async (
                [FromBody] RegisterDto dto,
                [FromServices] UserManager<ApplicationUser> userManager,
                [FromServices] RoleManager<IdentityRole> roleManager) =>
            {
                HashSet<string> allowedRoles = ["Admin", "User"];
                var role = allowedRoles.Contains(dto.Role)
                    ? dto.Role
                    : "User";

                var user = new ApplicationUser
                {
                    UserName = dto.Username,
                    Email = dto.Email
                };

                var result = await userManager.CreateAsync(user, dto.Password);

                if (!result.Succeeded)
                {
                    var errors = result.Errors.Select(e => e.Description);
                    return Results.BadRequest(new { Errors = errors });
                }

                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));

                await userManager.AddToRoleAsync(user, role);

                return Results.Ok(new { Message = $"User '{dto.Username}' registered with role '{role}'." });
            })
            .WithSummary("Register a new user")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);

            group.MapPost("/login", async (
                [FromBody] LoginDto dto,
                [FromServices] UserManager<ApplicationUser> userManager,
                [FromServices] TokenService tokenService) =>
            {
                var user = await userManager.FindByNameAsync(dto.Username);

                if (user is null)
                    return Results.Unauthorized();

                var isPasswordValid = await userManager.CheckPasswordAsync(user, dto.Password);

                if (!isPasswordValid)
                {
                    await userManager.AccessFailedAsync(user);
                    return Results.Unauthorized();
                }

                if (await userManager.IsLockedOutAsync(user))
                    return Results.Problem("Account locked out due to multiple failed attempts.", statusCode: 423);

                await userManager.ResetAccessFailedCountAsync(user);

                var roles = await userManager.GetRolesAsync(user);
                var token = tokenService.GenerateToken(user.Id, user.UserName!, roles);

                return Results.Ok(new { Token = token, Roles = roles });
            })
            .WithSummary("Login and obtain a JWT token")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

            group.MapPost("/logout", (
                ClaimsPrincipal principal,
                [FromServices] ITokenBlacklistService blacklist) =>
            {
                var jti = principal.FindFirstValue(JwtRegisteredClaimNames.Jti);
                var expClaim = principal.FindFirstValue(JwtRegisteredClaimNames.Exp);

                if (jti is null || expClaim is null)
                    return Results.BadRequest("Token is missing required claims.");

                var expiry = DateTimeOffset.FromUnixTimeSeconds(long.Parse(expClaim));
                blacklist.Revoke(jti, expiry);

                return Results.Ok(new { Message = "Logged out successfully." });
            })
            .RequireAuthorization()
            .WithSummary("Logout and revoke the current JWT token")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized);

            return app;
        }
    }
}
