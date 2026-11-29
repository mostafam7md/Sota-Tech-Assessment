# Architecture Design — Student & Course Management API

| | |
|---|---|
| **Inputs** | [`requierments.md`](../requierments.md), [`01-requirements-analysis.md`](01-requirements-analysis.md) |
| **Phase** | 2 of 4 — Architecture design (no code) |
| **Decisions adopted** | D-01 … D-09 from the analysis, all with the recommended option |
| **Next phase** | Domain layer implementation ([`Impelmentation.md`](../Impelmentation.md)) |
| **Status** | Draft — awaiting approval |

Guiding principle: **lightweight Clean Architecture**. Four projects, dependencies pointing inward, and an
abstraction only where it buys testability or isolates a real technical concern. No MediatR, no AutoMapper,
no generic repository, no CQRS framework.

---

## 1. Project Structure

```
Sota-Tech-Assessment/
├── StudentCourses.slnx
├── Directory.Build.props            # net10.0, nullable, implicit usings, warnings-as-errors, analyzers
│                                    # (XML docs generated only in Api, with CS1591 suppressed)
├── Directory.Packages.props         # central package versions
├── docker-compose.yml               # postgres + keycloak (dev IdP) + api
├── deploy/keycloak/realm-dev.json   # dev realm: client, audience mapper, permission roles, test users
├── docs/
├── src/
│   ├── StudentCourses.Domain/           # entities, value objects, invariants — no dependencies
│   ├── StudentCourses.Application/      # use-case services, DTOs, validators, ports (interfaces), Result
│   ├── StudentCourses.Infrastructure/   # EF Core DbContext, configurations, migrations, repositories
│   └── StudentCourses.Api/              # controllers, auth setup, ProblemDetails, OpenAPI, composition root
└── tests/
    ├── StudentCourses.UnitTests/        # Domain + Application (xUnit, fakes for ports)
    └── StudentCourses.IntegrationTests/ # WebApplicationFactory + Testcontainers PostgreSQL + test JWT issuer
```

### 1.1 Dependency rules

```
Api ──► Application ──► Domain
 │            ▲
 └──► Infrastructure ─┘   (Infrastructure implements Application ports; Api references it only for DI wiring)
```

| Project | May reference | Must not reference |
|---|---|---|
| Domain | — | everything |
| Application | Domain, FluentValidation | EF Core, ASP.NET Core, Npgsql |
| Infrastructure | Application, Domain, EF Core, Npgsql | ASP.NET Core MVC |
| Api | Application, Infrastructure (composition root only) | EF types in controllers |

Enforced by project references, plus an architecture test in UnitTests that checks assembly references (NFR-08).

### 1.2 Packages (all OSS, permissive licences)

| Package | Project | Why |
|---|---|---|
| `Npgsql.EntityFrameworkCore.PostgreSQL` 10.x | Infrastructure | PostgreSQL provider (SRS §3) |
| `Microsoft.EntityFrameworkCore.Design` 10.x | Infrastructure / Api | Migrations tooling |
| `EFCore.NamingConventions` | Infrastructure | snake_case tables/columns (PostgreSQL convention). Verify a 10.x release exists at T01; otherwise use explicit `ToTable`/`HasColumnName`. Unique index names (`ux_…`) are always set with `HasDatabaseName`. |
| `FluentValidation` 12.x | Application | Request validation with per-field errors (D-01, MR-03) |
| `Microsoft.AspNetCore.Authentication.JwtBearer` 10.x | Api | JWT resource server |
| `Microsoft.AspNetCore.OpenApi` 10.x + `Swashbuckle.AspNetCore.SwaggerUI` | Api | Built-in OpenAPI document generation + Swagger UI |
| `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` | Api | `/health` with DB check (D-09) |
| `xunit.v3` 4.x, `Microsoft.Extensions.TimeProvider.Testing` | Tests | Unit testing on **Microsoft.Testing.Platform** (opted in via `global.json`; the .NET 10 SDK no longer runs xunit.v3 4.x through VSTest, so `Microsoft.NET.Test.Sdk` / `xunit.runner.visualstudio` are not used). `FakeTimeProvider`. Fakes for ports are hand-written (no mocking library needed). |
| `Microsoft.AspNetCore.Mvc.Testing`, `Testcontainers.PostgreSql` | IntegrationTests | API tests against real PostgreSQL (NFR-10) |

Deliberately **not** used: MediatR and AutoMapper (both now dual-licensed, with a commercial licence required for
many users of current versions — and unnecessary at this size), EF in-memory/SQLite for tests (do not enforce
PostgreSQL constraints).

---

## 2. Domain Model

### 2.1 Entities

All entities have `private set` properties, a private parameterless constructor for EF, and a static factory that
enforces invariants. Time is passed in (from `TimeProvider` in the Application layer); the Domain has no clock.

**`Student`**

| Member | Type | Notes |
|---|---|---|
| `Id` | `Guid` | UUID v7, generated in `Create` |
| `FirstName` | `string` | trimmed, 1–100 |
| `LastName` | `string` | trimmed, 1–100 |
| `Email` | `EmailAddress` (value object) | normalised, unique |
| `CreatedAt` | `DateTimeOffset` | UTC |
| `UpdatedAt` | `DateTimeOffset?` | UTC, null until updated |
| `Enrollments` | `IReadOnlyCollection<Enrollment>` | navigation, used for query projections only |
| `static Create(firstName, lastName, email, now)` | | validates, returns new instance |
| `Update(firstName, lastName, email, now)` | | validates, sets `UpdatedAt` |

**`Course`**

| Member | Type | Notes |
|---|---|---|
| `Id` | `Guid` | UUID v7 |
| `Name` | `string` | trimmed, 1–200, **not** unique |
| `Description` | `string?` | trimmed, ≤ 2,000; empty → `null` |
| `CreatedAt` / `UpdatedAt` | `DateTimeOffset` / `DateTimeOffset?` | |
| `Enrollments` | `IReadOnlyCollection<Enrollment>` | navigation |
| `static Create(name, description, now)`, `Update(name, description, now)` | | |

**`Enrollment`** (explicit junction entity, SRS §5.4)

| Member | Type | Notes |
|---|---|---|
| `Id` | `Guid` | surrogate PK (SRS §5.3) |
| `StudentId` / `CourseId` | `Guid` | FKs; non-empty |
| `EnrolledAt` | `DateTimeOffset` | UTC |
| `Student` / `Course` | navigations | |
| `static Create(studentId, courseId, now)` | | |

**`EmailAddress`** (value object, `sealed record`)

- The **only** place email is trimmed, format-checked (MR-03 rule) and lower-cased with `ToLowerInvariant` (MR-04).
- `static Create(string)` throws on invalid input; `static bool TryCreate(string, out EmailAddress?)` is used by
  the validator so the rule is defined once.
- Mapped to a single `varchar(255)` column with an EF value converter.

**Constraint constants** (`StudentConstraints.FirstNameMaxLength = 100`, etc.) live in Domain and are reused by
EF configuration and FluentValidation, so lengths are defined once.

**Storable text.** Names and descriptions reject control characters (descriptions allow `\r`, `\n`, `\t`) and
unpaired UTF-16 surrogates, because PostgreSQL rejects `\0` and Npgsql cannot encode lone surrogates — such input
must be a 400, not a 500. Emails additionally reject invisible format characters (Unicode category Cf, e.g.
U+200B) so look-alike addresses cannot bypass uniqueness. Timestamps are truncated to whole microseconds (the
`timestamptz` precision) when entities are created or updated, so API responses match what is stored.

**Null arguments.** A `null` `EmailAddress` passed to `Student.Create/Update` throws `ArgumentNullException`:
the Application layer always builds the value object first, so this is a programming error (→ 500), not input
validation.

**Domain errors.** Invariant violations throw `DomainValidationException(propertyName, message)`. Requests are
validated earlier by FluentValidation, so reaching this exception means a validator missed a rule. It is still
mapped to **400 `ValidationProblemDetails`** with that one field (camelCase) by the global exception handler, so
the client gets a correct, field-level answer, and it is logged as a warning so the validator gap is noticed.

### 2.2 Why not richer aggregates?

`Student` does not own an `Enroll(course)` method that mutates its `Enrollments` collection. Doing so would force
loading all of a student's enrollments to add one, and the real duplicate guard must be the database constraint
anyway (concurrency). `Enrollment` is therefore created on its own; the uniqueness rule (BR-04) is enforced by the
`EnrollmentService` pre-check **and** the unique index.

---

## 3. Database Design

### 3.1 Tables (snake_case)

```
students                              courses
─────────────────────────────         ─────────────────────────────
id          uuid          PK          id          uuid          PK
first_name  varchar(100)  NOT NULL    name        varchar(200)  NOT NULL
last_name   varchar(100)  NOT NULL    description text          NULL  CHECK (char_length(description) <= 2000)
email       varchar(255)  NOT NULL    created_at  timestamptz   NOT NULL
created_at  timestamptz   NOT NULL    updated_at  timestamptz   NULL
updated_at  timestamptz   NULL
            UNIQUE (email)  ux_students_email

                    enrollments
                    ──────────────────────────────────────────────
                    id           uuid         PK
                    student_id   uuid         NOT NULL FK → students(id) ON DELETE CASCADE
                    course_id    uuid         NOT NULL FK → courses(id)  ON DELETE CASCADE
                    enrolled_at  timestamptz  NOT NULL
                    UNIQUE (student_id, course_id)   ux_enrollments_student_course
                    INDEX  (course_id)               ix_enrollments_course_id
```

| Relationship | Cardinality | Enforced by |
|---|---|---|
| Student ↔ Course | many-to-many via `enrollments` | two FKs |
| Student → Enrollment | 1 : N, cascade delete | FK `ON DELETE CASCADE` (BR-07) |
| Course → Enrollment | 1 : N, cascade delete | FK `ON DELETE CASCADE` (BR-07) |
| No duplicate pair | — | unique index (BR-04) |
| Unique email | — | unique index on normalised value (BR-01) |

Notes:
- `description` keeps the SRS type `TEXT`; decision D-02 (≤ 2,000 chars) is enforced in the database with a
  `CHECK` constraint `ck_courses_description_length`, so the SRS data type is not changed.
- The composite unique index leads with `student_id`, so it also serves lookups by student; a separate
  `student_id` index would be redundant. `course_id` gets its own index for FR-EN-03.
- Lists are sorted by `last_name, first_name, id` and `name, id`. Sort indexes are not added at assessment scale;
  revisit if needed.

### 3.2 EF Core mapping

- One `IEntityTypeConfiguration<T>` per entity in Infrastructure.
- `DateTimeOffset` ↔ `timestamptz`. Npgsql **rejects** a `DateTimeOffset` whose offset is not zero, so every
  timestamp comes from `TimeProvider.GetUtcNow()` (offset 0). PostgreSQL stores microsecond precision, so tests
  use `FakeTimeProvider` values with whole microseconds to compare timestamps exactly after a re-read.
- `EnableSensitiveDataLogging` and `EnableDetailedErrors` are on only in Development (SEC-14).
- Navigations are mapped through backing fields; collections are read-only to callers.
- Migrations live in Infrastructure; the Api is the startup project:
  `dotnet ef migrations add InitialCreate -p src/StudentCourses.Infrastructure -s src/StudentCourses.Api`.
- Migrations are applied with `dotnet ef database update` locally, or by a migration bundle. MR-17 / SEC-12:
  - **docker-compose:** a one-shot `migrator` service runs the migration bundle as the schema-owner role
    (`student_courses_owner`, DDL rights); the `api` service starts after it and connects as `student_courses_app`
    with only `SELECT/INSERT/UPDATE/DELETE` on the tables. The API never holds DDL rights there.
  - **Local Development only:** `Database:MigrateOnStartup = true` may be used for convenience with a single
    local user. This is a documented exception and is off in every other environment.

---

## 4. Application Layer

### 4.1 Services (use cases)

Three concrete services, one per resource, injected directly into controllers. No service interfaces: each has a
single implementation, controllers are covered by integration tests, and services are unit-tested directly — an
interface would add indirection without a second implementation or a test need.

| Service | Operations |
|---|---|
| `StudentService` | `GetPageAsync`, `GetByIdAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync` |
| `CourseService` | `GetPageAsync`, `GetByIdAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync` |
| `EnrollmentService` | `EnrollAsync`, `UnenrollAsync`, `GetStudentCoursesAsync`, `GetCourseStudentsAsync` |

Each service method returns `Result<T>` / `Result` for **expected** outcomes and throws only for unexpected ones.

```
Result<T>  = Success(T value) | Failure(Error error)
Error      = (ErrorType Type, string Code, string Message,
              IReadOnlyDictionary<string, string[]>? FieldErrors)   // set only for Validation
ErrorType  = Validation | NotFound | Conflict
```

Controllers map `ErrorType` → 400 / 404 / 409 in one shared helper (`ResultHttpMapper`). `Validation` becomes
`ValidationProblemDetails` built from `FieldErrors` (camelCase keys, every invalid field — AC-ST-03); the
others become `ProblemDetails` with `Code` in an `errorCode` extension. Expected business outcomes
(duplicate email, missing course) are not exceptions — they are normal results.

### 4.2 Example flows

**Create student**
1. `CreateStudentRequestValidator` (FluentValidation) → field errors → `Validation`.
2. `EmailAddress.Create(request.Email)`.
3. `students.EmailExistsAsync(email)` → `Conflict("student.email_taken")`.
4. `Student.Create(..., timeProvider.GetUtcNow())`, `students.Add(student)`.
5. `unitOfWork.SaveChangesAsync()` — if it throws `UniqueConstraintViolationException` (race), return `Conflict`.
6. Return `StudentResponse`.

**Enroll**
1. `students.ExistsAsync(studentId)` → else `NotFound("student.not_found")` (student checked first — EC-EN-01).
2. `courses.ExistsAsync(courseId)` → else `NotFound("course.not_found")`.
3. `enrollments.ExistsAsync(studentId, courseId)` → `Conflict("enrollment.duplicate")`.
4. Add `Enrollment.Create(...)`, save. `UniqueConstraintViolationException` → `Conflict`;
   `ForeignKeyViolationException` (parent deleted mid-request, EC-EN-04) → `NotFound`.

**Delete student / course / enrollment**
A single `DELETE ... WHERE id = @id` through `ExecuteDeleteAsync`; 0 rows affected → `NotFound`. The database
cascade removes enrollments in the same statement, so no explicit transaction or entity loading is needed.
`ExecuteDeleteAsync` runs immediately and does **not** go through `IUnitOfWork`; this is intentional and is why
the repository `DeleteAsync` methods return `bool` directly. No use case mixes a delete with other pending changes.

**Update student**
Load tracked entity → `NotFound` if missing → `EmailExistsAsync(email, excludingId: id)` → `Conflict` →
`student.Update(...)` → save (same race handling as create).

### 4.3 DTOs (request/response contracts)

Defined in Application as `sealed record`s; the Api exposes them directly (no duplicate API-layer models).

| DTO | Fields |
|---|---|
| `CreateStudentRequest` / `UpdateStudentRequest` | `firstName`, `lastName`, `email` |
| `StudentResponse` | `id`, `firstName`, `lastName`, `email`, `createdAt`, `updatedAt` |
| `CreateCourseRequest` / `UpdateCourseRequest` | `name`, `description?` |
| `CourseResponse` | `id`, `name`, `description`, `createdAt`, `updatedAt` |
| `CourseSummary` | `id`, `name` |
| `EnrollmentResponse` | `id`, `studentId`, `courseId`, `enrolledAt` |
| `StudentCoursesResponse` | `student: StudentResponse`, `courses: CourseSummary[]` |
| `CourseStudentItem` | `id`, `firstName`, `lastName`, `email`, `courses: CourseSummary[]` |
| `PageRequest` | `page` (default 1), `pageSize` (default 20, 1–100) |
| `PagedResponse<T>` | `items`, `page`, `pageSize`, `totalCount`, `totalPages` |

Request DTOs contain no `id`, timestamps or foreign keys (SEC-09). Route IDs come only from the route.

### 4.4 Ports (interfaces owned by Application)

`IStudentRepository`, `ICourseRepository`, `IEnrollmentRepository`, `IUnitOfWork` (§5) and `TimeProvider`
(BCL). Infrastructure implements the repositories and unit of work; nothing else is abstracted.

---

## 5. Repository Interfaces — Where Justified

**Decision:** narrow, purpose-built repositories per entity plus a unit of work. **Not** a generic `IRepository<T>`,
and **not** an `IApplicationDbContext` exposing `DbSet<T>`.

**Why repositories are justified here:**
1. **Keeps EF Core out of Application** (dependency rule), so services can be unit-tested with simple fakes rather
   than the EF in-memory provider, which does not behave like PostgreSQL.
2. **Concentrates the performance-critical queries** (FR-EN-03 projection, paging) in one place in Infrastructure
   where they can be integration-tested against PostgreSQL and checked for query count.
3. **Isolates PostgreSQL error translation** (`23505`, `23503`) from business logic.

**Why they stay narrow:** each interface exposes only what a use case needs. Read methods return DTOs directly
(projection in SQL, NFR-02); write methods work on entities.

```csharp
// Application/Abstractions — signatures only, for design review
public interface IStudentRepository
{
    Task<PagedResponse<StudentResponse>> GetPageAsync(PageRequest page, CancellationToken ct);
    Task<StudentResponse?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Student?> FindForUpdateAsync(Guid id, CancellationToken ct);          // tracked
    Task<bool> ExistsAsync(Guid id, CancellationToken ct);
    Task<bool> EmailExistsAsync(EmailAddress email, Guid? excludingId, CancellationToken ct);
    void Add(Student student);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);                       // ExecuteDelete; false = not found
}

public interface ICourseRepository   // same shape minus email
{ /* GetPageAsync, GetByIdAsync, FindForUpdateAsync, ExistsAsync, Add, DeleteAsync */ }

public interface IEnrollmentRepository
{
    Task<bool> ExistsAsync(Guid studentId, Guid courseId, CancellationToken ct);
    void Add(Enrollment enrollment);
    Task<bool> DeleteAsync(Guid studentId, Guid courseId, CancellationToken ct);
    Task<StudentCoursesResponse?> GetStudentCoursesAsync(Guid studentId, CancellationToken ct);
    Task<PagedResponse<CourseStudentItem>> GetCourseStudentsPageAsync(Guid courseId, PageRequest page, CancellationToken ct);
}

public interface IUnitOfWork
{
    // Throws UniqueConstraintViolationException / ForeignKeyViolationException (Application-defined)
    Task SaveChangesAsync(CancellationToken ct);
}
```

### 5.1 The FR-EN-03 query (no N+1, no duplicate students)

```
Query 1  SELECT EXISTS(course)                                    → 404 if false
Query 2  SELECT COUNT(*) FROM enrollments WHERE course_id = @id   → totalCount
Query 3  single LINQ projection:
         students WHERE EXISTS(enrollment for @course)
         ORDER BY last_name, first_name, id  OFFSET/LIMIT (paging applied to students, in a subquery)
         LEFT JOIN enrollments + courses → courses[] per student
```

- Expressed as one LINQ `Select` with a nested collection projection
  (`Courses = s.Enrollments.OrderBy(e => e.Course.Name).Select(e => new CourseSummary(e.CourseId, e.Course.Name))`).
  EF Core applies `OFFSET/LIMIT` to the student subquery before the join and materialises each student once,
  so there are no duplicate students (FR-EN-03) and exactly **3 queries regardless of page size** (NFR-01, AC-EN-07).
- **Single query, not split query**: one collection, small fan-out per student, so the cartesian-explosion risk
  that split queries address does not apply. This fixes the expected query count at 3.
- Each student's list includes the requested course (decision D-04).
- The count (query 2) and the page (query 3) are not read in one snapshot, so under concurrent enrollment changes
  `totalCount` can briefly disagree with the items by a row. This is accepted (no serializable transaction for a
  read endpoint) and documented in the API docs.
- `AsNoTracking` is implicit for projections; set as default `QueryTrackingBehavior.NoTracking` with explicit
  tracking in `FindForUpdateAsync`.

`GetStudentCoursesAsync` is a single projection query; `null` → 404 (FR-EN-02).

### 5.2 Constraint-violation translation

`UnitOfWork.SaveChangesAsync` catches `DbUpdateException` whose inner exception is `PostgresException` with
`SqlState` `23505` → `UniqueConstraintViolationException(constraintName)`, `23503` →
`ForeignKeyViolationException`. The constraint name stays server-side (logged, never returned — SEC-11).
Unit-tested with a constructed `PostgresException`; integration-tested by bypassing the pre-check (NFR-06).

---

## 6. API Layer

### 6.1 Endpoints

Controllers are thin: bind → call service → map `Result` to HTTP. Routes use `{id:guid}` constraints (MR-11).

| Method | Route | Policy | Success | Errors |
|---|---|---|---|---|
| GET | `/api/students?page&pageSize` | `Students.Read` | 200 `PagedResponse<StudentResponse>` | 400 |
| GET | `/api/students/{id}` | `Students.Read` | 200 `StudentResponse` | 404 |
| POST | `/api/students` | `Students.Create` | 201 + `Location` | 400, 409 |
| PUT | `/api/students/{id}` | `Students.Update` | 200 `StudentResponse` | 400, 404, 409 |
| DELETE | `/api/students/{id}` | `Students.Delete` | 204 | 404 |
| GET | `/api/students/{id}/courses` | `Enrollments.Read` | 200 `StudentCoursesResponse` | 404 |
| POST | `/api/students/{studentId}/courses/{courseId}` | `Enrollments.Manage` | 201 `EnrollmentResponse` + `Location: /api/students/{studentId}/courses` (MR-07) | 404, 409 |
| DELETE | `/api/students/{studentId}/courses/{courseId}` | `Enrollments.Manage` | 204 | 404 |
| GET | `/api/courses?page&pageSize` | `Courses.Read` | 200 `PagedResponse<CourseResponse>` | 400 |
| GET | `/api/courses/{id}` | `Courses.Read` | 200 `CourseResponse` | 404 |
| POST | `/api/courses` | `Courses.Create` | 201 + `Location` | 400 |
| PUT | `/api/courses/{id}` | `Courses.Update` | 200 `CourseResponse` | 400, 404 |
| DELETE | `/api/courses/{id}` | `Courses.Delete` | 204 | 404 |
| GET | `/api/courses/{id}/students?page&pageSize` | `Enrollments.Read` | 200 `PagedResponse<CourseStudentItem>` | 400, 404 |
| GET | `/health` | anonymous | 200 / 503 JSON `{ status }` | — |

All protected endpoints can also return 401 and 403. Every API error body is `application/problem+json`.
`/health` is an operational probe, not an API resource: it returns a minimal JSON status (custom
`ResponseWriter`) with no exception details, for both healthy and unhealthy states.

Controllers: `StudentsController`, `CoursesController`, `StudentEnrollmentsController`
(`/api/students/{studentId}/courses...`). `GET /api/courses/{id}/students` lives in `CoursesController`.

### 6.2 Cross-cutting pipeline (order matters)

```
UseExceptionHandler()          → IExceptionHandler: DomainValidationException → 400, anything else → 500 ProblemDetails
UseStatusCodePages()           → ProblemDetails for empty-body 401/403/404/405 (NFR-07); WWW-Authenticate kept
UseHttpsRedirection()/UseHsts()   (non-Development; SEC-13)
UseSwaggerUI()                 (when Swagger:Enabled) — BEFORE auth: it is middleware, not an endpoint, so it
                               cannot carry AllowAnonymous and would otherwise hit the fallback policy (401)
UseAuthentication()
UseAuthorization()             → fallback policy = authenticated user (SEC-01)
MapControllers()
MapHealthChecks("/health").AllowAnonymous()
MapOpenApi().AllowAnonymous()  (when Swagger:Enabled) — serves /openapi/v1.json for the UI
```

- `AddProblemDetails()` adds `traceId` to every error (MR-05).
- Validation failures → `ValidationProblemDetails` with camelCase field names.
- `[ApiController]` automatic 400 kept for model-binding errors (malformed JSON) so they also return ProblemDetails.
- OpenAPI: XML doc comments + response-type attributes give schemas and examples (FR-DOC-01). A **document**
  transformer adds the Bearer security scheme; an **operation** transformer reads each endpoint's policy and adds
  the required permission plus 401/403 responses to that operation. Swagger UI uses the Bearer scheme: the user
  pastes an access token obtained as described in the README (no OAuth flow inside Swagger UI).
- Logging (SEC-14, MR-20): structured `ILogger` messages with IDs only; never tokens, `Authorization` headers,
  connection strings, request bodies or emails. HTTP request logging, if enabled, excludes headers and bodies.

### 6.3 Configuration

| Key | Example | Source |
|---|---|---|
| `ConnectionStrings:Default` | `Host=localhost;Port=5434;Database=student_courses;Username=app;Password=…` | user-secrets / env |
| `Auth:Authority` | `http://localhost:8085/realms/student-courses` | appsettings / env |
| `Auth:MetadataAddress` | *(optional)* `http://keycloak:8080/realms/student-courses/.well-known/openid-configuration` | env (compose) |
| `Auth:ValidIssuer` | *(optional, defaults to Authority)* `http://localhost:8085/realms/student-courses` | env (compose) |
| `Auth:Audience` | `student-courses-api` | appsettings |
| `Auth:PermissionClaimType` | `permissions` | appsettings (D-08) |
| `Auth:ValidTokenTypes` | default `["at+jwt"]`; dev Keycloak override `["JWT"]` | appsettings (SEC-03a); empty list fails startup |
| `Auth:RequiredClaims` | *(optional)* dev Keycloak: `{ "typ": "Bearer" }` | appsettings (SEC-03a) |
| `Auth:RequireHttpsMetadata` | `true` (false only in Development) | appsettings |
| `Swagger:Enabled` | `true` in Development / compose | appsettings / env (MR-18) |
| `Database:MigrateOnStartup` | `true` in Development / compose | appsettings / env (MR-17) |

Options classes are bound with `ValidateOnStart()` so missing auth settings fail at startup, not on first request.
Compose ports are chosen to avoid ports already in use on the dev machine: API `5090`, PostgreSQL `5434`,
Keycloak `8085`.

---

## 7. Authentication & Authorization Flow

### 7.1 Sequence

```
Client                    Keycloak (OIDC AS)                  Student & Course API
  │  1. client credentials /     │                                     │
  │     auth code + PKCE ───────►│                                     │
  │◄──── 2. access token (JWT) ──│  iss, aud=student-courses-api,      │
  │                              │  sub, exp, permissions[]            │
  │  3. GET /api/students  Authorization: Bearer <JWT> ──────────────►│
  │                              │◄── 4. JWKS fetched & cached ────────│ (first request / key rotation)
  │                              │                                     │ 5. JwtBearer validates signature, alg,
  │                              │                                     │    iss, aud, exp/nbf (skew ≤ 30 s), typ
  │                              │                                     │    ✗ → 401 + WWW-Authenticate + ProblemDetails
  │                              │                                     │ 6. Policy "Students.Read":
  │                              │                                     │    permissions claim contains value (ordinal)
  │                              │                                     │    ✗ → 403 ProblemDetails
  │◄──────────────────────────────────── 7. 200 + data ────────────────│ 8. controller → service → repository
```

### 7.2 JWT bearer configuration (resource server only)

| Setting | Value | Requirement |
|---|---|---|
| `Authority` / `Audience` | from config | FR-AU-01 |
| `ValidateIssuer/Audience/Lifetime/IssuerSigningKey` | `true` | SEC-02 |
| `RequireSignedTokens`, `RequireExpirationTime` | `true` | SEC-02 |
| `ValidAlgorithms` | `["RS256"]` (configurable) | SEC-03 |
| `ValidTypes` | from `Auth:ValidTokenTypes` | SEC-03a |
| `ClockSkew` | 30 s | SEC-04 |
| `MapInboundClaims` | `false` | SEC-02 |
| `IncludeErrorDetails` | `false` | SEC-07 |
| `RequireHttpsMetadata` | `true` outside Development | SEC-05 |

### 7.3 Permission policies

- `Permissions` static class in Application holds the 10 constants (`Students.Read`, …) and `All`.
- At startup one policy per permission: `policy.RequireAuthenticatedUser().RequireClaim(claimType, permission)`.
  `RequireClaim` compares values ordinally (case-sensitive — EC-AU-10).
- Controllers use `[Authorize(Policy = Permissions.Students.Read)]`. A small custom attribute is not needed.
- Fallback policy: `RequireAuthenticatedUser()`. `/health` and Swagger are explicitly `AllowAnonymous`.
- Permissions are read only from the validated principal; nothing in headers or bodies is consulted (FR-PA-03).
- Authorization runs before the action executes, so a caller without permission gets 403 even for
  non-existent IDs (EC-AU-12), and an unauthenticated invalid body gets 401 (EC-AU-13).

### 7.4 Identity provider setup

- **Development:** Keycloak in docker-compose imports `realm-dev.json` with two confidential clients for the
  client-credentials grant — `admin-client` (all 10 permissions) and `reader-client` (`*.Read` only). Client
  roles are named after the permissions; a protocol mapper emits them as a `permissions` JSON array, and an
  audience mapper adds `student-courses-api`. The README shows a `curl` call to get a token to paste into
  Swagger UI.
- **Token type with Keycloak:** Keycloak puts `typ: JWT` in the header of both access and ID tokens, so the dev
  override `ValidTokenTypes = ["JWT"]` alone does not separate them. Two other checks do: the audience (an ID
  token's `aud` is the client ID) and the Keycloak payload claim `typ: "Bearer"` (ID tokens carry `"ID"`),
  required through `Auth:RequiredClaims`. Production IdPs issuing RFC 9068 tokens use the default `["at+jwt"]`.
- **Issuer inside docker-compose:** the client gets tokens from `localhost:8085`, but the API container reaches
  Keycloak as `keycloak:8080`. Keycloak runs with `KC_HOSTNAME=http://localhost:8085` and
  `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true`. The token issuer is then always the `localhost` URL, while metadata and
  JWKS requests from the API resolve to `keycloak:8080`. The API sets `Auth:MetadataAddress` (internal URL) and
  `Auth:ValidIssuer` (public URL). This is verified end-to-end in T11.
- **Integration tests:** no Keycloak. A `TestTokenIssuer` creates an RSA key per test run and signs tokens with
  chosen claims, expiry, issuer, audience, `typ` and algorithm. The test host overrides `JwtBearerOptions` to
  use that key, with no `Authority`. This keeps tests hermetic and lets them build every bad-token case
  (EC-AU-01…07).

---

## 8. Testing Architecture

| Layer | Project | What | Tooling |
|---|---|---|---|
| Domain | UnitTests | Factories/updates enforce invariants; `EmailAddress` normalisation and format | xUnit |
| Application | UnitTests | Each service path: success, validation, not-found, conflict, race translation; validators | xUnit + fakes for repositories/unit of work + `FakeTimeProvider` |
| Infrastructure | IntegrationTests | Migrations apply; constraints, cascades, `23505`/`23503` translation; FR-EN-03 query count | Testcontainers PostgreSQL |
| API | IntegrationTests | Every endpoint × success / 400 / 401 / 403 / 404 / 409; ProblemDetails shape; endpoint-policy audit (AC-AU-05) | `WebApplicationFactory` + Testcontainers + `TestTokenIssuer` |
| Architecture | UnitTests | Assembly reference rules (§1.1) | reflection over referenced assemblies |

- One PostgreSQL container per test run (xUnit assembly fixture); each test class uses a fresh database or
  cleans tables between tests, so tests are isolated.
- Query counting: a `DbCommandInterceptor` registered only in the test host counts **every** executed command
  (reader, scalar and non-query), so AC-EN-07 still holds if a query path changes shape.

---

## 9. Key Architectural Decisions

| # | Decision | Alternatives rejected | Reason |
|---|---|---|---|
| ADR-01 | 4-project Clean Architecture | Single project with folders; vertical slices | Dependency direction enforced by the compiler; still small |
| ADR-02 | Controllers | Minimal APIs | Familiar grouping per resource, attribute-based policies, rich OpenAPI metadata; logic still lives in services |
| ADR-03 | Concrete application services, no MediatR | MediatR/CQRS handlers | 14 endpoints don't need a mediator; avoids a commercial dependency |
| ADR-04 | Narrow repositories + unit of work | `IApplicationDbContext`; generic repository; services using `DbContext` directly | Keeps EF out of Application, unit-testable with fakes, isolates error translation and the critical query (§5) |
| ADR-05 | `Result<T>` for expected failures; exceptions for unexpected | Exceptions for everything | Explicit control flow; no exception cost for 404/409 |
| ADR-06 | FluentValidation in Application + domain guard clauses | DataAnnotations only; domain-only validation | All field errors returned at once; domain stays protected; lengths shared through constants |
| ADR-07 | Read repositories project straight to DTOs | Load entities and map | Avoids loading unused columns (NFR-02) and N+1 |
| ADR-08 | DB `ON DELETE CASCADE` + `ExecuteDeleteAsync` | Load and delete children in code | Atomic single statement; integrity guaranteed even outside the API (BR-07) |
| ADR-09 | DB unique constraints are the real guard; pre-checks give friendly errors | Pre-checks only; serializable transactions | Correct under concurrency at no locking cost (NFR-06) |
| ADR-10 | Email normalised once in the `EmailAddress` value object | `citext`; `lower()` index | One normalisation point; portable (D-03) |
| ADR-11 | UUID v7 generated in the domain | DB-generated UUIDs; v4 | Known IDs before save (Location header), better index locality |
| ADR-12 | External OIDC (Keycloak for dev), self-issued keys in tests | Issuing tokens in the API | SRS §6.1: the API is a resource server only |
| ADR-13 | Testcontainers PostgreSQL for integration tests | EF in-memory / SQLite | Real constraints, cascades and SQL (NFR-10) |
| ADR-14 | Manual mapping, no mapping library | AutoMapper/Mapster | Few DTOs; explicit mapping is clearer and licence-free |

### Trade-offs accepted
- Repositories return DTOs, so Application read models and Infrastructure queries are coupled by shape. That is
  acceptable: they change together, and it is what makes the SQL projection possible.
- No service interfaces: controllers cannot be unit-tested in isolation. They have no logic; integration tests
  cover them.
- Last-write-wins on concurrent updates (MR-14).
- Paged count and items are not read in one snapshot (§5.1).
- Deletes bypass the unit of work (§4.2).
- In docker-compose the API runs with a DML-only database user; local Development may auto-migrate (§3.2).

---

## 10. Implementation Task Order

Each task is small enough to finish, build and test before the next one starts (RULES.md 1–2). These will be
written into `tasks.md` once this design is approved.

| # | Task | Depends on | Done when |
|---|---|---|---|
| T01 | Solution skeleton: `.slnx`, 4 src + 2 test projects, `Directory.Build.props`, central packages, project references | — | `dotnet build` passes; architecture reference test passes |
| T02 | **Domain layer**: entities, `EmailAddress`, constraint constants, `DomainValidationException` | T01 | Domain unit tests pass |
| T03 | Application primitives: `Result`, `Error` (with field errors), `PageRequest`, `PagedResponse`, `Permissions`, ports, persistence exceptions | T02 | Builds; unit tests for paging validation |
| T04 | Infrastructure: `DbContext`, configurations, initial migration, `UnitOfWork` with error translation | T03 | Migration applies to Testcontainers PostgreSQL; constraint/cascade/CHECK tests pass |
| T05 | API host + security pipeline: JWT bearer, all 10 policies, fallback policy, `AddProblemDetails`, exception handler, status-code pages, `ResultHttpMapper`; test host with `TestTokenIssuer`, Testcontainers fixture, query-count interceptor | T04 | All EC-AU token cases pass against a probe endpoint; 401/403/404/500 return ProblemDetails |
| T06 | Students: validators, `StudentService`, repository, `StudentsController` | T05 | Unit + integration tests (incl. 401/403 per endpoint) pass |
| T07 | Courses: same as T06 | T06 | Unit + integration tests pass |
| T08 | Enrollments: service, repository (incl. FR-EN-03 query), controller | T06, T07 | Tests incl. query-count test pass |
| T09 | OpenAPI + Swagger UI (document + operation transformers), `/health`, endpoint-policy audit test (AC-AU-05) | T08 | Swagger lists all 14 endpoints with permissions; audit test passes |
| T10 | docker-compose (postgres, keycloak, migrator, api) + realm export; README; AI-usage and decision docs | T09 | Fresh clone runs end-to-end following README only |
| T11 | Security & quality review ([`Test.md`](../Test.md)) incl. `dotnet list package --vulnerable` (SEC-16) and compose issuer check | T10 | Findings resolved or documented |

Security comes before the first resource (T05) so every endpoint is written with its policy and gets its
401/403 tests at the same time, and the shared `Result`→HTTP mapping exists before any controller uses it.
