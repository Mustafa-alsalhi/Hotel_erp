# HotelPro — System Architecture

HotelPro follows **Clean Architecture** with strict dependency rules:

1. **HotelPro.Domain** (Zero external dependencies): Contains all domain entities, enums, domain exceptions (`NotFoundException`, `ConflictException`, `BusinessRuleException`, `ForbiddenException`, `UnauthorizedException`), `RoleNames`, and `PermissionsCatalog`.
2. **HotelPro.Application** (Depends only on Domain + FluentValidation): Contains DTOs, service contracts (`IAuthService`, `IReservationService`, `IBillingService`, etc.), FluentValidation validators, and `PagedResult<T>`.
3. **HotelPro.Infrastructure** (Depends on Application): Contains `ApplicationDbContext`, EF Core Fluent API entity configurations, migrations, `DbInitializer`, ASP.NET Core Identity (`ApplicationUser`, `ApplicationRole`), and all service implementations.
4. **HotelPro.API** (Depends on Application + Infrastructure): Contains RESTful Controllers, `GlobalExceptionHandlerMiddleware` (returning RFC 7807 `ProblemDetails`), `PermissionPolicyProvider` & `PermissionAuthorizationHandler`, JWT Bearer configuration, Rate Limiting, CORS, and Serilog.
5. **HotelPro.Tests**: Integration tests using `WebApplicationFactory<Program>` and isolated SQL Server LocalDB test databases.
