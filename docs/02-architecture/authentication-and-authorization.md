# Authentication and Authorization

SalesPlatform uses JWT bearer authentication, BCrypt password hashes, role claims, handler-level authorization guards, and tenant-bound tokens for reviewer sessions.

## Login Flow

Login is handled by:

- `SalesPlatform/src/SalesPlatform.API/Controllers/AuthController.cs`
- `SalesPlatform/src/SalesPlatform.Application/Auth/Handlers/LoginHandler.cs`

The handler:

1. Loads the employee by email.
2. Verifies the supplied password with BCrypt.
3. Generates a JWT if the credentials are valid.
4. Returns no token for invalid credentials.

Password hashing for employee creation uses BCrypt in:

- `SalesPlatform/src/SalesPlatform.Application/Employees/Handlers/CreateEmployeeHandler.cs`

## JWT Generation

JWT creation is implemented by:

- `SalesPlatform/src/SalesPlatform.Infrastructure/Identity/JwtTokenGenerator.cs`

Tokens include:

- Employee ID.
- Email.
- Role.
- Tenant session claim when a reviewer tenant context is active.

The signing key comes from `SALESPLATFORM_JWT_KEY`.

## JWT Validation

Bearer authentication is configured in:

- `SalesPlatform/src/SalesPlatform.API/Configuration/AuthenticationSetup.cs`

Validation requires:

- Valid token lifetime.
- Valid signing key.
- Tenant claim consistency when tenant context is active.

Issuer and audience validation are disabled in the current configuration; the signing key and lifetime are the primary token validation controls.

## Current User

HTTP requests use:

- `SalesPlatform/src/SalesPlatform.Infrastructure/Identity/CurrentUser.cs`

`CurrentUser` reads claims from the authenticated HTTP principal and exposes `EmployeeId` and `Role` to handlers.

Background services use:

- `SalesPlatform/src/SalesPlatform.Infrastructure/Identity/SystemCurrentUser.cs`

The system user allows scheduled jobs to run application commands without an HTTP principal.

## Authorization Placement

Authorization is enforced primarily in application handlers and guard classes, not only at controller attributes.

Examples:

- `SalesPlatform/src/SalesPlatform.Application/Authorization/AuthorizationGuard.cs`
- `SalesPlatform/src/SalesPlatform.Application/Employees/EmployeeGuards.cs`
- `SalesPlatform/src/SalesPlatform.Application/Leads/LeadGuards.cs`
- `SalesPlatform/src/SalesPlatform.Application/Analytics/AnalyticsGuards.cs`

This is important because handlers can be invoked from controllers and background jobs. Guarding only controllers would leave non-HTTP execution paths under-protected.

## Middleware Order

The API startup configures tenant resolution before authentication:

- `SalesPlatform/src/SalesPlatform.API/Program.cs`

Tenant context must be available before JWT validation so tenant-bound token checks can compare the token claim to the active reviewer session.

## Reviewer Tenant Binding

Reviewer sessions are tenant-scoped. When a reviewer token is issued inside a tenant context, the JWT includes the tenant session claim.

On later requests:

1. `TenantResolutionMiddleware` resolves `X-Tenant-Session-Id`.
2. JWT validation checks that the token tenant claim matches the active tenant context.
3. The tenant-aware DB connection factory routes repository calls to the correct database.

Relevant anchors:

- `SalesPlatform/src/SalesPlatform.API/Middleware/TenantResolutionMiddleware.cs`
- `SalesPlatform/src/SalesPlatform.Infrastructure/Tenancy/TenantAwareDbConnectionFactory.cs`
- `SalesPlatform/src/SalesPlatform.Infrastructure/Tenancy/TenantConstants.cs`

This prevents a token issued for one reviewer session from being replayed against another reviewer tenant.

