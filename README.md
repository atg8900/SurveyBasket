
# Survey Basket API

A production-style RESTful Web API for managing surveys, built with **ASP.NET Core 10** and **Entity Framework Core**. The project goes beyond basic CRUD and focuses on the practices used in real-world backend systems: security, performance, observability, and maintainability.

## Features

- **Authentication & Authorization**
  - JWT Authentication with Refresh Tokens
  - Permission-Based Authorization
  - Email Confirmation
- **Architecture & Code Quality**
  - Result Pattern for error handling
  - Global Exception Handling
  - Options Pattern
  - FluentValidation for request validation
  - Mapster for object mapping
- **Performance & Reliability**
  - Hybrid Cache
  - Rate Limiting
  - Health Checks
  - Pagination, Filtering & Sorting
- **Background Processing & Logging**
  - Background Jobs using Hangfire
  - Audit Logging & Structured Logging with Serilog
- **API Design**
  - API Versioning
  - CORS Configuration
  - Swagger / OpenAPI documentation

## Tech Stack

| Category | Technology |
|----------|------------|
| Framework | ASP.NET Core 10 (.NET 10) |
| ORM | Entity Framework Core |
| Database | SQL Server |
| Background Jobs | Hangfire |
| Logging | Serilog |
| Validation | FluentValidation |
| Mapping | Mapster |
| Documentation | Swagger |

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server

### Setup

1. Clone the repository:
   ```bash
   git clone https://github.com/atg8900/SurveyBasket.git
   cd SurveyBasket/SurveyBasket.Api
   ```

2. Configure secrets using User Secrets:
   ```bash
   dotnet user-secrets init
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your-connection-string>"
   dotnet user-secrets set "ConnectionStrings:HangfireConnection" "<your-hangfire-connection-string>"
   dotnet user-secrets set "Jwt:Key" "<your-secret-key-min-32-chars>"
   dotnet user-secrets set "MailSettings:Password" "<your-smtp-password>"
   dotnet user-secrets set "HangfireSettings:Username" "<dashboard-username>"
   dotnet user-secrets set "HangfireSettings:Password" "<dashboard-password>"
   ```

3. Apply database migrations:
   ```bash
   dotnet ef database update
   ```

4. Run the project:
   ```bash
   dotnet run
   ```

5. Open Swagger at `https://localhost:<port>/swagger`.

## What I Learned

Designing secure and scalable APIs, improving performance with caching and background jobs, and writing clean, maintainable code.

## Author

**Nourhan Gamil ElTalawy**
Full Stack .NET Developer
