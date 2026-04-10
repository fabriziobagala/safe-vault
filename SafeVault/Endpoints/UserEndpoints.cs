using Microsoft.AspNetCore.Mvc;
using SafeVault.Dtos;
using SafeVault.Helpers;
using SafeVault.Repositories;

namespace SafeVault.Endpoints;

/// <summary>
/// Extension methods for <see cref="IEndpointRouteBuilder"/> to map user-related endpoints.
/// </summary>
public static class UserEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        /// <summary>
        /// Maps user-related endpoints for submitting user data and retrieving user information by username. This includes:
        /// <list type="bullet">
        /// <item><c>POST /submit</c>: Accepts a username and email, validates and sanitizes the input, and returns a success message if valid.</item>
        /// <item><c>GET /users/{username}</c>: Retrieves user information based on the provided username after sanitization and validation.</item>
        /// </list>
        /// </summary>
        /// <returns>The <see cref="IEndpointRouteBuilder"/> instance for chaining.</returns>
        public IEndpointRouteBuilder MapUserEndpoints()
        {
            app.MapPost("/submit", async (
                [FromForm] UserDto user,
                [FromServices] IUserRepository repo) =>
            {
                if (!ValidationHelpers.IsValidUsername(user.Username))
                    return Results.BadRequest("Invalid username.");

                if (!ValidationHelpers.IsValidEmail(user.Email))
                    return Results.BadRequest("Invalid email address.");

                var username = SanitizationHelpers.SanitizeText(user.Username);
                var email = SanitizationHelpers.SanitizeText(user.Email);

                if (await repo.GetUserByUsernameAsync(username) is not null)
                    return Results.Conflict("A user with this username already exists.");

                if (!await repo.AddUserAsync(username, email))
                    return Results.InternalServerError("Failed to save user data.");

                return Results.Ok("Data submitted successfully!");
            })
            .DisableAntiforgery()
            .WithSummary("Submit user data")
            .WithDescription("Accepts a username and email, validates and sanitizes the input, and returns a success message if valid.")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status500InternalServerError);

            app.MapGet("/users/{username}", async (
                [FromRoute] string username,
                [FromServices] IUserRepository repo) =>
            {
                var sanitizedUsername = SanitizationHelpers.SanitizeText(username);

                if (!ValidationHelpers.IsValidUsername(sanitizedUsername))
                    return Results.BadRequest("Invalid username.");

                var user = await repo.GetUserByUsernameAsync(sanitizedUsername);

                return user is null
                    ? Results.NotFound("User not found.")
                    : Results.Ok(user);
            })
            .WithSummary("Get user by username")
            .WithDescription("Retrieves user information based on the provided username after sanitization and validation.")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

            return app;
        }
    }
}
