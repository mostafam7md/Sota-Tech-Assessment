# Implementation Tasks — Student & Course Management API

Source: [`docs/02-architecture-design.md`](docs/02-architecture-design.md) (architecture) and
[`docs/01-requirements-analysis.md`](docs/01-requirements-analysis.md) (requirement IDs).

## How to use this file

- **One task at a time** (RULES.md 1–2). Pick the first `[ ]` task whose dependencies are all `[x]`.
- **Each task is self-contained:** it compiles on its own, includes its own tests, and leaves `dotnet build` and
  `dotnet test` green. It can be implemented, reviewed and committed independently of every task it does not
  list as a dependency.
- **Scope is strict:** anything under *Out of scope* belongs to another task and must not be done early.
- **Status:** `[ ]` todo · `[~]` in progress · `[x]` done (only after build + tests verified — RULES.md 10).
- **Waves:** tasks in the same wave do not depend on each other and can be done in any order.

Conventions for every task: namespaces `StudentCourses.<Layer>`; `sealed` classes/records by default; nullable on;
no new package without adding it to `Directory.Packages.props`; one commit per task (`T0xx: <title>`).

---

## Summary

`→` means "then" (sequential); `,` means "independent of each other". Task numbers follow topic, not strict
execution order — the **Depends on** line of each task is authoritative.

| Wave | Tasks | Area |
|---|---|---|
| 0 | T001 → T002 → T003 | Solution setup |
| 1 | T004, T009, T011 | Domain guards, `Result`, permissions |
| 2 | T005, T007, T010, T012 | `EmailAddress`, `Course`, paging, persistence ports |
| 3 | T006, T022, T028 | `Student`, student DTOs, course DTOs |
| 4 | T008, T032 | `Enrollment` entity, enrollment DTOs |
| 5 | T013 → (T014 → T015 → T016), T017 | Infrastructure; API host can start once T013 is done |
| 6 | T018 → (T019, T020 → T021), T040 after T019 | Test host, error handling, authN/authZ, health |
| 7a | T023 → (T024, T025, T026) → T027 | Students |
| 7b | T029 → T030 → T031 | Courses (independent of 7a) |
| 7c | (T033, T034) → (T035, T036) → (T037, T038) | Enrollments |
| 8 | T039 → T041 | OpenAPI, policy audit |
| 9 | T042 → T043 → T044 → (T045, T046) | Containers, IdP, docs |
| 10 | T047 | Security & quality review |

**Critical path:** T001 → T002 → T004 → T005 → T006 → T008 → T013 → T014 → T015 → T016 → T023 → T024–T026 →
T027 → T037 → T039 → T041 → T042 → T043 → T044 → T045 → T047.

---

## Wave 0 — Solution setup

### [x] T001 — Solution and project skeleton
- **Depends on:** —
- **Scope:** `StudentCourses.slnx`; projects `src/StudentCourses.Domain` (classlib), `src/StudentCourses.Application`
  (classlib), `src/StudentCourses.Infrastructure` (classlib), `src/StudentCourses.Api` (webapi, controllers),
  `tests/StudentCourses.UnitTests`, `tests/StudentCourses.IntegrationTests` (xUnit v3). Project references exactly
  as design §1.1. Remove template sample code (WeatherForecast, Class1).
- **Out of scope:** any packages beyond templates, any domain code.
- **Done when:** `dotnet build` and `dotnet test` (0 tests) succeed.
- **Covers:** NFR-08.

### [x] T002 — Build configuration and central package management
- **Depends on:** T001
- **Scope:** `Directory.Build.props` (net10.0, nullable, implicit usings, `TreatWarningsAsErrors`, latest analyzers);
  XML docs on in Api only with `CS1591` suppressed; `Directory.Packages.props` with every package from design §1.2
  pinned (verify an EF Core 10-compatible `EFCore.NamingConventions` exists — record result in the task notes);
  `.editorconfig`; `global.json` pinning SDK 10.0.x.
- **Out of scope:** using the packages in code.
- **Done when:** clean build with warnings-as-errors; `dotnet list package --vulnerable` reports none.
- **Covers:** NFR-08, SEC-16.
- **Notes (2026-11-29):** all pinned versions confirmed to exist on nuget.org as the latest stable **10.x**
  (11.x lines exist but target .NET 11). `EFCore.NamingConventions` 10.0.1 exists for EF Core 10. Pins not yet
  referenced by a project are restore-verified when first used. xunit.v3 4.x requires
  Microsoft.Testing.Platform (opted in via `global.json`); VSTest packages dropped. `EnforceCodeStyleInBuild` on.
  Installed runtime is 10.0.11 while ASP.NET packages are 10.0.15 — update the runtime before T018.

### [x] T003 — Architecture dependency test
- **Depends on:** T002
- **Scope:** `tests/StudentCourses.UnitTests/Architecture/LayerDependencyTests.cs` asserting via referenced
  assemblies: Domain references no project/EF/ASP.NET; Application references only Domain (+ FluentValidation);
  Infrastructure does not reference Api/MVC.
- **Done when:** tests pass; temporarily adding a forbidden reference makes them fail (verified manually).
- **Covers:** NFR-08.

---

## Wave 1 — Domain & Application primitives

### [x] T004 — Domain constraint constants and domain exception
- **Depends on:** T002
- **Scope:** `StudentConstraints` (FirstName/LastName 100, Email 255), `CourseConstraints` (Name 200,
  Description 2000), `DomainValidationException(propertyName, message)`; a small internal `Guard` helper for
  trimmed-required/max-length checks.
- **Tests:** `Guard` rejects null/empty/whitespace and over-length; accepts boundary length.
- **Covers:** MR-03, design §2.1.

### [x] T005 — `EmailAddress` value object
- **Depends on:** T004
- **Scope:** `sealed record EmailAddress` with `Create(string)` and `TryCreate(string, out EmailAddress?)`:
  trim, length ≤ 255, MR-03 format rule (one `@`, non-empty local part, domain with a `.`, no whitespace/control
  chars), `ToLowerInvariant` normalisation. `Value` property, `ToString()`.
- **Tests:** valid/invalid table (EC-ST-02/03), `A@X.com` == `a@x.com`, whitespace trimmed, 255/256 boundary.
- **Covers:** BR-01, MR-03, MR-04, D-03.

### [x] T009 — `Result`, `Error`, `ErrorType`
- **Depends on:** T002
- **Scope:** `Application/Common/Result.cs`: `Result`, `Result<T>`, `Error(Type, Code, Message, FieldErrors?)`,
  `ErrorType { Validation, NotFound, Conflict }`; factory helpers `Error.NotFound(code, msg)`,
  `Error.Conflict(...)`, `Error.Validation(fieldErrors)`.
- **Tests:** success/failure invariants (no value on failure, no error on success); field errors only on Validation.
- **Covers:** ADR-05, design §4.1.

### [x] T011 — Permission constants
- **Depends on:** T002
- **Scope:** `Application/Authorization/Permissions.cs` with nested `Students`, `Courses`, `Enrollments` constants
  (exact SRS names) and `All` list.
- **Tests:** `All` has 10 distinct values matching the SRS table exactly (case-sensitive).
- **Covers:** FR-PA-01.

---

## Wave 2 — Entities, paging, ports

### [x] T006 — `Student` entity
- **Depends on:** T004, T005
- **Scope:** `Student` with private setters, private EF ctor, `Create(firstName, lastName, EmailAddress, now)`,
  `Update(...)`; UUID v7 id; trims names; validates via `Guard`; `UpdatedAt` null until `Update`; requires
  `now.Offset == TimeSpan.Zero`. Empty `Enrollments` backing field added in T008 (not here).
- **Tests:** create sets fields/Id/CreatedAt; invalid names throw `DomainValidationException` with property name;
  update sets `UpdatedAt` and keeps `CreatedAt`; non-UTC `now` rejected.
- **Covers:** FR-ST-01/03, MR-12, MR-13.

### [x] T007 — `Course` entity
- **Depends on:** T004
- **Scope:** `Course` with `Create(name, description, now)`, `Update(...)`; name not unique; description trimmed,
  empty → `null`, ≤ 2000.
- **Tests:** as T006 plus EC-CO-03 (empty description → null), 2000/2001 boundary.
- **Covers:** FR-CO-01/03, EC-CO-03.

### [x] T010 — Paging contracts and validation
- **Depends on:** T009
- **Scope:** `PageRequest(Page = 1, PageSize = 20)`, `PagedResponse<T>(Items, Page, PageSize, TotalCount)` with
  computed `TotalPages`; `PageRequestValidator` (FluentValidation): page ≥ 1, 1 ≤ pageSize ≤ 100.
- **Tests:** defaults; 0/-1/101 invalid; `TotalPages` for 0, 25 (size 10 → 3), exact multiples.
- **Covers:** MR-01, D-01, EC-PG-01/02.
- **Notes:** validator also rejects a page whose offset `(page-1)*pageSize` exceeds `int.MaxValue`
  (would otherwise overflow the SQL OFFSET and surface as a 500).

### [ ] T012 — Persistence ports: unit of work and persistence exceptions
- **Depends on:** T009
- **Scope:** `IUnitOfWork.SaveChangesAsync(ct)`; `UniqueConstraintViolationException(constraintName)`,
  `ForeignKeyViolationException(constraintName)` in `Application/Abstractions`.
- **Out of scope:** repository interfaces (added with each feature: T023, T029, T033/T034).
- **Done when:** builds; no tests needed beyond compile (pure contracts).
- **Covers:** NFR-06, design §5.2.

---

## Wave 3 — Enrollment entity

### [x] T008 — `Enrollment` entity and navigations
- **Depends on:** T006, T007
- **Scope:** `Enrollment` (`Id` v7, `StudentId`, `CourseId`, `EnrolledAt`, navigations) with
  `Create(studentId, courseId, now)` rejecting `Guid.Empty`; read-only `Enrollments` collection (backing field) on
  `Student` and `Course`.
- **Tests:** create; empty ids rejected; non-UTC rejected.
- **Covers:** FR-EN-01, SRS §5.3–5.4.

---

## Wave 4 — Infrastructure

### [ ] T013 — `AppDbContext` and entity configurations
- **Depends on:** T008
- **Scope:** `AppDbContext`; `StudentConfiguration`, `CourseConfiguration`, `EnrollmentConfiguration` per design
  §3 (snake_case, lengths from constants, `EmailAddress` converter, `ux_students_email`,
  `ux_enrollments_student_course`, `ix_enrollments_course_id`, cascade FKs,
  `ck_courses_description_length`, backing-field navigations); default `NoTracking`;
  `AddInfrastructure(IServiceCollection, IConfiguration)` registering the context (sensitive logging only in
  Development).
- **Out of scope:** migrations, repositories, unit of work.
- **Tests:** unit test that the EF model (`context.Model`) has the expected indexes, uniqueness, delete behaviour
  and max lengths (no database needed).
- **Covers:** NFR-03, NFR-05, BR-01, BR-04, BR-07.
- **Notes:** the `EmailAddress` converter must use `EmailAddress.FromTrusted` (internal, visible to
  Infrastructure) on read and `.Value` on write. Map `Enrollments` navigations to the `_enrollments` fields.

### [ ] T014 — Initial migration
- **Depends on:** T013
- **Scope:** design-time factory (`IDesignTimeDbContextFactory`) reading the connection string from env;
  `InitialCreate` migration in Infrastructure.
- **Done when:** generated SQL (`dotnet ef migrations script`) reviewed and matches design §3.1 exactly.
- **Covers:** AC-QA-01.

### [ ] T015 — PostgreSQL test fixture and schema tests
- **Depends on:** T014
- **Scope:** `IntegrationTests/Infrastructure/PostgresFixture` (Testcontainers, one container per run, migrations
  applied, table reset helper); schema tests: duplicate email (case-normalised) rejected, duplicate enrollment
  rejected, FK to missing student/course rejected, deleting student/course cascades enrollments only,
  description > 2000 rejected by CHECK.
- **Done when:** tests pass against a real container.
- **Covers:** NFR-05/06, NFR-10, AC-QA-01, BR-04/07.

### [ ] T016 — `UnitOfWork` with PostgreSQL error translation
- **Depends on:** T012, T015
- **Scope:** `Infrastructure/Persistence/UnitOfWork` implementing `IUnitOfWork`: `DbUpdateException` +
  `PostgresException` `23505` → `UniqueConstraintViolationException`, `23503` → `ForeignKeyViolationException`;
  constraint name logged, not exposed. Register in `AddInfrastructure`.
- **Tests:** unit test with constructed `PostgresException`; integration test inserting a duplicate directly
  through the context and asserting the translated exception (deterministic race test, NFR-06).
- **Covers:** NFR-06, SEC-11.

---

## Wave 5 — API host & security

### [ ] T017 — API composition root and options
- **Depends on:** T013
- **Scope:** `Program.cs` minimal host: controllers, `AddInfrastructure`, `TimeProvider.System`, options classes
  `AuthOptions`, `DatabaseOptions`, `SwaggerOptions` bound with validation + `ValidateOnStart` (missing
  Authority/Audience, empty `ValidTokenTypes` fail startup); `MigrateOnStartup` honoured only when true;
  `appsettings.json` / `appsettings.Development.json` with non-secret values only; `public partial class Program`.
- **Out of scope:** authentication, ProblemDetails, Swagger.
- **Tests:** unit tests for options validation.
- **Covers:** NFR-11, MR-17, SEC-12.

### [ ] T018 — Integration test host
- **Depends on:** T015, T017
- **Scope:** `ApiFactory : WebApplicationFactory<Program>` using `PostgresFixture`; `TestTokenIssuer` (RSA key per
  run; builds tokens with chosen claims, exp/nbf, iss, aud, typ, alg, signing key); `QueryCountingInterceptor`
  counting every command; helper `CreateClient(params string[] permissions)`.
- **Tests:** smoke test — host starts, DB reachable; issuer produces a parseable token.
- **Covers:** NFR-10, MR-15, D-07.

### [ ] T019 — Error handling pipeline (ProblemDetails)
- **Depends on:** T009, T018
- **Scope:** `AddProblemDetails` (with `traceId`), `GlobalExceptionHandler : IExceptionHandler`
  (`DomainValidationException` → 400 `ValidationProblemDetails` for that field + warning log; others → 500,
  no details), `UseStatusCodePages`, `ResultHttpMapper` (Result → 200/201/204 or 400/404/409 with `errorCode`),
  camelCase JSON; `[ApiController]` invalid-model responses as ProblemDetails.
- **Tests:** unit tests for `ResultHttpMapper`; integration tests via a test-only controller registered in the
  test host: thrown exception → 500 without stack trace; unmatched route → 404 ProblemDetails; malformed JSON →
  400.
- **Covers:** NFR-07, MR-05, SEC-11, AC-QA-02.

### [ ] T020 — JWT bearer authentication
- **Depends on:** T018
- **Scope:** `AddAuthentication().AddJwtBearer` with every setting in design §7.2 (`ValidAlgorithms`,
  `ValidTypes`, `RequiredClaims`, `ClockSkew` 30 s, `MapInboundClaims=false`, `IncludeErrorDetails=false`,
  `MetadataAddress`/`ValidIssuer` optional); test host overrides keys/issuer with `TestTokenIssuer`.
- **Tests:** against a test-only `[Authorize]` probe endpoint: EC-AU-01…07 → 401 with `WWW-Authenticate: Bearer`,
  ProblemDetails body, no `error_description`; valid token → 200; wrong `typ`/ID-token audience → 401 (AC-AU-06).
- **Covers:** FR-AU-01/02, BR-09, SEC-02/03/03a/04/05/07, AC-AU-01/02/06.

### [ ] T021 — Permission policies and fallback policy
- **Depends on:** T011, T020
- **Scope:** one policy per `Permissions.All` value (`RequireClaim(PermissionClaimType, p)`); fallback policy
  `RequireAuthenticatedUser`; 403 returns ProblemDetails.
- **Tests:** probe endpoint with a policy: no permission → 403; other permission → 403; wrong case → 403;
  permission in a custom header → 403; correct permission → 200; unauthenticated request to an unmatched route
  → 401.
- **Covers:** FR-PA-01/02/03, SEC-01, SEC-06, EC-AU-08…11, AC-AU-04.

---

## Wave 6a — Students

### [ ] T022 — Student DTOs and validators
- **Depends on:** T005, T009
- **Scope:** `CreateStudentRequest`, `UpdateStudentRequest`, `StudentResponse`; validators using constants and
  `EmailAddress.TryCreate`; mapping `Student → StudentResponse`.
- **Tests:** each rule in MR-03 for names/email; all invalid fields reported together.
- **Covers:** MR-03, SEC-09/10, AC-ST-03.

### [ ] T023 — `IStudentRepository` and EF implementation
- **Depends on:** T010, T016, T022
- **Scope:** interface (design §5) and `StudentRepository`: projections to `StudentResponse`, paging sorted by
  `LastName, FirstName, Id`, `FindForUpdateAsync` (tracked), `ExistsAsync`, `EmailExistsAsync(excludingId)`,
  `Add`, `DeleteAsync` via `ExecuteDeleteAsync`. Register in DI.
- **Tests (integration, repository level):** paging/sort/totals (ASCII data); email-exists incl. excluding self;
  delete returns false when missing; delete cascades.
- **Covers:** FR-ST-02/04, NFR-02/04, MR-02.
- **Notes:** compare whole value objects in LINQ (`s.Email == email`), not `s.Email.Value` — the latter does
  not translate through a value converter.

### [ ] T024 — `StudentService` read operations
- **Depends on:** T023
- **Scope:** `GetPageAsync` (validates `PageRequest`), `GetByIdAsync` → `NotFound`.
- **Tests (unit, fake repository):** invalid paging → Validation; missing → NotFound; found → value.
- **Covers:** FR-ST-02.

### [ ] T025 — `StudentService.CreateAsync`
- **Depends on:** T023
- **Scope:** design §4.2 create flow incl. race translation to Conflict; uses `TimeProvider`.
- **Tests (unit):** invalid → Validation; duplicate email → Conflict; `UniqueConstraintViolationException` → Conflict;
  success uses `FakeTimeProvider` time.
- **Covers:** FR-ST-01, BR-01, EC-ST-01/12.

### [ ] T026 — `StudentService` update and delete
- **Depends on:** T023
- **Scope:** `UpdateAsync` (NotFound, Conflict excluding self, race), `DeleteAsync` (NotFound).
- **Tests (unit):** EC-ST-06/07/08/11; update sets `UpdatedAt`.
- **Covers:** FR-ST-03/04.

### [ ] T027 — `StudentsController`
- **Depends on:** T019, T021, T024, T025, T026
- **Scope:** 5 endpoints of design §6.1 with policies, `{id:guid}`, `CreatedAtAction` for 201 + `Location`,
  XML docs/response attributes.
- **Tests (integration):** AC-ST-01…07; per endpoint 401 (no token) and 403 (wrong permission); EC-ST-04 (extra
  fields ignored), EC-ST-05, EC-ST-09, EC-ST-12 (N parallel creates → one 201).
- **Covers:** FR-ST-01…04, AC-AU-03 (students part).

## Wave 6b — Courses (independent of 6a)

### [ ] T028 — Course DTOs and validators
- **Depends on:** T009, T007
- **Scope:** `CreateCourseRequest`, `UpdateCourseRequest`, `CourseResponse`, `CourseSummary`; validators; mapping.
- **Tests:** name/description rules and boundaries.
- **Covers:** MR-03, D-02, AC-CO-02.

### [ ] T029 — `ICourseRepository` and EF implementation
- **Depends on:** T010, T016, T028
- **Scope:** as T023 without email; sort `Name, Id`.
- **Tests (integration):** paging/sort; delete cascades enrollments only.
- **Covers:** FR-CO-02/04, NFR-02/04.

### [ ] T030 — `CourseService`
- **Depends on:** T029
- **Scope:** `GetPageAsync`, `GetByIdAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync`.
- **Tests (unit):** validation, NotFound paths, duplicate names allowed, timestamps.
- **Covers:** FR-CO-01…04, EC-CO-01…05.

### [ ] T031 — `CoursesController` (CRUD endpoints)
- **Depends on:** T019, T021, T030
- **Scope:** 5 CRUD endpoints with policies.
- **Out of scope:** `GET /api/courses/{id}/students` (T038).
- **Tests (integration):** AC-CO-01…05; 401/403 per endpoint.
- **Covers:** FR-CO-01…04.

---

## Wave 7 — Enrollments

### [ ] T032 — Enrollment DTOs
- **Depends on:** T022, T028
- **Scope:** `EnrollmentResponse`, `StudentCoursesResponse`, `CourseStudentItem`.
- **Done when:** builds (contracts only).
- **Covers:** MR-07, MR-08.

### [ ] T033 — `IEnrollmentRepository` write operations
- **Depends on:** T016, T032
- **Scope:** `ExistsAsync(studentId, courseId)`, `Add`, `DeleteAsync(studentId, courseId)` + EF implementation.
- **Tests (integration):** exists true/false; delete pair leaves student and course intact; delete missing → false.
- **Covers:** FR-EN-01/04, BR-06.

### [ ] T034 — Enrollment read queries
- **Depends on:** T010, T016, T032
- **Scope:** `GetStudentCoursesAsync` (single projection; `null` when the student does not exist) and
  `GetCourseStudentsPageAsync` (design §5.1: 3 queries — course exists, count, single-query collection projection;
  returns `null` when the course does not exist; students sorted, courses sorted by name, includes requested
  course). Added to `IEnrollmentRepository` and implementation.
- **Tests (integration):** AC-EN-06 shape (S1 once with A,B,C); unknown course → `null`; empty course; page beyond
  last; query count equal for 1 vs 20 students and ≤ 3 (AC-EN-07).
- **Covers:** FR-EN-02/03, BR-10, NFR-01, D-04, D-05.

### [ ] T035 — `EnrollmentService` enroll and unenroll
- **Depends on:** T023, T029, T033
- **Scope:** design §4.2 enroll flow (student checked first, course, duplicate, race → Conflict, FK → NotFound);
  `UnenrollAsync` → NotFound when missing.
- **Tests (unit):** EC-EN-01 (incl. neither exists → student named), EC-EN-02/04/05; success timestamp.
- **Covers:** FR-EN-01/04, BR-04/05/06.

### [ ] T036 — `EnrollmentService` read operations
- **Depends on:** T034
- **Scope:** `GetStudentCoursesAsync` (`null` → NotFound `student.not_found`), `GetCourseStudentsAsync` (validate
  paging first; repository `null` → NotFound `course.not_found`).
- **Tests (unit):** NotFound and validation paths.
- **Covers:** FR-EN-02/03.

### [ ] T037 — `StudentEnrollmentsController`
- **Depends on:** T027, T035, T036
- **Scope:** `POST`/`DELETE /api/students/{studentId}/courses/{courseId}`, `GET /api/students/{id}/courses`
  (`Enrollments.Manage` / `Enrollments.Read`), 201 with `Location` (MR-07).
- **Tests (integration):** AC-EN-01/02/04/05/08/09; N parallel enrolls → one 201 (EC-EN-03); EC-EN-06; 401/403.
- **Covers:** FR-EN-01/02/04.

### [ ] T038 — `GET /api/courses/{id}/students`
- **Depends on:** T031, T036
- **Scope:** action in `CoursesController` with `Enrollments.Read`.
- **Tests (integration):** AC-EN-03/06/07 end-to-end through HTTP (incl. query count); 404 unknown course; 400
  invalid paging; 401/403.
- **Covers:** FR-EN-03, BR-10, NFR-01.

---

## Wave 8 — OpenAPI, health, audit

### [ ] T039 — OpenAPI document and Swagger UI
- **Depends on:** T037, T038
- **Scope:** `AddOpenApi` with document transformer (Bearer scheme) and operation transformer (required
  permission, 401/403 responses); request/response examples; `UseSwaggerUI` **before** authentication;
  `MapOpenApi().AllowAnonymous()`; gated by `Swagger:Enabled`.
- **Tests (integration):** `/openapi/v1.json` anonymous 200 and lists 14 operations each with a permission;
  Swagger UI anonymous 200 when enabled, 404 when disabled.
- **Covers:** FR-DOC-01, MR-18, AC-QA-04.

### [ ] T040 — Health endpoint
- **Depends on:** T019
- **Scope:** `AddHealthChecks().AddDbContextCheck<AppDbContext>()`; `/health` anonymous with minimal JSON writer.
- **Tests (integration):** 200 `{ "status": "Healthy" }` without token; no exception details when unhealthy.
- **Covers:** MR-19, D-09.

### [ ] T041 — Endpoint-policy audit test
- **Depends on:** T039, T040
- **Scope:** test enumerating `EndpointDataSource`: every endpoint has a permission policy or is in the anonymous
  allowlist (`/health`, `/openapi/*`); data-driven check that each endpoint's policy matches design §6.1.
- **Covers:** SEC-01, AC-AU-03, AC-AU-05.

---

## Wave 9 — Containers, identity provider, documentation

### [ ] T042 — API Dockerfile and migration bundle
- **Depends on:** T041
- **Scope:** multi-stage `Dockerfile` (non-root user) for the API; `Dockerfile.migrator` producing an EF migration
  bundle; `.dockerignore`.
- **Done when:** both images build locally; bundle applies migrations to a scratch PostgreSQL.
- **Covers:** MR-17, SEC-12.

### [ ] T043 — docker-compose: database, migrator, API
- **Depends on:** T042
- **Scope:** `docker-compose.yml` with `postgres` (init script creating `student_courses_owner` and DML-only
  `student_courses_app`), one-shot `migrator`, `api` (port 5090, Swagger enabled); secrets via `.env`
  (git-ignored) + committed `.env.example`.
- **Done when:** `docker compose up` → migrator succeeds, `/health` 200, API user cannot run DDL (verified).
- **Covers:** NFR-12, SEC-12, MR-17.

### [ ] T044 — Keycloak dev realm and end-to-end auth check
- **Depends on:** T043
- **Scope:** `deploy/keycloak/realm-dev.json` (`admin-client`, `reader-client`, 10 client roles,
  `permissions` mapper, audience mapper); compose `keycloak` service (port 8085, `KC_HOSTNAME`,
  `KC_HOSTNAME_BACKCHANNEL_DYNAMIC`); API env `Auth:MetadataAddress`, `Auth:ValidIssuer`, `ValidTokenTypes=["JWT"]`,
  `RequiredClaims typ=Bearer`.
- **Done when (manual, recorded):** token from `localhost:8085` accepted by the containerised API;
  `reader-client` gets 403 on POST; Keycloak ID token rejected.
- **Covers:** FR-AU-01, MR-15, SEC-03a, D-07.

### [ ] T045 — README
- **Depends on:** T044
- **Scope:** prerequisites, configuration keys, local run, docker-compose run, migrations, getting a token,
  Swagger usage, running tests, troubleshooting.
- **Done when:** followed step by step on a clean clone without extra knowledge.
- **Covers:** FR-DOC-02, AC-QA-05, NFR-12.

### [ ] T046 — Decisions and AI-usage documentation
- **Depends on:** T044
- **Scope:** `docs/04-decisions.md` (final ADRs, deviations, limitations); `docs/05-ai-usage.md` (what was
  AI-assisted, which reviews were done, what humans verified).
- **Covers:** FR-DOC-03, AC-QA-06, DoD 8–9.

---

## Wave 10 — Review

### [ ] T047 — Security and quality review
- **Depends on:** T045, T046
- **Scope:** run [`Test.md`](Test.md): auth, SQL injection, validation, constraints, query performance/N+1, error
  handling, REST conventions, test gaps; `dotnet list package --vulnerable`; secret scan of the repo.
- **Done when:** every finding fixed (each fix as its own small task) or documented as a known limitation.
- **Covers:** SEC-08, SEC-16, AC-QA-07, SRS §10.
