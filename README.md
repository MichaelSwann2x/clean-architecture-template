# CleanArchTemplate

A starting point for ASP.NET Core 8 Web APIs built with Clean Architecture. It includes JWT accounts, todo lists and items, MySQL persistence with EF Core, MediatR CQRS handlers, FluentValidation, Swagger, health checks, and two test projects. Replace the todo domain with your own and keep the wiring.

## Stack

- .NET 8 and ASP.NET Core Web API
- MediatR 12 for CQRS commands and queries
- FluentValidation 11 with a MediatR pipeline behavior
- EF Core 8 with the Pomelo MySQL provider
- ASP.NET Core Identity with HS256 JWT access tokens
- xUnit test projects
- Swashbuckle Swagger UI
- Docker and Docker Compose with MySQL 8.4

## Architecture

```
CleanArch.Web            controllers, middleware, authentication setup, current user service
        |
CleanArch.Application    commands, queries, handlers, validators, DTOs, interfaces
        |
CleanArch.Domain         TodoList aggregate, TodoItem entity, domain events, guard rules

CleanArch.Infrastructure EF Core DbContext, Identity, JWT tokens, migrations, seeding
        (implements the interfaces declared in CleanArch.Application)
```

The dependency rule holds:

- `CleanArch.Domain` references no other project.
- `CleanArch.Application` references only `CleanArch.Domain`.
- `CleanArch.Infrastructure` references `CleanArch.Application` and `CleanArch.Domain`.
- `CleanArch.Web` references `CleanArch.Application` and `CleanArch.Infrastructure`.
- Controllers send MediatR requests. They contain no business rules.

## Project layout

```
src/CleanArch.Domain                  Entities, enums, domain events, domain exceptions
src/CleanArch.Application             CQRS features, validators, behaviors, DTOs, interfaces
src/CleanArch.Infrastructure          DbContext, EF configurations, Identity, JWT, migrations
src/CleanArch.Web                     Controllers, ProblemDetails middleware, Program.cs
tests/CleanArch.Application.UnitTests Domain, validator, and handler tests with EF InMemory
tests/CleanArch.Web.Tests             API integration tests with WebApplicationFactory
```

## Features

- Register and login through ASP.NET Core Identity. Access tokens carry the user id, email, display name, and role claims.
- Todo lists belong to one owner. Each list holds items with a title, notes, priority, optional due date, done flag, and completion time.
- List and item handlers always filter by the owner id from the token. A missing list and a list owned by another user both return 404.
- Validation runs in a MediatR pipeline behavior. Logging runs in a second behavior.
- Errors return ProblemDetails JSON: 400 for validation, 401 for missing or invalid tokens, 403 for forbidden roles, 404 for missing or unowned resources, 409 for domain conflicts, and 500 for unhandled errors.
- Startup applies EF Core migrations, creates the `Administrator` and `User` roles, and optionally seeds an administrator account from configuration.
- Swagger UI includes a Bearer security scheme.

## Endpoints

| Method | Path | Access | Purpose |
| --- | --- | --- | --- |
| POST | `/api/auth/register` | Public | Create an account and return a token with user info |
| POST | `/api/auth/login` | Public | Sign in and return a token with user info |
| GET | `/api/auth/me` | Bearer | Return the current user with roles |
| GET | `/api/todolists` | Bearer | Return the current user's lists with item counts |
| GET | `/api/todolists/{id}` | Bearer | Return one owned list with its items |
| POST | `/api/todolists` | Bearer | Create a list |
| PUT | `/api/todolists/{id}` | Bearer | Rename an owned list |
| DELETE | `/api/todolists/{id}` | Bearer | Delete an owned list and its items |
| POST | `/api/todolists/{listId}/items` | Bearer | Add an item to an owned list |
| PUT | `/api/todoitems/{id}` | Bearer | Update an owned item |
| POST | `/api/todoitems/{id}/complete` | Bearer | Mark an owned item as complete |
| DELETE | `/api/todoitems/{id}` | Bearer | Delete an owned item |
| GET | `/api/admin/stats` | Administrator | Count users, lists, items, and completed items |
| GET | `/api/admin/users` | Administrator | Return a paged user list with roles (`page`, `pageSize`) |
| PUT | `/api/admin/users/{userId}/roles` | Administrator | Replace roles from `Administrator` and `User` |
| GET | `/health/live` | Public | Liveness probe |

The API accepts and returns priority values as strings: `Low`, `Medium`, and `High`. See `CleanArchTemplate.http` for sample requests.

Sample request bodies:

```json
POST /api/auth/register
{ "email": "jane@example.com", "password": "Password1", "displayName": "Jane Doe" }

POST /api/todolists
{ "title": "Work" }

POST /api/todolists/1/items
{ "title": "Write report", "notes": "Draft first", "priority": "High", "dueDate": "2026-06-01T00:00:00Z" }

POST /api/todoitems/1/complete
(no body)

PUT /api/admin/users/USER_ID/roles
{ "roles": ["Administrator", "User"] }
```

## Run with Docker Compose

```bash
docker compose up --build
```

- API: http://localhost:8080
- Swagger UI: http://localhost:8080/swagger (Development environment)
- MySQL: localhost:3306, database `cleanarchtemplate`, user `cleanarch`, password `devpass`

The app waits for the MySQL health check before it starts. On startup it applies migrations and seeds roles and the admin account. The compose file sets `SeedAdmin__Email=admin@cleanarch.local` and `SeedAdmin__Password=Admin12345`. The values in `appsettings.Development.json` and the compose file are for local development only.

## Run locally

Prerequisites: .NET 8 SDK and a MySQL 8 server. Create the database `cleanarchtemplate` and a user that matches `ConnectionStrings:Default`, or override the connection string with the `ConnectionStrings__Default` environment variable.

```bash
dotnet restore
dotnet tool restore
dotnet run --project src/CleanArch.Web
```

Swagger UI: http://localhost:5080/swagger. In the Development environment, `appsettings.Development.json` holds the dev connection string and JWT signing key and seeds the admin account `admin@cleanarch.local` with password `Admin12345`. The base `appsettings.json` leaves the connection string and signing key empty, so the app fails at startup when they are missing. Set `ConnectionStrings__Default` and `Jwt__Key` for any shared environment.

Migrations are included in `src/CleanArch.Infrastructure/Persistence/Migrations`. After a model change, add a migration with the local tool:

```bash
dotnet tool run dotnet-ef -- migrations add YourMigrationName \
  --project src/CleanArch.Infrastructure \
  --startup-project src/CleanArch.Infrastructure \
  --output-dir Persistence/Migrations
```

## Configuration

| Setting | Development default | Notes |
| --- | --- | --- |
| `ConnectionStrings:Default` | `Server=localhost;Port=3306;Database=cleanarchtemplate;User=cleanarch;Password=devpass` | Override with environment variable `ConnectionStrings__Default` |
| `Jwt:Key` | Dev-only value in `appsettings.Development.json` | Empty in the base `appsettings.json`. Must be at least 32 bytes. Override with `Jwt__Key` |
| `Jwt:Issuer` | `CleanArchTemplate` | Must match between token creation and validation |
| `Jwt:Audience` | `CleanArchTemplate` | Must match between token creation and validation |
| `Jwt:ExpiryMinutes` | `60` | Access token lifetime |
| `SeedAdmin:Email` | `admin@cleanarch.local` in Development | Optional. Leave unset to skip admin seeding |
| `SeedAdmin:Password` | `Admin12345` in Development | Must satisfy the Identity password policy |
| `SeedAdmin:DisplayName` | `Local Administrator` in Development | Used when the admin account is created |
| `ASPNETCORE_ENVIRONMENT` | `Development` in compose | Swagger is enabled only in Development |
| `ASPNETCORE_URLS` | `http://+:8080` in the container | Local launch profile uses port 5080 |

## Tests

```bash
dotnet test -c Release
```

The tests run offline. They use EF Core InMemory and `WebApplicationFactory`, so they do not need MySQL or Docker.

- `CleanArch.Application.UnitTests` covers domain rules, validators, pipeline behavior, CQRS handlers, ownership checks, admin authorization, and role assignment.
- `CleanArch.Web.Tests` covers the health endpoint, register and login, the full todo flow, validation responses, user isolation, duplicate completion conflicts, unknown ids, and admin role checks.

## Design notes

- **Ownership over roles for todo data.** Todo handlers read the user id from the JWT and include it in every query. Only administrators can call `/api/admin/*` endpoints.
- **Domain events.** `TodoList` raises `TodoListCreatedEvent`, `TodoItemCreatedEvent`, and `TodoItemCompletedEvent` and keeps them in `DomainEvents`. The sample does not publish them to an external broker. Attach a dispatcher in the handlers or in `SaveChangesAsync` if you need side effects.
- **Private collections.** `TodoList.Items` is a read-only view over the private `_items` list. EF Core is configured to use the backing field, so handlers change items through aggregate methods.
- **Validation and errors.** FluentValidation validators live next to each command. `ExceptionHandlingMiddleware` converts validation, not found, forbidden, and domain exceptions into ProblemDetails responses.
- **Password policy.** Identity requires at least eight characters with an upper case letter, a lower case letter, and a digit.
- **Starting a new project.** Rename the solution and projects, replace `TodoList` and `TodoItem` with your domain, add features under `Application/Features`, update `ApplicationDbContext` and generate a migration, then change the seed admin values and JWT key.
- **Token storage.** Access tokens are returned in the JSON response and are not stored on the server. Add refresh tokens if you need long sessions.
