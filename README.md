# demo-gh300-v2 — Employee API

A production-ready ASP.NET Core **.NET 9** Web API for managing employees, backed by **Entity Framework Core** and **SQLite**.

## Features

- Full CRUD for employees (`/api/employees`) with paging
- EF Core with SQLite (database is created automatically on startup)
- Request validation via data annotations (automatic `400` `ValidationProblemDetails`)
- RFC 7807 `ProblemDetails` for errors (`404`, `409` duplicate email, `500`)
- Structured logging with `ILogger`
- Swagger / OpenAPI UI (`/swagger`)
- Health check endpoint (`/health`) including a database check
- Unit and integration tests (xUnit, in-memory SQLite, `WebApplicationFactory`)
- Dockerfile (multi-stage, runs as non-root) and GitHub Actions CI

## Project layout

```
EmployeeApi.sln
src/EmployeeApi/            Web API project
  Controllers/              EmployeesController
  Data/                     AppDbContext (EF Core)
  Dtos/                     Request/response contracts + validation
  Models/                   Employee entity
  Services/                 IEmployeeService / EmployeeService
tests/EmployeeApi.Tests/    Unit and integration tests
.github/workflows/ci.yml    Build, test and Docker image build
Dockerfile
```

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- Docker (optional)

## Run locally

```bash
dotnet run --project src/EmployeeApi --launch-profile http
```

Then open <http://localhost:5049/swagger>. Swagger is enabled in the `Development`
environment (or anywhere by setting `Swagger__Enabled=true`).

The SQLite connection string is configured in `appsettings.json`
(`ConnectionStrings:DefaultConnection`, default `Data Source=employees.db`) and can be overridden
with the `ConnectionStrings__DefaultConnection` environment variable.

## Build and test

```bash
dotnet build
dotnet test
```

## Docker

```bash
docker build -t employee-api .
docker run --rm -p 8080:8080 -v employee-data:/app/data employee-api
```

The API listens on port `8080`; the database is stored in the `/app/data` volume.
To enable Swagger in the container add `-e Swagger__Enabled=true`.

## API

| Method | Route                                  | Description                 | Responses           |
|--------|----------------------------------------|-----------------------------|---------------------|
| GET    | `/api/employees?page=1&pageSize=20`    | List employees (paged)      | 200, 400            |
| GET    | `/api/employees/{id}`                  | Get an employee             | 200, 404            |
| POST   | `/api/employees`                       | Create an employee          | 201, 400, 409       |
| PUT    | `/api/employees/{id}`                  | Update an employee          | 200, 400, 404, 409  |
| DELETE | `/api/employees/{id}`                  | Delete an employee          | 204, 404            |
| GET    | `/health`                              | Health check                | 200, 503            |

Example request body:

```json
{
  "firstName": "Ada",
  "lastName": "Lovelace",
  "email": "ada@example.com",
  "department": "Engineering",
  "position": "Software Engineer",
  "salary": 120000,
  "hireDate": "2024-01-15"
}
```

Validation rules: `firstName`/`lastName` required (≤ 100 chars), `email` required, valid and unique
(case-insensitive, ≤ 256 chars), `department`/`position` optional (≤ 100 chars),
`salary` between 0 and 10,000,000, `hireDate` required. `pageSize` must be between 1 and 100.

See `src/EmployeeApi/EmployeeApi.http` for ready-to-run requests.
