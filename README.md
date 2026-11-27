# Survey Basket API

A production-style RESTful Web API for creating and managing surveys, built with **ASP.NET Core 10** and **Entity Framework Core**. The project goes beyond basic CRUD and focuses on the practices used in real-world backend systems: security, performance, observability, and maintainability.

## Live Demo

🔗 [API Documentation (Scalar)](https://surveybasket1.runasp.net/scalar/v1)

## About the Project

Survey Basket is a backend system that lets organizations create polls and collect answers from users. Administrators build polls with multiple questions and answer options, while users sign in, answer each poll once, and the system calculates the results and statistics.

### What the system does

- **Admins** create and manage polls, questions, and users, and control what each role is allowed to do.
- **Users** register, confirm their email, log in, view available polls, and submit their votes.
- **Results & statistics** are available per poll: number of votes, votes per day, votes per question, and votes per answer.
- **Background jobs** send notifications (such as a new poll announcement) without slowing down the API.

## Features

### Authentication & Authorization
- JWT Authentication with Refresh Tokens
- Permission-Based Authorization (roles and fine-grained permissions)
- Email Confirmation

### Architecture & Code Quality
- Result Pattern for predictable error handling
- Global Exception Handling
- Options Pattern for strongly typed configuration
- FluentValidation for request validation
- Mapster for object mapping

### Performance & Reliability
- Hybrid Cache
- Rate Limiting
- Health Checks
- Pagination, Filtering & Sorting

### Background Processing & Logging
- Background Jobs using Hangfire
- Audit Logging & Structured Logging with Serilog

### API Design
- API Versioning
- CORS Configuration
- OpenAPI documentation with Scalar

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
| Documentation | OpenAPI + Scalar |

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

5. Open the API docs at `https://localhost:<port>/scalar/v1`.

## What I Learned

Designing secure and scalable APIs, improving performance with caching and background jobs, protecting applications with authentication and rate limiting, and writing clean, maintainable code.
