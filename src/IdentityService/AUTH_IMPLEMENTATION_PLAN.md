# Identity Service — Register & Login Implementation Plan

Goal: add `POST /auth/register`, `POST /auth/login`, and `POST /auth/refresh` to **IdentityService.Api**, reachable through **RestYarpGateway**, with no real database — hardcoded in-memory "tables" standing in for persistence. Built with **MediatR + CQRS** and a short-lived **access token (JWT, 10 min)** + long-lived **rotating refresh token** pair, so the frontend can silently refresh without forcing re-login.

Structure (as actually built, feature-folder style):
- `IdentityService.Application/IdentityModule/{Command, Query, Contract/IRepository, Contract/IService}`
- `IdentityService.Infrastructure/IdentityModule/{Repository, Service}`
- `IdentityService.Domain/Dto/{CreateUserDto, LoginUserDto, AccessTokenDto}` — the request/response shapes. MediatR commands **inherit** from these Dto records (e.g. `RegisterCommand : CreateUserDto, IRequest<AccessTokenDto>`), so there's one shape, not a duplicate "Contract" DTO layer.
- `Shared.Common/Domain/Model` — cross-service table models (`User`, `RefreshToken`), both keyed by `Guid`.

Packages to add:
- `IdentityService.Application`: `MediatR`
- `IdentityService.Infrastructure`: `Microsoft.AspNetCore.Identity` (just for `PasswordHasher<T>` — no DB, no full Identity system) + `Microsoft.IdentityModel.Tokens` / `System.IdentityModel.Tokens.Jwt` (JWT signing)
- `IdentityService.Api`: `Microsoft.AspNetCore.Authentication.JwtBearer`

### Access/refresh token flow

1. Register or Login → returns an **access token** (JWT, expires in **10 minutes**) + a **refresh token** (opaque random string, expires in days).
2. The server never stores the raw refresh token — only its **hash** (`RefreshToken.TokenHash`), same principle as password hashing. The raw value is returned to the client once and never persisted.
3. Frontend calls protected APIs with the access token until it expires, then silently calls `POST /auth/refresh` with the refresh token.
4. Server hashes the incoming refresh token, looks it up, validates `IsActive` (not expired, not revoked). If valid: **rotates** it — revokes the old row (`RevokedAtUtc`, `ReplacedByTokenHash`), issues a brand-new access token + brand-new refresh token, persists the new row's hash, returns both. If an already-used/revoked refresh token is replayed → `401` (reuse detection).

---

## Phase 0 — Fix gateway routing first

File: `RestYarpGateway/appsettings.json` (config lives here now, not `.Development.json` — ✅ fine).

- ✅ **Done**: `bff-secure` double-slash typo fixed.
- ✅ **Done**: `PathRemovePrefix` transform added on both `identity-login` and `bff-secure`, so `IdentityService.Api` can own clean internal routes (`/auth/register`, `/auth/login`, `/auth/refresh`):

```json
"identity-login": {
  "ClusterId": "identity",
  "Match": { "Path": "/api/v1/identity/{**catch-all}" },
  "Transforms": [ { "PathRemovePrefix": "/api/v1/identity" } ]
}
```

External caller hits `POST https://gateway/api/v1/identity/auth/register` → Identity API sees `POST /auth/register`.

---

## Phase 1 — Shared table models + Domain contracts

### 1.1 — `Shared.Common/Domain/Model/` (cross-service table models)

- `User.cs` — ✅ **done** (`Id` is `Guid`):
  ```csharp
  namespace Shared.Common.Domain.Model;

  public class User
  {
      public Guid Id { get; set; }
      public string Email { get; set; } = default!;
      public string PasswordHash { get; set; } = default!;
      public string FullName { get; set; } = default!;
      public DateTime CreatedAtUtc { get; set; }
  }
  ```

- `RefreshToken.cs` — ✅ **done**:
  ```csharp
  namespace Shared.Common.Domain.Model;

  public class RefreshToken
  {
      public Guid Id { get; set; }
      public Guid UserId { get; set; }
      public required string TokenHash { get; set; }
      public DateTime CreatedAtUtc { get; set; }
      public DateTime ExpiresAtUtc { get; set; }
      public DateTime? RevokedAtUtc { get; set; }
      public string? ReplacedByTokenHash { get; set; }

      public bool IsExpired => DateTime.UtcNow >= ExpiresAtUtc;
      public bool IsRevoked => RevokedAtUtc is not null;
      public bool IsActive => !IsRevoked && !IsExpired;
  }
  ```

(The earlier generic `IRepositoryBase<T>` / `RepositoryBase` scaffolding and `IIdentityRepository`/`IIdentityService` stubs were removed per your call to keep things simple — plain `IUserRepository`/`IRefreshTokenRepository` instead.)

### 1.2 — `IdentityService.Domain/Dto/` (request/response shapes)

- `CreateUserDto.cs` — ⏳ pending:
  ```csharp
  namespace IdentityService.Domain.Dto;

  public record CreateUserDto(string Email, string Password, string FullName);
  ```
- `LoginUserDto.cs` — ⏳ pending:
  ```csharp
  namespace IdentityService.Domain.Dto;

  public record LoginUserDto(string Email, string Password);
  ```
- `AccessTokenDto.cs` — ⏳ pending (the shared response returned by register/login/refresh):
  ```csharp
  namespace IdentityService.Domain.Dto;

  public record AccessTokenDto(
      string AccessToken,
      DateTime AccessTokenExpiresAtUtc,
      string RefreshToken,
      DateTime RefreshTokenExpiresAtUtc,
      Guid UserId,
      string Email,
      string FullName);
  ```

### 1.3 — `IdentityService.Domain/Exceptions/`

- `EmailAlreadyExistsException.cs` — ✅ done
- `InvalidCredentialsException.cs` — ✅ done
- `InvalidRefreshTokenException.cs` — ⏳ pending (thrown when a refresh token is missing/expired/already revoked)

`IdentityService.Domain` → `Shared.Common` project reference — ✅ done.

---

## Phase 2 — Application layer (`IdentityService.Application`) — MediatR + CQRS

Project references (✅ already done): `IdentityService.Domain`, `Shared.Common`.
Still needed: NuGet package `MediatR`.

### 2.1 — `IdentityModule/Contract/IRepository/`

- `IUserRepository.cs` — ⏳ pending (file exists, currently empty):
  ```csharp
  Task<User?> GetByEmailAsync(string email);
  Task AddAsync(User user);
  Task<bool> ExistsByEmailAsync(string email);
  ```
- `IRefreshTokenRepository.cs` — ⏳ pending (new file):
  ```csharp
  Task<RefreshToken?> GetByTokenHashAsync(string tokenHash);
  Task AddAsync(RefreshToken token);
  Task RevokeAsync(RefreshToken token, string? replacedByTokenHash);
  ```

### 2.2 — `IdentityModule/Contract/IService/`

- `IPasswordHasher.cs` — ⏳ pending: `string Hash(string password);` / `bool Verify(string hash, string password);`
- `ITokenService.cs` — ⏳ pending:
  ```csharp
  (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(User user);
  (string Token, string TokenHash, DateTime ExpiresAtUtc) GenerateRefreshToken();
  string HashToken(string rawToken); // used to hash an incoming refresh token for lookup
  ```

### 2.3 — `IdentityModule/Command/`

Each command **inherits** the matching Domain Dto (so the HTTP body binds straight to it) and is an `IRequest<AccessTokenDto>`, with its handler beside it:

- `RegisterCommand.cs`:
  ```csharp
  public record RegisterCommand(string Email, string Password, string FullName)
      : CreateUserDto(Email, Password, FullName), IRequest<AccessTokenDto>;
  ```
  `RegisterCommandHandler` — `ExistsByEmailAsync` → throw `EmailAlreadyExistsException`; hash password; `AddAsync` user; generate access token + raw refresh token (+ its hash); `AddAsync` the `RefreshToken` row (hash only); return `AccessTokenDto` (with the **raw** refresh token, not the hash).

- `LoginCommand.cs`:
  ```csharp
  public record LoginCommand(string Email, string Password)
      : LoginUserDto(Email, Password), IRequest<AccessTokenDto>;
  ```
  `LoginCommandHandler` — `GetByEmailAsync` → throw `InvalidCredentialsException` if not found or password mismatch; generate + persist token pair same as register; return `AccessTokenDto`.

- `RefreshTokenCommand.cs`:
  ```csharp
  public record RefreshTokenCommand(string RefreshToken) : IRequest<AccessTokenDto>;
  ```
  `RefreshTokenCommandHandler` — hash the incoming `RefreshToken`, `GetByTokenHashAsync` → throw `InvalidRefreshTokenException` if missing or `!IsActive`; `RevokeAsync` the old row (set `ReplacedByTokenHash`); generate a **new** access+refresh pair; `AddAsync` the new row; return `AccessTokenDto`.

### 2.4 — `IdentityModule/Query/`

Nothing required for this pass (reserved for later, e.g. a `GetCurrentUserQuery` behind `/auth/me`). Leave empty.

### 2.5 — DI + MediatR registration

`Extensions/DependencyInjection.cs` → `AddApplication(this IServiceCollection services)`:
```csharp
services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
```

---

## Phase 3 — Infrastructure layer (`IdentityService.Infrastructure`)

Needs: project reference to `IdentityService.Application` (+ Domain, `Shared.Common` transitively) — ❌ not added yet. Folders `IdentityModule/Repository` and `IdentityModule/Service` already exist but are empty.

### 3.1 — `Persistence/` (new folder)
- `MockUserStore.cs` — in-memory store, singleton, seeded with 1 test user (e.g. `test@propelinc.com` / `Password123!`, pre-hashed at startup).
- `MockRefreshTokenStore.cs` — in-memory store keyed by `TokenHash`, singleton.

### 3.2 — `IdentityModule/Repository/`
- `UserRepository.cs` implementing `IUserRepository` against `MockUserStore`.
- `RefreshTokenRepository.cs` implementing `IRefreshTokenRepository` against `MockRefreshTokenStore`.

### 3.3 — `IdentityModule/Service/`
- `PasswordHasher.cs` implementing `IPasswordHasher` — wraps `Microsoft.AspNetCore.Identity.PasswordHasher<User>`.
- `JwtTokenService.cs` implementing `ITokenService`:
  - `GenerateAccessToken` → signed JWT, claims (`sub`, `email`, `name`), expiry = `Jwt:AccessTokenExpiryMinutes` (10) from config.
  - `GenerateRefreshToken` → cryptographically random opaque string (e.g. `Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))`), expiry = `Jwt:RefreshTokenExpiryDays` from config, plus its SHA-256 hash for storage.
  - `HashToken` → SHA-256 of a raw token string, used both when generating and when validating an incoming refresh token.

### 3.4 — DI
`Extensions/DependencyInjection.cs` → `AddInfrastructure(this IServiceCollection services, IConfiguration config)` registering stores (singleton), repositories, password hasher, token service, and binding the `Jwt` config section.

---

## Phase 4 — Api layer (`IdentityService.Api`)

1. **Project references**: `IdentityService.Api` → `Application` + `Infrastructure`.

2. **appsettings.json**:
   ```json
   "Jwt": {
     "Key": "dev-only-super-secret-key-change-me-later",
     "Issuer": "IdentityService",
     "Audience": "RestBackendClients",
     "AccessTokenExpiryMinutes": 10,
     "RefreshTokenExpiryDays": 7
   }
   ```

3. **Program.cs** (currently still the default weather-forecast template — not started):
   - `builder.Services.AddApplication(); builder.Services.AddInfrastructure(builder.Configuration);`
   - `AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(...)` validating against `Jwt:Key/Issuer/Audience` (only ever validates **access tokens** — refresh tokens are opaque and validated manually in `RefreshTokenCommandHandler`). `AddAuthorization()`.
   - Exception → HTTP status mapping (`IExceptionHandler` or per-endpoint try/catch):
     - `EmailAlreadyExistsException` → `409 Conflict`
     - `InvalidCredentialsException` / `InvalidRefreshTokenException` → `401 Unauthorized`
   - `app.UseAuthentication(); app.UseAuthorization();`
   - `app.MapAuthEndpoints();`

4. **Endpoints** (`Endpoints/AuthEndpoints.cs`), using `ISender`:
   - `POST /auth/register` → body binds to `RegisterCommand` → `201 Created` with `AccessTokenDto`.
   - `POST /auth/login` → body binds to `LoginCommand` → `200 OK` with `AccessTokenDto`.
   - `POST /auth/refresh` → body binds to `RefreshTokenCommand` → `200 OK` with rotated `AccessTokenDto`.
   - Optional: `GET /auth/me` (`.RequireAuthorization()`) returning claims from the access token.

5. **`IdentityService.Api.http`** — sample requests for register/login/refresh, both direct-to-service and through the gateway port.

---

## Phase 5 — End-to-end verification

1. Run `RestYarpGateway` + `IdentityService.Api` together.
2. Through the gateway:
   - Register (new email) → `201` + access+refresh tokens.
   - Register same email again → `409`.
   - Login (seeded user, correct password) → `200` + access+refresh tokens.
   - Login wrong password → `401`.
   - `POST /auth/refresh` with the refresh token from login → `200` + a **new** access token and a **new** refresh token.
   - Re-send the same (now-rotated) refresh token again → `401` (reuse detection).
   - `GET /auth/me` with the access token → `200`; after it expires (or with `AccessTokenExpiryMinutes` temporarily lowered for testing) → `401`.

---

## Explicitly deferred (not in this pass)

- Real persistence (EF Core + actual DB) — repositories are drop-in replaceable; `User`/`RefreshToken` already live in `Shared.Common`.
- `POST /auth/logout`, password reset, email verification, roles/permissions beyond a single implicit "User" role.
- Rate limiting / lockout on failed logins.
- BFF-side integration — out of scope until this service works standalone through the gateway.

---

## Suggested build order (do these one at a time)

1. Phase 0 — gateway `PathRemovePrefix` transform
2. Phase 1 — `IdentityService.Domain/Dto` records + `InvalidRefreshTokenException` (everything else in Phase 1 is done)
3. Phase 2 — Application: `MediatR` package, `IUserRepository`/`IRefreshTokenRepository`/`IPasswordHasher`/`ITokenService` interfaces, Commands + Handlers, DI/MediatR registration
4. Phase 3 — Infrastructure: project references, mock stores, repositories, password hasher, JWT token service, DI extension
5. Phase 4 — Api: wire DI, JWT bearer auth, exception→status mapping, endpoints, appsettings, `.http` samples
6. Phase 5 — manual end-to-end test through the gateway, including refresh rotation and reuse-detection
