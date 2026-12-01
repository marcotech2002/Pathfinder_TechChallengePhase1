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
| DDD Documentation | Domain modeling and architectural documentation | Access DDD Documentation |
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
│       └── linguagem-ubiqua.md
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
