# FIAP PosTech – Tech Challenge | Phase 1

## Project Overview

This repository contains the development of the **FIAP PosTech Tech Challenge – Phase 1**, part of the Software Architecture (SOAT) postgraduate program.

The challenge consists of designing and developing a **Minimum Viable Product (MVP)** for an integrated automotive workshop management system, focusing on service orders, customers, vehicles, services, and inventory management.

The project aims to improve operational efficiency, ensure better control over service workflows, and provide transparency throughout the vehicle maintenance process.

## Development team - Group 64
- [Marco Antônio Porsch Henck de Almeida](https://github.com/marcotech2002)
- [Henrique Gonçalves Parreiras](https://github.com/henrique5088)
- [Renan Wendel Reis de Lima](https://github.com/RenanWRLima)
- [Pietro Ramos](https://github.com/pietrormsp)
- [Rafael Bahia](https://github.com/bahia-rafael)

## Business Context

A medium-sized automotive workshop currently relies on manual records and spreadsheets to manage its daily operations. This approach creates challenges such as:

- Inefficient service prioritization.
- Lack of control over parts and supplies.
- Limited visibility into service order progress.
- Difficulty maintaining customer and vehicle history.
- Inefficient quotation and approval workflows.

The proposed solution is a centralized system that digitizes and integrates these processes.

## Project Objectives

Develop a backend MVP capable of:

- Managing customers and vehicles.
- Creating and managing service orders.
- Registering requested services, parts, and supplies.
- Automatically generating service quotations.
- Managing quotation approvals and rejections.
- Tracking service order status throughout its lifecycle.
- Managing inventory and administrative operations.
- Providing secure RESTful APIs for system integration.

## Functional Scope

### Service Order Management
- Customer identification through CPF/CNPJ.
- Vehicle registration and identification.
- Service and parts assignment.
- Automatic quotation generation.
- Quotation submission and approval workflow.

### Service Order Tracking

The system supports the following service order statuses:

1. Received
2. Under Diagnosis
3. Awaiting Approval
4. In Progress
5. Completed
6. Delivered

Customers will be able to retrieve service order progress through an API.

### Administrative Management
- Customer management (CRUD).
- Vehicle management (CRUD).
- Service management (CRUD).
- Parts and supplies management (CRUD).
- Inventory control.
- Service order listing and details.
- Average service execution time monitoring.

## Architecture & Technical Guidelines

The solution follows the technical guidelines established for the challenge:

- **Architecture:** Monolithic backend with layered architecture.
- **Domain Modeling:** Domain-Driven Design (DDD).
- **API:** RESTful services.
- **Authentication:** JWT for administrative APIs.
- **API Documentation:** Swagger / OpenAPI.
- **Containerization:** Docker and Docker Compose.
- **Testing:** Unit and integration tests, with a minimum of 80% coverage in critical domains.
- **Security:** Input validation, secure authentication, and vulnerability analysis.

Technology choices and architectural decisions will be documented throughout the project.

## Project Documentation & Resources

The following section centralizes the main resources, technical documentation, and deliverables associated with the project.

| Resource | Description | Link |
|---|---|---|
| Tech Challenge | PDF with the challenge description | [Access File](https://drive.google.com/file/d/1NM7C_fNKYoM-1YUYJWMak-IsI4cxcSdN/view?usp=sharing)
| GitHub Repository | Source code and version control | [Access Repository](https://github.com/marcotech2002/Pathfinder_TechChallengePhase1) |
| GitHub Projects | Backlog, sprint planning, and task tracking | [Access Project Board](https://github.com/users/marcotech2002/projects/3) |
| DDD Documentation | Domain modeling and architectural documentation | [Ubiquitous Language and Domain Glossary](docs/ddd/ubiquitous-language.md) |
| Event Storming | Domain events, commands, actors, and business workflows | [Access Event Storming](https://miro.com/welcomeonboard/ckhoN1B6eXZDRWticVVRbkt5NGhOS0traVJzblpWVER5eXpuU3o4bXNCU1JEcUpSSk9QSlpnWVdIZDExY2Rub1NvVEF0R0JEd3h0WDAxS2g2eGw0NUdZTmZtaGdPOFFQSWc2SThaZWpFSEFqUzJwazlHcWhRNThoTFVDUnZaMnd0R2lncW1vRmFBVnlLcVJzTmdFdlNRPT0hdjE=?share_link_id=705257185251) |
| Architecture Diagrams | System architecture and domain diagrams | Access Diagrams |
| API Documentation | Swagger / OpenAPI documentation | Access API Docs |
| Technical Decisions | Architecture and technology decision records | [Access Documentation](https://docs.google.com/document/d/1YyFdYbtbNO2f26iNE-dhc8mKOII6AwH40qTb3VdnG5Y/edit?usp=sharing) |
| Delivery Video | Project demonstration and technical presentation | Watch Video |

*Replace the placeholder links with the actual project URLs as they become available.*

## Development Workflow

The team uses GitHub Projects to organize development activities and apply lightweight Agile practices inspired by Scrum.

The workflow includes:

- Product Backlog management.
- Sprint planning and task assignment.
- Continuous development and progress tracking.
- Pull Request reviews.
- Testing and integration.
- Sprint reviews and retrospectives.

All changes must be submitted through Pull Requests. Direct commits to the `main` branch are not permitted.

## Repository Structure

The repository is expected to follow a clear and organized structure:

```text
.
├── docs/
│   └── ddd/
│       ├── event-storming.pdf
│       ├── diagrams.pdf
│       └── ubiquitous-language.md
├── src/
├── tests/
├── docker-compose.yml
├── Dockerfile
└── README.md
```

*The directory structure may evolve according to the implementation and technology choices.*

## Academic Context

**Institution:** FIAP – Faculdade de Informática e Administração Paulista  
**Program:** Postgraduate Program in Software Architecture (SOAT)  
**Challenge:** Tech Challenge – Phase 1  
**Project Type:** Academic Group Project  
**Group ID:** 64

---

**FIAP PosTech | Tech Challenge – Phase 1**

*Building software solutions through software architecture, domain modeling, collaboration, and engineering best practices.*


## Local setup with Docker Compose

### Prerequisites

- Docker Desktop with Docker Compose v2 enabled.
- .NET 10 SDK to run tests and Entity Framework commands outside containers. It is not required to start the application with Docker Compose.
- `dotnet-ef` 10.0.12 only if you need to create migrations from the host.

Check the installed tools with:

```powershell
docker --version
docker compose version
dotnet --version
```

To check `dotnet-ef` when you plan to use EF Core tools:

```powershell
dotnet ef --version
```

The project uses EF Core 10.0.12, the version required by `MySql.EntityFrameworkCore` 10.0.12. If the tool is not installed, install the matching version:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.12
```

If another version is already installed, switch to the project's version:

```powershell
dotnet tool update --global dotnet-ef --version 10.0.12 --allow-downgrade
```

### Configure local environment variables

From the repository root, copy the example file to create your `.env`:

```powershell
Copy-Item .env.example .env
```

Edit `.env` and set local credentials. Compose uses these variables to create the database and application user. Values in `.env.example` are for local development only; replace them with your own local passwords. Do not commit or share `.env`.

| Variable | Purpose | Example value |
|---|---|---|
| `MYSQL_ROOT_PASSWORD` | MySQL administrative password | `root_dev_password` |
| `MYSQL_DATABASE` | Database used by the application | `techchallenge_workshop` |
| `MYSQL_USER` | Application database user | `workshop` |
| `MYSQL_PASSWORD` | Application database password | `workshop_dev_password` |
| `MYSQL_PORT` | MySQL port published on Windows | `3307` |
| `API_PORT` | HTTP port published for the API | `8080` |
| `ASPNETCORE_ENVIRONMENT` | ASP.NET Core environment | `Development` |
| `JWT_KEY` | Token signing key, at least 32 characters | Generate your own (see [Authentication](#authentication)) |
| `JWT_EXPIRATION_MINUTES` | Token lifetime in minutes (1 to 1440) | `60` |
| `INITIAL_MANAGER_NAME` | Name of the first manager | `Gestor` |
| `INITIAL_MANAGER_EMAIL` | E-mail of the first manager | `gestor@oficina.local` |
| `INITIAL_MANAGER_PASSWORD` | Password of the first manager, from 12 to 128 characters | Choose your own |

`.env.example` is not loaded automatically. Compose reads `.env` from the repository root. `.gitignore` excludes `.env` from Git.

The MySQL port mapping is `MYSQL_PORT:3306`. Tools running on Windows connect to `localhost:3307` by default. The API inside Compose uses the hostname `mysql` and the internal port `3306`.

### Database schema and migrations

The MySQL container creates the database defined by `MYSQL_DATABASE` when the volume is initialized for the first time. In the default Compose configuration, the API runs in the `Development` environment and applies pending Entity Framework Core migrations automatically during startup.

Compose waits for MySQL to pass its health check before starting the API. The API then runs `Database.MigrateAsync()`, creating or updating the schema before it handles requests. Starting the project with Docker Compose does not require the .NET SDK or `dotnet-ef` on the host.

No separate `dotnet ef database update` command is needed for the normal Docker Compose workflow. Follow the startup steps below to launch MySQL and the API together.

To create a migration after changing the model, install `dotnet-ef` and run:

```powershell
dotnet ef migrations add MigrationName `
  --project .\src\TechChallengeWorkshop.Infrastructure `
  --startup-project .\src\TechChallengeWorkshop.Interface `
  --context AppDbContext `
  --output-dir Persistence\Migrations
```

Review and commit the generated files before applying the migration to shared environments. The Compose startup migration is enabled only in `Development`; production deployments should apply migrations through a controlled release step.

### Start and stop the application

Copy `.env.example` to `.env`, configure local credentials, and start the API and database. Pending migrations are applied automatically when the API starts in Development.

```powershell
docker compose up --build -d
```

Check service status and follow the logs:

```powershell
docker compose ps
docker compose logs -f api mysql
```

The API is available at `http://localhost:8080`, or on the port configured by `API_PORT`. The OpenAPI JSON document is available at:

```text
http://localhost:8080/openapi/v1.json
```

OpenAPI is mapped in the `Development` environment, which is the default in Compose. Stop the services without deleting MySQL data with:

```powershell
docker compose down
```

The `mysql_data` volume preserves data when containers are stopped or recreated. To remove the volume and all local database data, run:

```powershell
docker compose down -v
```

### Authentication

Administrative endpoints require a JWT. Every endpoint is protected by default; public ones must be marked with `[AllowAnonymous]`. A missing, invalid, or expired token returns `401`.

**Signing key.** Generate a random key and save it as `JWT_KEY` in `.env`. The API does not start with a key shorter than 32 bytes.

```powershell
$bytes = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes); [Convert]::ToBase64String($bytes)
```

**First manager.** On startup, if the `users` table is empty, the API creates a manager from the `INITIAL_MANAGER_*` variables. It never changes existing users, so editing these variables later has no effect. If migrations were still pending at startup, apply them and restart the API.

**Issuance.** `POST /api/auth/login` with `email` and `password` returns `accessToken`, `tokenType`, and `expiresAt`. Wrong e-mail, wrong password, and inactive user return the same `401`. Send the token in the next requests:

```text
Authorization: Bearer <accessToken>
```

The token is signed with HMAC-SHA256 and contains the user ID (`sub`), `name`, `role` (`Attendant`, `Mechanic`, or `Manager`), and a unique ID (`jti`).

**Expiration.** Tokens expire after `JWT_EXPIRATION_MINUTES`, with no tolerance. There is no refresh token: log in again. A token cannot be revoked before it expires, except by changing `JWT_KEY`, which invalidates all tokens. A deactivated user cannot log in again, but a token issued before the deactivation works until it expires.

**Validation.** Each request checks the signature, algorithm, issuer, audience, and expiration. `GET /api/auth/me` returns the user in the token and can be used to test it.

In integration tests, use `new ApiFactory(fixture.ConnectionString).CreateAuthenticatedClient()` to call protected endpoints.

### Run unit tests

From the repository root, run:

```powershell
dotnet test .\tests\TechChallengeWorkshop.UnitTests\TechChallengeWorkshop.UnitTests.csproj
```

Unit tests exercise domain rules without requiring MySQL.

### Configure the integration test database

Integration tests connect to a real MySQL instance and apply migrations to the database specified by `TEST_MYSQL_CONNECTION`. Use a separate database, not the development database. With Compose MySQL running, open an administrative session:

```powershell
docker compose exec mysql mysql -uroot -p
```

Enter the `MYSQL_ROOT_PASSWORD` value when prompted, then create a test database. This example uses the default user and port values from `.env.example`:

```sql
CREATE DATABASE techchallenge_workshop_tests
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_0900_ai_ci;

GRANT ALL PRIVILEGES ON techchallenge_workshop_tests.*
  TO 'workshop'@'%';

EXIT;
```

If the application user in `.env` is not `workshop`, replace it in the `GRANT` statement. Set the test connection string in PowerShell, using the published MySQL port and credentials configured in `.env`:

```powershell
$env:TEST_MYSQL_CONNECTION = "Server=localhost;Port=3307;Database=techchallenge_workshop_tests;User=workshop;Password=YOUR_PASSWORD;"
```

Run the integration tests:

```powershell
dotnet test .\tests\TechChallengeWorkshop.IntegrationTests\TechChallengeWorkshop.IntegrationTests.csproj
```

The fixture applies migrations to the test database. Integration tests insert customers with unique test data and remove the records they create. Do not point `TEST_MYSQL_CONNECTION` at a database containing data that must not be changed.

### Troubleshooting

- **Port 3307 is in use:** change `MYSQL_PORT` in `.env` to another free port. The service's internal port and the port used by the API inside Compose remain `3306`.
- **Credentials or database changed after first initialization:** MySQL applies `MYSQL_DATABASE`, `MYSQL_USER`, and `MYSQL_PASSWORD` when the volume is initialized. Editing `.env` does not automatically change existing users or databases. Update them in MySQL or recreate the volume. `docker compose down -v` deletes the data.
- **API cannot connect to the database:** check `docker compose ps`, wait for the MySQL health check, and confirm the API connection string uses `Server=mysql;Port=3306` inside the Docker network.
- **`dotnet ef` cannot find the context:** this affects host-side EF Core tooling only. Run the commands from the repository root and keep the `--project`, `--startup-project`, and `--context AppDbContext` options shown above. It is not required for the Docker Compose startup flow.
