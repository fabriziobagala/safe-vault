# SafeVault

SafeVault is a security-focused ASP.NET Core Minimal API that demonstrates best practices for authentication, authorization, and input validation. It serves as a reference implementation for building secure web APIs with .NET 10.

## Table of Contents

- [Overview](#overview)
- [Technology Stack](#technology-stack)
- [Prerequisites](#prerequisites)
- [Configuration](#configuration)
- [Getting Started](#getting-started)
- [Architecture](#architecture)
- [Security Features](#security-features)
- [API Endpoints](#api-endpoints)
- [Running the Tests](#running-the-tests)

---

## Overview

SafeVault exposes a minimal set of HTTP endpoints organized around three concerns:

| Area | Responsibility |
|---|---|
| Authentication | Register, login, and logout via JWT Bearer tokens |
| Authorization | Role-based access control (`Admin` / `User`) |
| User data | Submit and retrieve user records with full input validation |

The project intentionally keeps the domain simple so that the security mechanisms are the focus, not the business logic.

---

## Technology Stack

| Component | Package / Version |
|---|---|
| Runtime | .NET 10 |
| Language | C# 14 |
| Web framework | ASP.NET Core Minimal APIs |
| ORM (Identity) | Entity Framework Core 10 + SQLite provider |
| Raw data access | Microsoft.Data.Sqlite 10 |
| Identity | Microsoft.AspNetCore.Identity.EntityFrameworkCore 10 |
| Authentication | Microsoft.AspNetCore.Authentication.JwtBearer 10 |
| Password hashing | Konscious.Security.Cryptography.Argon2 1.3.1 |
| Test framework | NUnit 4 + NUnit3TestAdapter 6 |
| Integration testing | Microsoft.AspNetCore.Mvc.Testing 10 |
| In-memory DB (tests) | Microsoft.EntityFrameworkCore.InMemory 10 |
| Coverage | coverlet.collector 8 |

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Visual Studio Code](https://code.visualstudio.com/) with the [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit) extension

---

## Configuration

### `appsettings.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=safevault.db",
    "IdentityConnection": "Data Source=identity.db"
  },
  "Jwt": {
    "Issuer": "SafeVault",
    "Audience": "SafeVaultUsers",
    "ExpiryMinutes": "30"
  }
}
```

### Secrets (required, not stored in source)

The following values must be supplied via [.NET User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) or environment variables. They are validated at startup and the application will not start without them.

| Key | Description |
|---|---|
| `Jwt__SecretKey` | HMAC-SHA256 signing key (minimum 32 characters recommended) |
| `Admin__Username` | Default admin account username |
| `Admin__Email` | Default admin account email |
| `Admin__Password` | Default admin account password |

Initialize user secrets for the project:

```bash
dotnet user-secrets init --project SafeVault/SafeVault.csproj
dotnet user-secrets set "Jwt__SecretKey" "your-secret-key-here" --project SafeVault/SafeVault.csproj
dotnet user-secrets set "Admin__Username" "your-username" --project SafeVault/SafeVault.csproj
dotnet user-secrets set "Admin__Email" "your-email" --project SafeVault/SafeVault.csproj
dotnet user-secrets set "Admin__Password" "your-password" --project SafeVault/SafeVault.csproj
```

---

## Getting Started

```bash
# Clone the repository
git clone <repository-url>
cd safe-vault

# Configure secrets (see Configuration section above)

# Run the application
dotnet run --project SafeVault/SafeVault.csproj
```

The application starts on the URL shown in the console output. A `SafeVault.http` file is included at the root for testing endpoints directly from VS Code.

On first startup, the application automatically:

1. Creates `safevault.db` and the `Users` table if they do not exist.
2. Creates `identity.db` and applies the Identity schema.
3. Seeds the `Admin` and `User` roles.
4. Creates the default admin account (if it does not already exist) using the values from `Admin` configuration.

---

## Architecture

The application is organized as a single ASP.NET Core project (`SafeVault`) with a companion test project (`SafeVault.Tests`).

```
safe-vault/
├── SafeVault/                               # Main application
│   ├── Data/
│   │   ├── ApplicationDbContext.cs          # Identity DbContext
│   │   ├── SqliteConnectionFactory.cs       # ADO.NET connection factory
│   │   └── SqliteDatabaseInitializer.cs     # DB file and schema init
│   ├── Dtos/
│   │   ├── LoginDto.cs                      # Login request
│   │   ├── RegisterDto.cs                   # Registration request
│   │   └── UserDto.cs                       # User request
│   ├── Endpoints/
│   │   ├── AdminEndpoints.cs                # /admin routes
│   │   ├── AuthEndpoints.cs                 # /auth routes
│   │   └── UserEndpoints.cs                 # /submit and /users routes
│   ├── Entities/
│   │   ├── ApplicationUser.cs               # IdentityUser + CreatedAt
│   │   └── User.cs                          # Application-layer user record
│   ├── Extensions/
│   │   ├── ApplicationBuilderExtensions.cs  # DB init and admin seeding
│   │   ├── ConfigurationExtensions.cs       # IConfiguration extensions
│   │   └── ServiceCollectionExtensions.cs   # DI registrations
│   ├── Helpers/
│   │   ├── SanitizationHelpers.cs           # XSS and injection sanitization
│   │   └── ValidationHelpers.cs             # Username and email validation
│   ├── Repositories/
│   │   ├── IUserRepository.cs               # User repository contract
│   │   └── UserRepository.cs                # Parameterized ADO.NET queries
│   ├── Services/
│   │   ├── Argon2PasswordHasher.cs          # Argon2id password hasher
│   │   ├── ITokenBlacklistService.cs        # Token blacklist contract
│   │   ├── TokenBlacklistService.cs         # In-memory jti blacklist
│   │   └── TokenService.cs                  # JWT generation
│   ├── Settings/
│   │   ├── AdminSettings.cs                 # Admin account config
│   │   └── JwtSettings.cs                   # JWT config
│   ├── wwwroot/
│   │   └── webform.html                     # HTML form for /submit
│   ├── appsettings.json                     # Default configuration
│   ├── appsettings.Testing.json             # Test environment overrides
│   └── Program.cs                           # Entry point
├── SafeVault.Tests/                         # NUnit tests
│   ├── Fixtures/
│   │   └── SafeVaultWebApplicationFactory.cs  # In-memory test host
│   ├── TestAuthentication.cs                # Auth flows and token revocation
│   ├── TestAuthorization.cs                 # Role-based access scenarios
│   ├── TestInputValidation.cs               # Sanitization unit tests
│   └── TestSecurityAttacks.cs               # SQL injection and XSS integration tests
├── SafeVault.http                           # HTTP requests for all endpoints
└── SafeVault.slnx                           # Solution file
```

### Dual-database design

Two SQLite databases are used to keep identity concerns isolated from application data:

| Database | File | Purpose |
|---|---|---|
| Identity | `identity.db` | ASP.NET Core Identity tables (users, roles, claims) |
| Application | `safevault.db` | `Users` table managed by `UserRepository` |

---

## Security Features

### Password hashing - Argon2id

The default ASP.NET Core Identity PBKDF2 hasher is replaced with **Argon2id** via `Argon2PasswordHasher<TUser>`:

| Parameter | Value |
|---|---|
| Salt size | 16 bytes (cryptographically random) |
| Hash size | 32 bytes |
| Degree of parallelism | 4 |
| Iterations | 3 |
| Memory size | 64 MB |

Hash comparison uses `CryptographicOperations.FixedTimeEquals` to prevent timing attacks.

### JWT authentication

Tokens are signed with **HMAC-SHA256** and validated on every request. Key settings:

- Issuer and audience validation are enabled.
- Clock skew is set to `TimeSpan.Zero` - tokens expire exactly when their `exp` claim says they do.
- Inbound claim-type mapping is disabled (`MapInboundClaims = false`) so standard JWT claim names (`sub`, `jti`, etc.) are preserved as-is.

### Token blacklist (logout)

`TokenBlacklistService` maintains an in-memory dictionary keyed by the token's `jti` claim. When a user logs out, the `jti` is added to the blacklist until the token's original expiry time. The `OnTokenValidated` event rejects any request that carries a revoked `jti`. Expired entries are purged on every write to prevent unbounded memory growth.

### Account lockout

ASP.NET Core Identity is configured to lock an account after **5 consecutive failed login attempts** for **5 minutes**.

### HTTPS enforcement

- `UseHttpsRedirection` is always active.
- **HSTS** is enabled in non-development environments with a max-age of **365 days**, `includeSubDomains`, and `preload`.

### Antiforgery

`AddAntiforgery` and `UseAntiforgery` are wired in. Individual endpoints opt out explicitly where appropriate (e.g. the form-based `/submit` endpoint).

### Input validation

`ValidationHelpers` applies compiled regex patterns before any data reaches the repository:

- **Username**: 3–30 characters, alphanumeric and underscores only (`^[a-zA-Z0-9_]{3,30}$`).
- **Email**: RFC 5322-inspired pattern requiring a valid local part, `@`, domain, and TLD.

### Input sanitization

`SanitizationHelpers.SanitizeText` applies three passes to every user-controlled string:

1. Strips all HTML tags (eliminates `<script>`, `<img onerror=…>`, etc.).
2. Removes dangerous URI schemes (`javascript:`, `vbscript:`, `data:`).
3. HTML-encodes remaining characters (`<`, `>`, `&`, `"`, `'`) via `WebUtility.HtmlEncode`.

### Parameterized queries

All database access in `UserRepository` uses ADO.NET parameterized commands - no string concatenation in SQL, eliminating SQL injection at the data layer.

### Role-based authorization

Two roles are seeded on startup: `Admin` and `User`. The `/admin/dashboard` endpoint requires the `Admin` role; `/admin/profile` requires any authenticated user. Role escalation through the registration endpoint is prevented by an allowlist check.

---

## API Endpoints

### Authentication - `/auth`

| Method | Path | Auth | Description |
|---|---|---|---|
| `POST` | `/auth/register` | None | Register a new user. Role defaults to `User` if an invalid role is supplied. |
| `POST` | `/auth/login` | None | Authenticate and receive a JWT token + role list. |
| `POST` | `/auth/logout` | Bearer | Revoke the current JWT token. |

#### Register

```json
// POST /auth/register
{
  "username": "alice",
  "email": "alice@example.com",
  "password": "Secret@99!",
  "role": "User"
}
```

Password requirements (enforced by Identity): minimum 8 characters, at least one digit, one lowercase letter, one uppercase letter, and one non-alphanumeric character.

#### Login

```json
// POST /auth/login
{
  "username": "alice",
  "password": "Secret@99!"
}

// 200 OK
{
  "token": "<jwt>",
  "roles": ["User"]
}
```

#### Logout

```http
POST /auth/logout
Authorization: Bearer <jwt>
```

### User data

| Method | Path | Auth | Description |
|---|---|---|---|
| `POST` | `/submit` | None | Submit a username/email pair via form data. |
| `GET` | `/users/{username}` | None | Retrieve a user record by username. |

#### Submit (form data)

```
POST /submit
Content-Type: application/x-www-form-urlencoded

Username=alice&Email=alice@example.com
```

Both fields are validated and sanitized before the record is persisted.

### Admin - `/admin`

| Method | Path | Auth | Description |
|---|---|---|---|
| `GET` | `/admin/dashboard` | Bearer + `Admin` role | Returns a welcome message and server timestamp. |
| `GET` | `/admin/profile` | Bearer | Returns the authenticated user's profile (username, email, roles, account creation date). |

---

## Running the Tests

```bash
dotnet test SafeVault.Tests/SafeVault.Tests.csproj
```

The test suite uses `WebApplicationFactory<Program>` with an **in-memory EF Core database** for Identity, so no external database or secrets are needed to run the tests.

### Test coverage

| Class | Type | What is tested |
|---|---|---|
| `TestAuthentication` | Unit + Integration | Argon2id hashing correctness, register/login/logout flows, token revocation |
| `TestAuthorization` | Integration | Role-based access: anonymous → 401, `User` role → 403 on admin routes, `Admin` role → 200 |
| `TestInputValidation` | Unit | `SanitizationHelpers` against SQL injection and XSS payloads |
| `TestSecurityAttacks` | Integration | SQL injection and XSS attack vectors in form fields and route parameters → 400 |
