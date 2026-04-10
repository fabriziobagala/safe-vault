using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SafeVault.Data;
using SafeVault.Entities;
using SafeVault.Services;
using SafeVault.Settings;

namespace SafeVault.Extensions;

/// <summary>
/// Extension methods for <see cref="IServiceCollection"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds HSTS services to enforce HTTPS in production environments.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining.</returns>
        public IServiceCollection AddHttpsEnforcement()
        {
            services.AddHsts(options =>
            {
                options.MaxAge = TimeSpan.FromDays(365);
                options.IncludeSubDomains = true;
                options.Preload = true;
            });

            return services;
        }

        /// <summary>
        /// Adds SQLite database services.
        /// </summary>
        /// <param name="configuration">The application configuration.</param>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the connection string is not found.</exception>
        public IServiceCollection AddSqliteDatabase(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                                   ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection not configured.");

            services.AddSingleton(new SqliteConnectionFactory(connectionString));
            services.AddSingleton<SqliteDatabaseInitializer>();

            return services;
        }

        /// <summary>
        /// Adds Identity services for user authentication and authorization.
        /// </summary>
        /// <param name="configuration">The application configuration.</param>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the connection string is not found.</exception>
        public IServiceCollection AddIdentityServices(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("IdentityConnection")
                                   ?? throw new InvalidOperationException("ConnectionStrings:IdentityConnection not configured.");

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(connectionString));

            services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // Replace the default PBKDF2 hasher with Argon2id
            services.AddScoped<IPasswordHasher<ApplicationUser>, Argon2PasswordHasher<ApplicationUser>>();

            services.AddSingleton<ITokenBlacklistService, TokenBlacklistService>();
            services.AddScoped<TokenService>();

            services.AddOptions<AdminSettings>()
                .BindConfiguration("Admin")
                .ValidateDataAnnotations()
                .ValidateOnStart();

            return services;
        }

        /// <summary>
        /// Adds JWT authentication services with token validation and blacklist support.
        /// </summary>
        /// <param name="configuration">The application configuration.</param>
        /// <returns>The <see cref="IServiceCollection"/> instance for chaining.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the JWT configuration is missing or invalid.</exception>
        public IServiceCollection AddJwtAuthentication(IConfiguration configuration)
        {
            services.AddOptions<JwtSettings>()
                .BindConfiguration("Jwt")
                .ValidateDataAnnotations()
                .ValidateOnStart();

            var jwtSettings = configuration.GetRequiredSection("Jwt").Get<JwtSettings>()
                              ?? throw new InvalidOperationException("Jwt section not configured.");

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                // Disable automatic claim-type mapping (e.g. sub → ClaimTypes.NameIdentifier).
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                    ClockSkew = TimeSpan.Zero
                };

                // Reject any token whose JTI appears in the blacklist
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        var blacklist = context.HttpContext.RequestServices
                            .GetRequiredService<ITokenBlacklistService>();

                        var jti = context.Principal?
                            .FindFirstValue(JwtRegisteredClaimNames.Jti);

                        if (jti is not null && blacklist.IsRevoked(jti))
                            context.Fail("Token has been revoked.");

                        return Task.CompletedTask;
                    }
                };
            });

            return services;
        }
    }
}
