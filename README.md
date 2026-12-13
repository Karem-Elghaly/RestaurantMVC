# Marea – Restaurant Ordering & Management Platform

![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-5C2D91)
![Entity Framework Core](https://img.shields.io/badge/EF%20Core-9.0-512BD4)
![SQL Server](https://img.shields.io/badge/Database-SQL%20Server-CC2927?logo=microsoftsqlserver)
![Architecture](https://img.shields.io/badge/Architecture-Clean%20Architecture-success)

**Marea** is a full-featured restaurant ordering and management platform built with ASP.NET Core 9 MVC.

The platform provides a complete restaurant management experience, allowing customers to browse menus, place delivery orders, make online payments, reserve tables, and track their orders in real time.

Restaurant administrators and staff can manage daily operations through a dedicated dashboard, including orders, reservations, menu items, promotions, users, and business analytics.

The project was developed end-to-end, covering application architecture, database design, business logic, authentication, payment integration, real-time communication, security, and user interface development.

---

## Table of Contents

- [Key Features](#key-features)
- [Technology Stack](#technology-stack)
- [Architecture](#architecture)
- [Engineering Highlights](#engineering-highlights)
- [Database and Business Logic](#database-and-business-logic)
- [Testing](#testing)
- [Getting Started](#getting-started)
- [Configuration](#configuration)
- [Demo Accounts](#demo-accounts)
- [Roadmap](#roadmap)
- [Author](#author)

## Key Features

### Customer Features

- **Menu Browsing:** Browse dishes with search, category filters, sorting, and pagination.
- **Dish Details:** View detailed dish information, submit eligible reviews, and manage favorites.
- **Shopping Cart:** Supports guest and authenticated carts, with automatic cart merging after login.
- **Flexible Checkout:** Place orders using cash on delivery or online card payments.
- **Promo Codes:** Apply promotional discounts with real-time price previews.
- **Order History:** View previous orders and their current statuses.
- **Live Order Tracking:** Track order status changes instantly using SignalR without refreshing the page.
- **Table Reservations:** Book restaurant tables with automatic table assignment based on availability and capacity.

### Admin and Staff Features

- **Admin Dashboard:** Monitor daily sales, pending orders, reservations, revenue, sales trends, and popular dishes.
- **Order Management:** Manage orders through a controlled status workflow.
- **Real-Time Notifications:** Automatically notify customers when their order status changes.
- **Payment Management:** Process eligible Stripe refunds when paid orders are cancelled.
- **Menu Management:** Create, update, and manage dishes and categories.
- **Table Management:** Manage restaurant tables and reservation availability.
- **Promotion Management:** Create and manage discount codes.
- **Reservation Management:** Approve or decline customer reservations.
- **User Management:** Manage Admin, Staff, and Customer roles with safeguards against removing the last administrator.
- **Secure Image Uploads:** Validate uploaded images before storing them.

## Technology Stack

| Area | Technology |
|---|---|
| Framework | ASP.NET Core 9 MVC |
| Language | C# |
| Frontend | Razor Views, HTML, CSS, Bootstrap 5, JavaScript |
| Database | SQL Server |
| ORM | Entity Framework Core 9 |
| Authentication | ASP.NET Core Identity |
| Authorization | Role-Based Authorization |
| Real-Time Communication | SignalR |
| Payment Integration | Stripe Checkout, Webhooks, Refunds |
| Validation | FluentValidation |
| Object Mapping | Mapperly |
| Logging | Serilog |
| Charts | Chart.js |
| Architecture | Clean Architecture |
| Design Patterns | Repository, Unit of Work, Decorator, Options, Result |

## Architecture

The application follows **Clean Architecture**, separating business logic from infrastructure and presentation concerns.

The solution is organized into four main projects:

```text
src/
├── Restaurant.Domain/
│   ├── Entities/
│   └── Enums/
│
├── Restaurant.Application/
│   ├── Services/
│   ├── DTOs/
│   ├── Validators/
│   ├── Mappers/
│   └── Interfaces/
│
├── Restaurant.Infrastructure/
│   ├── Data/
│   ├── Repositories/
│   ├── Identity/
│   └── Payments/
│
└── Restaurant.Web/
    ├── Controllers/
    ├── Views/
    ├── Hubs/
    ├── Middleware/
    └── Configuration/
```

### Dependency Flow

```mermaid
flowchart TD
    Web --> Application
    Web --> Infrastructure
    Infrastructure --> Application
    Application --> Domain
```

### Design Patterns

- **Repository Pattern:** Abstracts data access operations.
- **Unit of Work:** Coordinates database operations.
- **Decorator Pattern:** Implements menu caching without changing the underlying service.
- **Options Pattern:** Manages strongly typed application configuration.
- **Result Pattern:** Handles expected business failures without relying on exceptions for normal application flow.

## Engineering Highlights

### Reliable Payment Processing

- Stripe Checkout integration for online card payments.
- Webhook signature verification to ensure incoming events are authentic.
- Idempotent webhook processing to prevent duplicate payment operations.
- Payment verification through Stripe rather than trusting browser redirects.
- Refund support for eligible cancelled paid orders.

### Order Management

- Controlled order state transitions.
- Validation of business rules before changing order status.
- Payment verification before allowing paid orders to proceed to preparation.
- Price and dish-name snapshots stored with order items to preserve historical order information.

### Reservation Management

- Automatic assignment of the smallest available table that meets the requested capacity.
- Prevention of overlapping reservations within the defined two-hour booking window.
- Limits on upcoming reservations per customer.

### Security

- ASP.NET Core Identity authentication.
- Role-Based Authorization.
- CSRF protection for state-changing requests.
- Content Security Policy (CSP) and security headers.
- Account lockout and rate limiting.
- Protection against Insecure Direct Object References (IDOR).
- Open redirect protection.
- Image validation using file signatures.
- Administrative role-change safeguards.

### Performance and User Experience

- Menu caching using the Decorator Pattern.
- Token-based cache invalidation after administrative changes.
- Server-side pagination and filtering.
- Progressive enhancement: forms remain functional without JavaScript.
- AJAX enhancements for a smoother user experience.
- Accessible UI with keyboard navigation, visible focus indicators, and reduced-motion support.

## Database and Business Logic

The application uses SQL Server with Entity Framework Core 9 for data persistence and database management.

The data model supports the platform's main business operations, including:

- Users and role management.
- Menu items and categories.
- Shopping carts and cart items.
- Orders and order items.
- Payments and refunds.
- Restaurant tables and reservations.
- Customer reviews and favorites.
- Promotional codes.

Database migrations are used to manage schema changes, while application-level business rules protect critical operations such as payments, reservations, and order processing.

## Testing

The project includes automated tests for important business services, including:

- Cart Service Tests.
- Menu Service Tests.
- Order Service Tests.

Run the test suite from the solution root:

```bash
dotnet test
```

## Getting Started

### Prerequisites

Before running the application, make sure you have:

- .NET 9 SDK.
- SQL Server, LocalDB, or SQL Server Express.
- Visual Studio 2022 or a compatible IDE (optional).
- Stripe test account (optional, for online payments).

### Installation

Clone the repository:

```bash
git clone https://github.com/Karem-Elghaly/RestaurantMVC.git
cd RestaurantMVC
```

Configure the database connection using .NET User Secrets:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\MSSQLLocalDB;Database=RestaurantDb;Trusted_Connection=True;TrustServerCertificate=True" --project src/Restaurant.Web
```

Apply database migrations:

```bash
dotnet ef database update --project src/Restaurant.Infrastructure --startup-project src/Restaurant.Web
```

Run the application:

```bash
dotnet run --project src/Restaurant.Web
```

The application applies its configured startup initialization and seeds development demo data when the Development environment is enabled.

Open the application using the local URL displayed in the terminal.

## Configuration

The following settings are used by the application:

| Configuration Key | Description |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string |
| `Stripe:SecretKey` | Stripe secret API key |
| `Stripe:WebhookSecret` | Stripe webhook signing secret |
| `Seed:AdminEmail` | Initial administrator email |
| `Seed:AdminPassword` | Initial administrator password |
| `Seed:IncludeDemoData` | Controls demo data initialization outside Development |
| `Seed:IncludeBulkData` | Controls additional test data generation |

Sensitive configuration values should be stored using User Secrets during development and environment variables in production.

Never commit real API keys, passwords, or production connection strings to source control.

## Demo Accounts

The following accounts are intended for local development only:

| Role | Email | Password |
|---|---|---|
| Admin | `admin@restaurant.com` | `Admin@123` |
| Staff | `staff@restaurant.com` | `Staff@123` |
| Customer | `customer@restaurant.com` | `Customer@123` |

**Security Note:** Demo credentials must never be used in production environments.

## Stripe Payment Testing

Online card payments require Stripe test credentials.

Configure the secret key:

```bash
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..." --project src/Restaurant.Web
```

Install and configure the Stripe CLI, then forward webhook events to the application:

```bash
stripe listen --forward-to http://localhost:5161/Payment/Webhook
```

Configure the webhook signing secret returned by Stripe CLI:

```bash
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..." --project src/Restaurant.Web
```

Use Stripe's official test card for payment testing:

```text
Card Number: 4242 4242 4242 4242
Expiry Date: Any future date
CVC: Any three digits
```

Without Stripe configuration, the application supports cash on delivery while online card payments remain unavailable.

## Roadmap

Potential future improvements include:

- Email confirmation and password reset workflows.
- Redis-based distributed caching and rate limiting.
- Cloud storage integration for dish images.
- Docker support and containerized deployment.
- Continuous Integration and Continuous Deployment (CI/CD).
- Expanded integration and end-to-end test coverage.

## Author

**Karem Elghaly**  
.NET Backend Developer

- [GitHub](https://github.com/Karem-Elghaly)
- [LinkedIn](https://www.linkedin.com/in/karem-elghaly-a7b3a2396)

---

*Built with ASP.NET Core 9, Clean Architecture, and a focus on secure, maintainable, and scalable backend development.*
