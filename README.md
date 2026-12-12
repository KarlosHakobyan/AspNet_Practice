# ASP.NET Practice

A multi-layered ASP.NET Core application built to practice backend development, RESTful APIs, authentication, authorization, and software architecture using C# and .NET 8.

## Overview

**AspNet Practice** is a web application that combines ASP.NET Core MVC and Web API in a unified hosting environment.

The project follows a layered architecture to separate presentation, business logic, data access, and domain responsibilities. It also demonstrates JWT-based authentication, role-based authorization, and Entity Framework Core integration with Microsoft SQL Server.

## Technologies

- **C#**
- **.NET 8**
- **ASP.NET Core MVC**
- **ASP.NET Core Web API**
- **Entity Framework Core**
- **Microsoft SQL Server**
- **ASP.NET Core Identity**
- **JWT Authentication**
- **Dependency Injection**
- **Razor Views**
- **RESTful API**
- **Visual Studio 2022**

## Architecture

The solution is organized into separate projects to maintain clear responsibilities and improve maintainability.

```text
AspNet_Practice/
│
├── AspNet.Host/
│   └── Unified application host
│
├── AspNet/
│   └── Web API layer
│
├── AspNet.MVC/
│   └── MVC presentation layer
│
├── AspNet.BLL/
│   └── Business Logic Layer
│
├── AspNet.Data/
│   └── Data Access Layer
│
├── AspNet.Domain/
│   └── Domain entities and models
│
└── README.md
```

### Project Responsibilities

| Project | Responsibility |
|---|---|
| `AspNet.Host` | Unified application startup and configuration |
| `AspNet` | RESTful API endpoints and API configuration |
| `AspNet.MVC` | MVC controllers, views, and user interface |
| `AspNet.BLL` | Business logic and application services |
| `AspNet.Data` | Database access and Entity Framework Core |
| `AspNet.Domain` | Domain entities and core models |

## Key Features

### Authentication & Authorization

- JWT-based authentication.
- ASP.NET Core Identity integration.
- Role-based authorization.
- Protected application endpoints.
- Customer registration.
- User login and authentication.

### User Roles

The application supports three user roles:

- **Admin** – Administrative access.
- **Manager** – Management-level access.
- **Customer** – Standard customer access.

Newly registered users are assigned the Customer role.

### Backend

- ASP.NET Core Web API.
- RESTful endpoint structure.
- Business logic separation.
- Dependency Injection.
- Entity Framework Core.
- SQL Server integration.

### Application Hosting

The `AspNet.Host` project combines MVC and Web API into a single application process.

This allows the application to run as one deployable web application while keeping the underlying projects separated.

## Getting Started

### Prerequisites

Before running the project, make sure you have:

- Visual Studio 2022
- .NET 8 SDK
- Microsoft SQL Server
- SQL Server Management Studio (SSMS), recommended

### 1. Clone the Repository

```bash
git clone https://github.com/KarlosHakobyan/AspNet_Practice.git
```

```bash
cd AspNet_Practice
```

### 2. Configure the Database

Configure your SQL Server connection string in the application's configuration.

Example:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=YOUR_DATABASE;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Use your own SQL Server connection details.

### 3. Configure JWT Settings

Configure the JWT settings using your local configuration or environment variables.

Example:

```json
{
  "JwtSettings": {
    "Issuer": "YourIssuer",
    "Audience": "YourAudience",
    "SecretKey": "YOUR_SECRET_KEY",
    "ExpirationInMinutes": 30
  }
}
```

**Important:** Never commit real database credentials or JWT secrets to source control.

### 4. Restore Dependencies

```bash
dotnet restore
```

### 5. Build the Solution

```bash
dotnet build
```

### 6. Run the Application

Run the unified host project:

```bash
dotnet run --project AspNet.Host/AspNet.Host.csproj
```

The application will start using the configured launch profile.

## Configuration

The application uses environment-specific configuration files:

- `appsettings.json`
- `appsettings.Development.json`
- `appsettings.Production.json`

Sensitive configuration values, such as database credentials and JWT secrets, should be provided through environment variables or another secure configuration provider.

## Deployment

The application is structured for deployment as a single ASP.NET Core application through the `AspNet.Host` project.

The project has been prepared for deployment using MonsterASP hosting with SQL Server.

## Learning Objectives

This project demonstrates practical experience with:

- Building ASP.NET Core applications.
- Designing multi-layered architectures.
- Separating business logic from presentation and data access.
- Developing RESTful Web APIs.
- Integrating MVC with Web API.
- Implementing JWT authentication.
- Managing users and roles with ASP.NET Core Identity.
- Working with Entity Framework Core and SQL Server.
- Configuring applications for different environments.
- Preparing ASP.NET Core applications for deployment.

## Author

**Karlos Hakobyan**

- GitHub: [@KarlosHakobyan](https://github.com/KarlosHakobyan)

---

*Built with C#, ASP.NET Core 8, and SQL Server.*
