# Explore Ethiopia

A full-stack tourism discovery platform that helps local and international visitors discover destinations, cultural attractions, accommodations, restaurants, and traditional foods across Ethiopia, explore places on an interactive map, save favorites, write reviews, and build trip itineraries.

## Technology Stack

- **Frontend:** React 18, TypeScript, Vite, Tailwind CSS, TanStack Query, React Router, React Hook Form, Zod, Leaflet / React Leaflet (OpenStreetMap), `react-i18next` (`en`, `am`, `om`)
- **Backend:** ASP.NET Core Web API (C#), Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`), Entity Framework Core with Npgsql, ASP.NET Core Identity + JWT, FluentValidation, Serilog, Swagger / OpenAPI
- **Database:** PostgreSQL with PostGIS
- **Media & Email:** Cloudinary (or S3-compatible storage), SMTP provider
- **DevOps & Testing:** Docker Compose, GitHub Actions, xUnit, Moq, Testcontainers, Vitest, React Testing Library, Playwright

## Repository Structure

```text
explore-ethiopia/
├── README.md
├── .gitignore
├── .editorconfig
├── .env.example
├── docker-compose.yml
├── .github/
│   └── workflows/
├── docs/
│   ├── 01-overview/
│   ├── 02-requirements/
│   ├── 03-architecture/
│   ├── 04-design/
│   ├── 05-development/
│   ├── 06-testing/
│   ├── 07-deployment/
│   └── adr/
├── backend/
│   ├── .env.example
│   ├── src/
│   │   ├── ExploreEthiopia.Domain/
│   │   ├── ExploreEthiopia.Application/
│   │   ├── ExploreEthiopia.Infrastructure/
│   │   └── ExploreEthiopia.Api/
│   └── tests/
│       ├── ExploreEthiopia.UnitTests/
│       └── ExploreEthiopia.IntegrationTests/
├── frontend/
│   ├── .env.example
│   ├── public/
│   └── src/
│       ├── app/
│       ├── features/
│       │   ├── destinations/
│       │   ├── map/
│       │   ├── accommodations/
│       │   ├── restaurants/
│       │   ├── foods/
│       │   ├── favorites/
│       │   ├── reviews/
│       │   ├── trips/
│       │   ├── auth/
│       │   └── admin/
│       ├── components/
│       ├── hooks/
│       ├── services/
│       ├── i18n/
│       ├── types/
│       └── utils/
└── infra/
    ├── docker/
    └── database/
```

## Prerequisites

- Docker & Docker Compose
- .NET SDK (LTS)
- Node.js (LTS)
- Git

## Local Setup

1. Copy the example environment files and customize values if needed:

   ```bash
   cp .env.example .env
   cp backend/.env.example backend/.env
   cp frontend/.env.example frontend/.env
   ```

2. Start PostgreSQL with PostGIS (starts an empty `explore_ethiopia` database):

   ```bash
   docker compose up -d
   ```

   *(Or target the database service explicitly with `docker compose up -d db`.)*

3. Verify the database container is healthy:

   ```bash
   docker compose ps
   ```

4. *(Once backend and frontend projects are initialized)* Apply EF Core migrations, run the API (`dotnet run` in `backend/src/ExploreEthiopia.Api`), and start the frontend (`npm install && npm run dev` in `frontend/`).

## Coding Standards

- **C#:** Follow Microsoft naming conventions, suffix async methods with `Async`, and keep nullable reference types enabled.
- **TypeScript:** Strict mode, functional components, one component per file, ESLint and Prettier enforced.
- **API:** Thin controllers delegating to Application layer services; return DTOs instead of domain entities.
- **Git:** Trunk-based workflow with short-lived branches (`feature/`, `fix/`, `docs/`) and Conventional Commits (`feat:`, `fix:`, `docs:`).
