# Requirements Analysis — Student & Course Management API

| | |
|---|---|
| **Source** | [`requierments.md`](../requierments.md) (SRS v1.0) |
| **Phase** | 1 of 4 — Requirements analysis (no code) |
| **Next phase** | Architecture design ([`Architucture-desgin.md`](../Architucture-desgin.md)) |
| **Status** | Draft — awaiting approval of the open decisions in §8 |

This document restates the SRS as testable requirements, fills the gaps the SRS leaves open, and fixes the
assumptions the implementation will rely on. Requirement IDs from the SRS (`FR-ST-01`, `BR-04`, …) are kept so
every item stays traceable. New IDs introduced here use the prefixes `NFR-`, `MR-` (missing requirement),
`SEC-`, `EC-` (edge case), `AS-` (assumption) and `AC-` (acceptance criterion).

---

## 1. Functional Requirements

### 1.1 Students

| ID | Requirement | Endpoint | Permission | Success | Failure |
|---|---|---|---|---|---|
| FR-ST-01 | Create a student with first name, last name and email. Server generates `Id` and `CreatedAt`. Email must be unique (case-insensitive). | `POST /api/students` | `Students.Create` | 201 + body + `Location` | 400 invalid, 409 duplicate email |
| FR-ST-02a | List students, paginated. | `GET /api/students` | `Students.Read` | 200 paged | 400 invalid paging |
| FR-ST-02b | Get one student by ID. | `GET /api/students/{id}` | `Students.Read` | 200 | 404 |
| FR-ST-03 | Replace a student's editable fields. Server sets `UpdatedAt`. Email stays unique. | `PUT /api/students/{id}` | `Students.Update` | 200 + body | 400, 404, 409 |
| FR-ST-04 | Delete a student and, in the same transaction, all of their enrollments. | `DELETE /api/students/{id}` | `Students.Delete` | 204 | 404 |

### 1.2 Courses

| ID | Requirement | Endpoint | Permission | Success | Failure |
|---|---|---|---|---|---|
| FR-CO-01 | Create a course with name and optional description. Names need **not** be unique. | `POST /api/courses` | `Courses.Create` | 201 + body + `Location` | 400 |
| FR-CO-02a | List courses, paginated. | `GET /api/courses` | `Courses.Read` | 200 paged | 400 invalid paging |
| FR-CO-02b | Get one course by ID. | `GET /api/courses/{id}` | `Courses.Read` | 200 | 404 |
| FR-CO-03 | Replace a course's editable fields. Server sets `UpdatedAt`. | `PUT /api/courses/{id}` | `Courses.Update` | 200 + body | 400, 404 |
| FR-CO-04 | Delete a course and, in the same transaction, all of its enrollments. | `DELETE /api/courses/{id}` | `Courses.Delete` | 204 | 404 |

### 1.3 Enrollments

| ID | Requirement | Endpoint | Permission | Success | Failure |
|---|---|---|---|---|---|
| FR-EN-01 | Enroll an existing student in an existing course. Server sets `EnrolledAt`. No duplicates. | `POST /api/students/{studentId}/courses/{courseId}` | `Enrollments.Manage` | 201 + enrollment body | 404 student/course, 409 duplicate |
| FR-EN-02 | Return a student and all courses they are enrolled in. | `GET /api/students/{id}/courses` | `Enrollments.Read` | 200 | 404 student |
| FR-EN-03 | Return the students enrolled in a course; **each student includes the full list of courses they are enrolled in** (not just the requested one). No duplicate students; query count must not grow with the number of students (no N+1). | `GET /api/courses/{id}/students` | `Enrollments.Read` | 200 paged | 404 course, 400 invalid paging |
| FR-EN-04 | Remove one enrollment. Student and course remain. | `DELETE /api/students/{studentId}/courses/{courseId}` | `Enrollments.Manage` | 204 | 404 enrollment (or student/course) |

### 1.4 Authentication & Authorization

| ID | Requirement |
|---|---|
| FR-AU-01 | The API is an OAuth 2.0 **resource server** only. Tokens are issued by an external OAuth 2.0 / OIDC authorization server; the API issues no tokens and stores no users or passwords. |
| FR-AU-02 | Every request to a protected endpoint must carry a Bearer JWT whose **signature, expiry (`exp`), not-before (`nbf`), issuer (`iss`), audience (`aud`) and algorithm** are validated. Any failure → 401. |
| FR-AU-03 | Authorization relies only on claims inside the validated token: subject (`sub`), optional roles, permissions, `iss`, `aud`, `exp`. |
| FR-PA-01 | Each endpoint requires exactly one permission from the table in §1.1–1.3. |
| FR-PA-02 | Permissions are enforced by ASP.NET Core authorization policies (one policy per permission). Missing/invalid token → **401**; valid token without the permission → **403**. |
| FR-PA-03 | Permissions supplied in request bodies, query strings or custom headers are never considered. |

### 1.5 Documentation

| ID | Requirement |
|---|---|
| FR-DOC-01 | Swagger/OpenAPI document describing all endpoints, request/response schemas, **request/response examples** (SRS §7.5), status codes and the Bearer security scheme (including which permission each endpoint needs). |
| FR-DOC-02 | README covering prerequisites, configuration, database setup, migrations, running the API, obtaining a token, and running tests. |
| FR-DOC-03 | Documentation of assumptions, architectural decisions, and AI-assisted development with the human verification performed (DoD items 8–9). |

---

## 2. Non-Functional Requirements

| ID | Category | Requirement | How it is verified |
|---|---|---|---|
| NFR-01 | Performance | No N+1 queries. `GET /api/courses/{id}/students` executes a **constant number of queries** (target ≤ 3: existence check, count, page + courses) regardless of page size. The loading strategy (single vs. split query) is fixed in the architecture phase so the expected count is stable. | Integration test using a `DbCommandInterceptor` that counts executed reader commands; count for 1 student == count for 20 students. |
| NFR-02 | Performance | Read queries project directly to DTOs with `Select` (no `Include` of whole graphs, no unused columns) and are not tracked. | Review checklist per read query: (a) ends in a DTO projection, (b) no entity returned from a read path, (c) paging applied in SQL (`Skip`/`Take`), not in memory. |
| NFR-03 | Performance | Indexes: unique on `Students.Email`; `Enrollments.Id` surrogate primary key (SRS §5.3) **plus** unique composite on `Enrollments(StudentId, CourseId)` (also serves `StudentId` lookups); non-unique on `Enrollments.CourseId`. | Migration review / schema test. |
| NFR-04 | Performance | All list endpoints are paginated with a deterministic sort order. | Integration tests. |
| NFR-05 | Reliability | Referential integrity enforced **by the database** (FKs with `ON DELETE CASCADE` from Enrollments to Students and Courses), not only by application code. | Integration test deleting a parent with enrollments. |
| NFR-06 | Reliability | Uniqueness (email, enrollment pair) enforced by **database unique constraints**. Constraint violations that slip past the application pre-check (races) are translated centrally: PostgreSQL `23505` (unique violation) → 409, `23503` (FK violation) → 404 — never 500. | (a) Deterministic integration test that bypasses the pre-check and asserts the 23505→409 / 23503→404 mapping; (b) N parallel identical requests → exactly one 201, the rest 409. |
| NFR-07 | Reliability | Exceptions handled centrally; **every** error response — including 401/403 from the auth middleware and 404 from unmatched routes, which ASP.NET Core returns with empty bodies by default — uses RFC 7807 `ProblemDetails` (`AddProblemDetails()` + `UseStatusCodePages()` / auth event handlers). No stack traces, SQL, constraint names or connection details. | Integration tests on 400/401/403/404/409/500 asserting `application/problem+json`. |
| NFR-08 | Maintainability | Clean Architecture layering (Domain → Application → Infrastructure → API); business logic outside controllers; DTOs for every request/response; constructor DI; SOLID; no speculative abstractions. | Project references enforce direction (Domain references nothing; Application references only Domain; API does not reference EF types in controllers); verified by an architecture test or reference review. |
| NFR-09 | Maintainability | Consistent naming: plural resource routes, camelCase JSON, PascalCase C#. | Code review. |
| NFR-10 | Testability | Unit tests (xUnit) for domain/application rules; integration tests (`WebApplicationFactory`) against a **real PostgreSQL** instance (e.g. Testcontainers) — not the EF in-memory provider, which does not enforce constraints. | CI / `dotnet test`. |
| NFR-11 | Operability | Configuration (connection string, authority, audience) via `appsettings` + environment variables / user-secrets; nothing secret in source control. | Repo scan. |
| NFR-12 | Portability | The application and its database can be started locally from README instructions alone. | Manual walkthrough. |

---

## 3. Missing or Under-specified Requirements

The SRS leaves the following open. Each item has a proposed resolution; those marked **Decision** need sign-off (summarised in §8).

| ID | Gap | Proposed resolution |
|---|---|---|
| MR-01 | **Pagination contract** — parameter names, defaults, limits, response shape. | Query `page` (default 1, ≥ 1) and `pageSize` (default 20, 1–100). Out-of-range → 400 (not silently clamped). Response: `{ items, page, pageSize, totalCount, totalPages }`. **Decision** |
| MR-02 | **Sort order** for lists (needed for stable paging). | Students: `LastName, FirstName, Id`. Courses: `Name, Id`. No client-controlled sorting/filtering in v1. |
| MR-03 | **Validation rules** beyond "required". | Names trimmed; must be non-empty after trimming; max lengths per §5 of SRS. Email: trimmed, ≤ 255 chars, and a defined format rule (`[EmailAddress]` alone only checks for an `@`): exactly one `@`, non-empty local part, domain with at least one `.`, no whitespace or control characters; no DNS/MX lookup. Course description: optional, ≤ 2,000 chars (SRS says `TEXT`; a cap prevents abuse). **Decision** on description cap. |
| MR-04 | **Case-insensitive email uniqueness mechanism.** | Normalise email to lower-case invariant **in one place only (the application/domain layer)** before persisting, and enforce a plain unique index on the stored value. Mixing C# `ToLowerInvariant` and PostgreSQL `lower()` is avoided because they can disagree on some Unicode. Trade-off: original casing is not preserved. Alternatives: unique expression index on `lower("Email")` (keeps casing), or `citext` (keeps casing, needs an extension). **Decision** |
| MR-05 | **Error response format.** | RFC 7807 `ProblemDetails`; validation errors use `ValidationProblemDetails` with per-field messages. Include a `traceId` for support correlation. |
| MR-06 | **PUT semantics.** | Full replacement of editable fields only (`FirstName`, `LastName`, `Email` / `Name`, `Description`). `Id`, `CreatedAt`, `UpdatedAt` are never bindable. PUT on a missing ID → 404 (no upsert). PATCH not supported. |
| MR-07 | **Enrollment create response.** | 201 with `{ id, studentId, courseId, enrolledAt }`. `Location: /api/students/{studentId}/courses` — it points to the collection because the SRS defines no endpoint for a single enrollment, and adding one would change the approved API surface. The `Enrollment.Id` surrogate key from SRS §5.3 is kept. |
| MR-08 | **Shape of `GET /api/courses/{id}/students`.** "Other courses" is ambiguous: with or without the requested course? | Return each student's **complete** course list (including the requested course) — the superset satisfies "not only the requested course" and avoids client-side merging. **Decision** |
| MR-09 | **Pagination of nested lists.** | `GET /api/courses/{id}/students` is paginated by student. `GET /api/students/{id}/courses` returns `{ student, courses[] }` unpaginated (a student's course count is naturally small and no capacity rules exist). ⚠️ This **deviates from SRS §7.2** ("List endpoints should support pagination") and is only adopted if approved; otherwise both are paginated. **Decision** |
| MR-10 | **Permission for nested read endpoints.** Both return student *and* course data. | Require `Enrollments.Read` only (one policy per endpoint). **Decision** |
| MR-11 | **Malformed IDs** in routes (non-GUID). | Deliberate choice: use `{id:guid}` route constraints, so a non-GUID does not match any route → 404 (without the constraint, model binding would return 400). Because the fallback policy (SEC-01) also applies to unmatched requests, an **unauthenticated** caller gets 401 first; 404 is returned only to authenticated callers. Documented in Swagger. |
| MR-12 | **Identifier generation.** | Server-generated GUIDs; prefer UUID v7 (`Guid.CreateVersion7()`) for index locality. Client-supplied IDs are ignored. |
| MR-13 | **Timestamps.** | Server-assigned, UTC, `timestamptz`, ISO-8601 in JSON. `UpdatedAt` is `null` until first update. Values are always `DateTimeKind.Utc` / `DateTimeOffset` (Npgsql rejects non-UTC `DateTime` for `timestamptz`). Time is read from an injected `TimeProvider` so tests can control it. |
| MR-14 | **Concurrent updates to the same record.** | Last-write-wins in v1 (no optimistic concurrency/ETags) — not required by SRS. Uniqueness races are still safe via DB constraints (NFR-06). |
| MR-15 | **Identity provider for local development and tests.** | Tests: an in-process test token issuer (self-generated RSA key, test issuer/audience) so tests stay hermetic. Local/dev: any OIDC provider configured by `Authority` + `Audience` (README shows Keycloak via Docker as an example). **Decision** |
| MR-16 | **Permission claim name and format.** Providers differ (`scope`, `permissions`, `roles`). | Claim type `permissions`, one claim per value (JSON array in the token). Values compared case-sensitively (ordinal). Configurable claim type so the IdP can be swapped. **Decision** |
| MR-17 | **Database migrations at runtime.** | Applied explicitly via `dotnet ef database update` (or a migration bundle); optional auto-migrate only in Development. Never silently in Production. |
| MR-18 | **Swagger exposure.** | Controlled by a configuration flag (e.g. `Swagger:Enabled`), on by default in Development and enabled in the provided docker-compose setup, so reviewers always have it (DoD §12.6). Includes Bearer auth so endpoints can be exercised. Swagger endpoints are anonymous but the API they describe is not. |
| MR-19 | **Health endpoint** (not in SRS). | Optional anonymous `GET /health` including a DB check — useful for Docker/compose. Low cost; include only if approved. **Decision** |
| MR-20 | **Logging.** | Structured logging via `ILogger`; never log tokens, connection strings, or full request bodies (email is PII). |
| MR-21 | **Request size / abuse limits.** | Rely on Kestrel default body limit; field length validation bounds payloads. Rate limiting out of scope for v1. |
| MR-22 | **API versioning, CORS.** | Neither in v1 (SRS §9.15; no frontend). CORS stays disabled. |

---

## 4. Security Requirements

| ID | Requirement | Rationale / threat |
|---|---|---|
| SEC-01 | **Deny by default**: a fallback authorization policy requires an authenticated user, so any endpoint without an explicit policy is still protected. Only explicitly marked endpoints (e.g. `/health`, Swagger in Development) are anonymous. | Prevents accidentally unprotected endpoints. |
| SEC-02 | JWT validation: `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ValidateIssuerSigningKey`, `RequireSignedTokens`, `RequireExpirationTime` all `true`. `MapInboundClaims = false` so `sub`, `permissions` and `roles` keep their JWT names instead of being rewritten to legacy `ClaimTypes` URIs. | FR-AU-02, BR-09; predictable claim names. |
| SEC-03 | Restrict accepted algorithms to the asymmetric algorithm(s) of the IdP (e.g. `RS256`); `alg: none` and HMAC-with-public-key confusion are rejected. | Algorithm-confusion attacks. |
| SEC-03a | Only **access tokens** are accepted, not ID tokens. Audience validation is the main defence (an ID token's `aud` is the client ID, not the API). In addition, when the IdP issues RFC 9068 tokens, `ValidTypes` is restricted to `at+jwt`. The allowed types are configurable because some IdPs (e.g. Keycloak) use `typ: JWT`. | Token substitution. |
| SEC-04 | Clock skew reduced from the 5-minute default to ≤ 30 seconds. | Limits use of just-expired tokens. |
| SEC-05 | Signing keys obtained from the IdP's OIDC metadata/JWKS (`Authority`), with `RequireHttpsMetadata = true` outside Development. No signing key in source code or committed config. | NFR-11, SRS §7.1. |
| SEC-06 | Permissions come only from validated token claims (FR-PA-03). The API has no endpoint that grants, reads or changes permissions. | Privilege escalation. |
| SEC-07 | 401 responses include `WWW-Authenticate: Bearer` and do not reveal *why* a token failed. `JwtBearerOptions.IncludeErrorDetails = false` is set explicitly; the default (`true`) adds an `error_description` such as "The token expired at …". | Information disclosure. |
| SEC-08 | All DB access via EF Core LINQ (parameterised). Raw SQL is not used; if ever needed, only `FromSql`/`ExecuteSql` with interpolated parameters — never string concatenation. | SQL injection. |
| SEC-09 | Request DTOs contain only client-editable fields (no `Id`, timestamps, or foreign keys in bodies) — protects against mass assignment/over-posting. | Mass assignment. |
| SEC-10 | All input validated server-side (type, required, length, format) before reaching the database. | Injection, data integrity. |
| SEC-11 | Error responses never contain exception messages, stack traces, SQL, or DB constraint names in non-Development environments. | Information disclosure (SRS §7.4). |
| SEC-12 | Connection strings and IdP settings supplied by environment variables / user-secrets; `.env` and secrets files are git-ignored; the DB user used by the API has least privilege (no superuser). | SRS §7.1. |
| SEC-13 | HTTPS redirection and HSTS outside Development; TLS termination may be at a reverse proxy in containers. | SRS §7.1. |
| SEC-14 | No tokens, secrets or PII logged (MR-20). | Data protection. |
| SEC-15 | Paging limits enforced (MR-01) so a single request cannot pull the whole table. | Resource exhaustion. |
| SEC-16 | NuGet dependencies checked for known vulnerabilities (`dotnet list package --vulnerable`) before delivery. | Supply-chain risk. |

> Note: SRS §7.1 mentions password hashing "if managed by an identity provider". Because the API stores no
> credentials (FR-AU-01), this is the IdP's responsibility and has no implementation impact here.

---

## 5. Edge Cases

### 5.1 Students

| ID | Scenario | Expected |
|---|---|---|
| EC-ST-01 | Create with email differing only by case from an existing one (`A@x.com` vs `a@x.com`). | 409 |
| EC-ST-02 | Email with leading/trailing whitespace. | Trimmed, then validated and compared. |
| EC-ST-03 | Names that are empty, whitespace-only, or > 100 chars; email > 255 chars or malformed. | 400 with field-level errors |
| EC-ST-04 | Body contains `id`, `createdAt` or unknown fields. | Ignored; server values used. |
| EC-ST-05 | Malformed JSON / wrong content type / empty body. | 400; unsupported media type → 415 (ASP.NET Core framework default, not listed in SRS §6.5 but kept as the correct REST status) |
| EC-ST-06 | Update keeps the same email (any casing) for the same student. | 200 — not a self-conflict. |
| EC-ST-07 | Update to an email owned by another student. | 409 |
| EC-ST-08 | Get/update/delete a non-existent but well-formed GUID. | 404 |
| EC-ST-09 | Non-GUID ID in route. | Authenticated: 404 (MR-11). Unauthenticated: 401. |
| EC-ST-10 | Delete a student with enrollments. | 204; enrollments removed; courses unchanged. |
| EC-ST-11 | Delete the same student twice. | Second call 404 |
| EC-ST-12 | N parallel creates with the same email. | Exactly one 201, the rest 409 (never 500). Also covered deterministically by the 23505 mapping test (NFR-06). |
| EC-ST-13 | Unicode / accented names (`José`, `Müller`), apostrophes, hyphens (`O'Brien`, `Smith-Jones`). | Accepted |

### 5.2 Courses

| ID | Scenario | Expected |
|---|---|---|
| EC-CO-01 | Two courses with the same name. | Both 201 (names not unique). |
| EC-CO-02 | Name empty/whitespace/> 200 chars; description over cap. | 400 |
| EC-CO-03 | Description omitted, `null`, or empty string. | Accepted; stored as `null` (empty normalised to `null`). |
| EC-CO-04 | Delete course with enrollments. | 204; enrollments removed; students unchanged. |
| EC-CO-05 | Non-existent course for get/update/delete. | 404 |

### 5.3 Enrollments

| ID | Scenario | Expected |
|---|---|---|
| EC-EN-01 | Enroll when student does not exist / course does not exist / neither exists. | 404 naming the missing resource. The student is checked first, so if neither exists the 404 names the student. |
| EC-EN-02 | Enroll the same pair twice. | Second call 409 |
| EC-EN-03 | N parallel enroll requests for the same pair. | Exactly one 201, the rest 409 (DB unique constraint; deterministic 23505 test per NFR-06) |
| EC-EN-04 | Student or course deleted between existence check and insert. | FK violation mapped to 404, not 500 |
| EC-EN-05 | Remove a non-existent enrollment (both entities exist). | 404 |
| EC-EN-06 | Remove then re-enroll the same pair. | 201; new `EnrolledAt` |
| EC-EN-07 | `GET /students/{id}/courses` for a student with no enrollments. | 200 with empty `courses` |
| EC-EN-08 | `GET /courses/{id}/students` for a course with no students. | 200 with empty `items`, `totalCount = 0` |
| EC-EN-09 | Course listing where a student is enrolled in many courses. | Student appears **once**, with every course listed once. |
| EC-EN-10 | Page beyond the last page. | 200 with empty `items` and correct `totalCount` |

### 5.4 Authentication & Authorization

| ID | Scenario | Expected |
|---|---|---|
| EC-AU-01 | No `Authorization` header. | 401 |
| EC-AU-02 | Malformed token / non-Bearer scheme. | 401 |
| EC-AU-03 | Expired token (beyond clock skew). | 401 |
| EC-AU-04 | Token with `nbf` in the future. | 401 |
| EC-AU-05 | Wrong issuer / wrong audience. | 401 |
| EC-AU-06 | Signature by an untrusted key; tampered payload. | 401 |
| EC-AU-07 | `alg: none` or HS256 token. | 401 |
| EC-AU-08 | Valid token, no permissions. | 403 |
| EC-AU-09 | Valid token, permission for a different operation (e.g. `Students.Read` on `POST /api/students`). | 403 |
| EC-AU-10 | Permission with wrong casing (`students.read`). | 403 (ordinal match) |
| EC-AU-11 | Permission supplied in a custom header or body. | Ignored → 403 |
| EC-AU-12 | 404 vs 403 ordering: user without permission requests a non-existent resource. | 403 (authorization evaluated before resource lookup; no existence leak) |
| EC-AU-13 | Invalid body sent by unauthenticated user. | 401 (authentication before validation) |

### 5.5 Pagination

| ID | Scenario | Expected |
|---|---|---|
| EC-PG-01 | No paging params. | Defaults (page 1, size 20) |
| EC-PG-02 | `page=0`, negative, `pageSize=0`, `pageSize=101`, non-numeric. | 400 |

---

## 6. Assumptions

SRS §9 assumptions 1–15 are adopted unchanged. Additional assumptions:

| ID | Assumption |
|---|---|
| AS-01 | Single-tenant, single database; no ownership-based access (SRS §9.12). |
| AS-02 | "Authorized users" are API clients presenting tokens from one configured issuer and one audience. |
| AS-03 | Deleting a student or course hard-deletes its enrollments (SRS §9.6, §9.14); no enrollment history is retained. |
| AS-04 | No business rule prevents enrolling, updating or deleting at any time (no terms, capacity, or status). |
| AS-05 | Expected data volumes are modest (assessment scale); no caching layer is required. |
| AS-06 | Target runtime: .NET 10 (SDK 10.0.400 is installed), EF Core 10, Npgsql EF provider, PostgreSQL ≥ 16. |
| AS-07 | Integration tests run against a disposable PostgreSQL in Docker; Docker is available on developer machines. |
| AS-08 | JSON uses camelCase property names and ISO-8601 UTC timestamps. |

---

## 7. Acceptance Criteria

Format: *Given / When / Then*. **Level**: U = unit test, I = integration test (WebApplicationFactory + PostgreSQL),
M = manual/review. Every SRS §10 checkbox maps to at least one row.

### 7.1 Students

| ID | Criterion | Level | Traces |
|---|---|---|---|
| AC-ST-01 | Given a token with `Students.Create`, when posting a valid student, then 201 is returned with the student (server `id`, `createdAt`, `updatedAt = null`) and a `Location` header that resolves via GET. | I | FR-ST-01 |
| AC-ST-02 | Given an existing student with `a@x.com`, when creating or updating another student with `A@X.COM`, then 409 is returned and no row changes. | U+I | BR-01, EC-ST-01/07 |
| AC-ST-03 | Given invalid fields (EC-ST-03), when creating or updating, then 400 `ValidationProblemDetails` lists each invalid field. | U+I | FR-ST-01/03 |
| AC-ST-04 | Given 25 students (ASCII-only names, so the result does not depend on database collation), when `GET /api/students?page=2&pageSize=10`, then 10 items sorted by last name, first name are returned with `totalCount = 25`, `totalPages = 3`. | I | FR-ST-02, NFR-04 |
| AC-ST-05 | Given a student, when `GET /api/students/{id}`, then 200 with the student; for an unknown ID, 404 `ProblemDetails`. | I | FR-ST-02 |
| AC-ST-06 | Given a student and a controlled `TimeProvider`, when PUT with valid data, then 200, fields updated, `updatedAt` equals the provider's time, `createdAt` unchanged; unknown ID → 404. | I | FR-ST-03 |
| AC-ST-07 | Given a student enrolled in 2 courses, when deleted, then 204, the student is gone, its enrollments are gone, and both courses still exist. | I | FR-ST-04, BR-07 |

### 7.2 Courses

| ID | Criterion | Level | Traces |
|---|---|---|---|
| AC-CO-01 | Given `Courses.Create`, when posting a valid course, then 201 with body and `Location`; a second course with the same name also returns 201. | I | FR-CO-01, EC-CO-01 |
| AC-CO-02 | Given invalid course fields, when creating or updating, then 400 with field errors. | U+I | FR-CO-01/03 |
| AC-CO-03 | List (paginated, sorted by name) and get-by-ID behave as AC-ST-04/05. | I | FR-CO-02 |
| AC-CO-04 | Update behaves as AC-ST-06. | I | FR-CO-03 |
| AC-CO-05 | Given a course with 3 enrolled students, when deleted, then 204, its enrollments are gone, and all 3 students still exist. | I | FR-CO-04, BR-07 |

### 7.3 Enrollments

| ID | Criterion | Level | Traces |
|---|---|---|---|
| AC-EN-01 | Given an existing student and course and `Enrollments.Manage`, when enrolling, then 201 with `enrolledAt`. | I | FR-EN-01, BR-05 |
| AC-EN-02 | Given a student, when enrolled in courses A and B, then both succeed and `GET /students/{id}/courses` returns A and B. | I | BR-02, FR-EN-02 |
| AC-EN-03 | Given course A, when students S1 and S2 enroll, then both succeed and `GET /courses/{A}/students` returns S1 and S2. | I | BR-03 |
| AC-EN-04 | Given S1 already in A, when enrolling S1 in A again (sequentially, or as N parallel requests), then the duplicates get 409 and exactly one enrollment row exists; a unique-violation raised with the pre-check bypassed also maps to 409. | I | BR-04, EC-EN-02/03, NFR-06 |
| AC-EN-05 | Given an unknown student or course ID, when enrolling, then 404. | I | BR-05 |
| AC-EN-06 | Given S1 in A, B, C and S2 in A only, when `GET /courses/{A}/students`, then S1 appears once with courses [A, B, C] and S2 appears once with [A]. | I | FR-EN-03, BR-10 |
| AC-EN-07 | Given course A with 1 student and then with 20 students (each in several courses), when `GET /courses/{A}/students` (pageSize 20), then the number of SQL commands counted by a `DbCommandInterceptor` is the same in both cases and ≤ 3. | I | NFR-01 |
| AC-EN-08 | Given S1 in A, when `DELETE /students/{S1}/courses/{A}`, then 204, S1 and A still exist, and S1's courses no longer include A; repeating the call → 404. | I | FR-EN-04, BR-06 |
| AC-EN-09 | `GET /students/{id}/courses` for an unknown student → 404; for a student with no courses → 200 and empty list. | I | FR-EN-02, EC-EN-07 |

### 7.4 Authentication & Authorization

| ID | Criterion | Level | Traces |
|---|---|---|---|
| AC-AU-01 | Given a correctly signed token with valid `iss`, `aud`, `exp` and the needed permission, then the request succeeds. | I | FR-AU-02 |
| AC-AU-02 | Given each case EC-AU-01 … EC-AU-07, then 401 with `WWW-Authenticate: Bearer`, a `ProblemDetails` body, and no `error_description`. | I | FR-AU-02, BR-09, SEC-07 |
| AC-AU-03 | For **every** endpoint, a valid token lacking that endpoint's permission → 403, and a token with only that permission → not 401/403. (Data-driven test over the endpoint/permission matrix in §1.) | I | FR-PA-01/02, BR-08 |
| AC-AU-04 | Given EC-AU-10/11 (wrong-case permission, permission in header/body), then 403. | I | FR-PA-03 |
| AC-AU-05 | Enumerating all endpoints from `EndpointDataSource`: each endpoint has authorization metadata naming a permission policy **or** is on an explicit anonymous allowlist (`/health`, Swagger). Additionally, an unauthenticated request to an unmatched route returns 401 (fallback policy active). | I | SEC-01 |
| AC-AU-06 | Given a token whose `typ` is not in the configured allowed types, or whose `aud` is the client ID (an ID token), then 401. | I | SEC-03a |

### 7.5 Quality, Data Integrity & Documentation

| ID | Criterion | Level | Traces |
|---|---|---|---|
| AC-QA-01 | `dotnet ef database update` applies all migrations to an empty PostgreSQL database without errors; schema has the PKs, FKs (cascade), unique and secondary indexes from NFR-03/05. | I/M | SRS §10 |
| AC-QA-02 | An unhandled exception returns 500 `ProblemDetails` with no stack trace or internal message. | I | NFR-07, SEC-11 |
| AC-QA-03 | Unit tests exist for at least: name/email/description validation (each rule in MR-03), email normalisation, duplicate-email detection on create and update (incl. self-update), duplicate-enrollment detection, not-found results for each service operation, and pagination argument validation. Integration tests cover every endpoint for its success path, 401, and 403. | U+I | SRS §10 |
| AC-QA-04 | Swagger UI (Development and docker-compose) lists all 14 endpoints with schemas, examples, status codes, required permission, and a working Bearer "Authorize" button. | M | FR-DOC-01, MR-18 |
| AC-QA-05 | Following only the README, a new developer can start PostgreSQL, apply migrations, run the API, call an endpoint with a token, and run the test suite. | M | FR-DOC-02, NFR-12 |
| AC-QA-06 | Docs record assumptions, architecture decisions, AI usage and human verification. | M | FR-DOC-03 |
| AC-QA-07 | No secrets in the repository; `dotnet list package --vulnerable` reports none. | M | SEC-12, SEC-16 |

---

## 8. Open Decisions (require approval before architecture design)

The analysis proceeds with the **recommended** option for each item unless told otherwise.

| # | Decision | Recommended | Alternative |
|---|---|---|---|
| D-01 | Paging defaults & out-of-range handling (MR-01) | page 1, size 20, max 100; out-of-range → 400 | Clamp silently |
| D-02 | Course description max length (MR-03) | 2,000 chars | Unbounded `TEXT` |
| D-03 | Case-insensitive email (MR-04) | Normalise to lower-case in the app + unique index | Unique index on `lower("Email")` (keeps casing), or `citext` column (keeps casing, needs extension) |
| D-04 | Course→students response (MR-08) | Each student's **full** course list, incl. requested course | Exclude the requested course |
| D-05 | Nested list pagination (MR-09) | Paginate `/courses/{id}/students`; not `/students/{id}/courses` (deviates from SRS §7.2) | Paginate both (strict SRS compliance) |
| D-06 | Permission for nested reads (MR-10) | `Enrollments.Read` only | Also require `Students.Read` / `Courses.Read` |
| D-07 | IdP for dev/tests (MR-15) | Test token issuer in tests; Keycloak (Docker) documented for local use | Real IdP required for tests |
| D-08 | Permission claim (MR-16) | `permissions` claim, configurable, ordinal match | `scope` claim (space-delimited) |
| D-09 | Health endpoint (MR-19) | Include anonymous `/health` | Omit |

---

## 9. Out of Scope

As SRS §11, plus: token issuance and user management inside the API, PATCH endpoints, filtering/searching/custom
sorting, optimistic concurrency/ETags, rate limiting, CORS, API versioning, caching, and soft deletion.
