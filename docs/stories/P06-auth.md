# Story P06 — Auth: Local / Google / Facebook + JWT

- **Status:** Done
- **Part / Epic:** 6
- **Depends on:** P01, P05
- **Owner:** dev agent

## Goal
Issue app JWTs for local (email/password) and external (Google/Facebook) sign-in; keep verification in Infrastructure.

## Context / Dev Notes
- Local password: PBKDF2 (Rfc2898, SHA-256, 100k iterations, per-password salt), self-describing string `PBKDF2$iters$salt$hash`, constant-time verify.
- JWT: HMAC-SHA256, claims `sub`/`email`/`provider`/`jti`; issuer/audience/key/expiry from `Jwt` config.
- External: client sends provider token → API verifies (Google via `Google.Apis.Auth`; Facebook via Graph `debug_token` + `/me`) behind **`IExternalTokenVerifier`** so tests fake it. Upsert user by (provider, externalId).
- `AddAnnumAuth(config)` binds `Jwt` + `Auth` sections and registers hasher/token/verifier(HttpClient)/auth service.

## Tasks / Subtasks
- [x] `Auth/PasswordHasher.cs`, `Auth/JwtTokenService.cs`.
- [x] `Auth/IExternalTokenVerifier.cs` + `ExternalTokenVerifier.cs` (Google/Facebook), `AuthException.cs`.
- [x] `Auth/AuthService.cs` (register/login/external, email normalized to lowercase).
- [x] `Auth/JwtOptions.cs`, `ExternalAuthOptions.cs`, `AuthServiceCollectionExtensions.cs`.
- [x] Packages: System.IdentityModel.Tokens.Jwt 7.5.2, Google.Apis.Auth 1.68.0, Microsoft.Extensions.Http + Options.ConfigurationExtensions.

## Acceptance Criteria
- [x] Password hash/verify round-trips; wrong password fails; salted (two hashes differ).
- [x] JWT validates against configured params; carries sub/email.
- [x] Register→login works; duplicate email throws; external creates user once then reuses.

## Tests (QA gate)
- `Auth/PasswordHasherTests.cs`, `Auth/JwtTokenServiceTests.cs`, `Auth/AuthServiceTests.cs` (via SQLite `:memory:` + `FakeExternalTokenVerifier`). All green.

## Change Log / Decisions
- 2026-07-02 — Pinned Wilson (IdentityModel) to 7.5.2 to stay on the v7 line that ASP.NET Core 8 JwtBearer uses (avoids a v7/v8 conflict).
- 2026-07-02 — Auth failures throw `AuthException`; the API maps register→409, login/external→401.
