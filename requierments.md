# Student & Course Management API
## Software Requirements Specification (SRS)

**Project:** Student and Course Management REST API  
**Version:** 1.0  
**Status:** Initial Specification  
**Technology Stack:** C#, ASP.NET Core Web API, Entity Framework Core, PostgreSQL

---

## 1. Project Overview

The purpose of this project is to develop a RESTful API for managing students, courses, and student course enrollments.

The system will allow authorized users to perform CRUD operations on students and courses, enroll students in multiple courses, and retrieve enrollment information.

The API will implement OAuth 2.0 authentication using JWT access tokens and permission-based authorization to protect resources and control access to operations.

The implementation should follow clean coding practices, maintainable architecture, proper separation of concerns, and secure API development principles.

## 2. Project Objectives

The primary objectives are:

1. Provide RESTful endpoints for managing students.
2. Provide RESTful endpoints for managing courses.
3. Support many-to-many relationships between students and courses.
4. Allow students to enroll in multiple courses.
5. Retrieve students enrolled in a specific course, including their other enrolled courses.
6. Secure API endpoints using OAuth 2.0 and JWT authentication.
7. Implement granular permission-based authorization.
8. Maintain data integrity and consistency using PostgreSQL and Entity Framework Core.
9. Provide API documentation through OpenAPI/Swagger.

## 3. Technology Requirements

| Component | Technology |
|---|---|
| Programming Language | C# |
| Backend Framework | ASP.NET Core Web API |
| ORM | Entity Framework Core |
| Database | PostgreSQL |
| Database Provider | Npgsql |
| Authentication | OAuth 2.0 / OpenID Connect |
| Token Format | JWT |
| Authorization | Claims-based / Policy-based |
| API Documentation | Swagger / OpenAPI |
| Unit Testing | xUnit |
| Integration Testing | ASP.NET Core WebApplicationFactory |

## 4. Functional Requirements

### 4.1 Student Management

The system shall provide the following operations:

**FR-ST-01: Create Student**

- The system shall allow authorized users to create a student.
- Each student shall have a unique identifier.
- A student's email address must be unique.
- Required fields must be validated before saving.
- The system shall return the created student information.

**FR-ST-02: Retrieve Students**

- The system shall allow authorized users to retrieve a list of students.
- The system shall support retrieving a student by ID.
- The system shall return appropriate responses when a student does not exist.

**FR-ST-03: Update Student**

- The system shall allow authorized users to update student information.
- The system shall validate updated data.
- The system shall prevent duplicate email addresses.

**FR-ST-04: Delete Student**

- The system shall allow authorized users to delete a student.
- Associated enrollment records shall be handled consistently.
- The system shall return an appropriate response when the student does not exist.

### 4.2 Course Management

**FR-CO-01: Create Course**

- The system shall allow authorized users to create courses.
- Each course shall have a unique identifier.
- Course name and other required fields must be validated.

**FR-CO-02: Retrieve Courses**

- The system shall allow authorized users to retrieve all courses.
- The system shall support retrieving a specific course by ID.
- The system shall return appropriate responses when a course does not exist.

**FR-CO-03: Update Course**

- The system shall allow authorized users to update course information.
- Updated information must pass validation.

**FR-CO-04: Delete Course**

- The system shall allow authorized users to delete courses.
- Associated enrollment records shall be handled consistently.
- The system shall return an appropriate response when the course does not exist.

### 4.3 Student Enrollment Management

**FR-EN-01: Enroll Student in Course**

- The system shall allow authorized users to enroll a student in a course.
- A student may enroll in multiple courses.
- A course may have multiple students.
- The system shall validate that both the student and course exist.
- Duplicate enrollments shall not be allowed.
- The enrollment operation shall maintain database consistency.

**FR-EN-02: Retrieve Student Enrollments**

- The system shall allow authorized users to retrieve all courses associated with a specific student.
- The response shall include the student's information and enrolled courses.

**FR-EN-03: Retrieve Students Enrolled in a Course**

- The system shall allow authorized users to retrieve students enrolled in a specific course.
- The response shall include each student's information.
- The response shall include all other courses in which each student is enrolled, not only the requested course.
- The system shall avoid unnecessary database queries and duplicate student records.

**FR-EN-04: Remove Student Enrollment**

- The system shall allow authorized users to remove a student's enrollment from a course.
- The operation shall not delete the student or course.
- The system shall return an appropriate response if the enrollment does not exist.

### 4.4 Authentication

**FR-AU-01: OAuth 2.0 Authentication**

- The API shall support OAuth 2.0-based authentication.
- Authentication shall use a trusted OAuth 2.0 / OpenID Connect authorization server.
- The authorization server shall issue JWT access tokens.
- The API shall validate incoming access tokens.

**FR-AU-02: JWT Validation**

The API shall validate:

- Token signature.
- Token expiration.
- Issuer.
- Audience.
- Applicable signing and validation algorithms.

Requests with missing, invalid, or expired access tokens shall be rejected.

**FR-AU-03: Token Claims**

The access token shall contain the claims necessary for authorization, including:

- User identifier.
- User roles, where applicable.
- Granted permissions.
- Issuer and audience.
- Expiration information.

### 4.5 Permission-Based Authorization

**FR-PA-01: Permission Enforcement**

The system shall enforce permissions on protected API endpoints.

Suggested permissions:

| Permission | Description |
|---|---|
| Students.Read | Retrieve student information |
| Students.Create | Create students |
| Students.Update | Update students |
| Students.Delete | Delete students |
| Courses.Read | Retrieve course information |
| Courses.Create | Create courses |
| Courses.Update | Update courses |
| Courses.Delete | Delete courses |
| Enrollments.Read | Retrieve enrollment information |
| Enrollments.Manage | Create and remove enrollments |

**FR-PA-02: Authorization Policies**

- Permissions shall be enforced using ASP.NET Core authorization policies.
- Authorization shall be based on validated token claims.
- Users without the required permission shall receive HTTP 403 Forbidden.
- Unauthenticated users shall receive HTTP 401 Unauthorized.
- Authorization checks shall be performed on the server side.

**FR-PA-03: Permission Assignment**

- Permissions shall be granted through the configured authorization server or identity management mechanism.
- The API shall not trust permissions supplied directly by clients in request bodies or headers.

## 5. Data Requirements

### 5.1 Student Entity

| Field | Data Type | Constraints |
|---|---|---|
| Id | UUID | Primary Key |
| FirstName | VARCHAR(100) | Required |
| LastName | VARCHAR(100) | Required |
| Email | VARCHAR(255) | Required, Unique |
| CreatedAt | TIMESTAMPTZ | Required |
| UpdatedAt | TIMESTAMPTZ | Optional |

### 5.2 Course Entity

| Field | Data Type | Constraints |
|---|---|---|
| Id | UUID | Primary Key |
| Name | VARCHAR(200) | Required |
| Description | TEXT | Optional |
| CreatedAt | TIMESTAMPTZ | Required |
| UpdatedAt | TIMESTAMPTZ | Optional |

### 5.3 Enrollment Entity

| Field | Data Type | Constraints |
|---|---|---|
| Id | UUID | Primary Key |
| StudentId | UUID | Foreign Key |
| CourseId | UUID | Foreign Key |
| EnrolledAt | TIMESTAMPTZ | Required |

**Database constraints:**

- StudentId shall reference an existing student.
- CourseId shall reference an existing course.
- The combination of StudentId and CourseId shall be unique.
- Appropriate indexes shall be created for frequently queried foreign keys.

### 5.4 Entity Relationships

The system shall implement the following relationships:

- Student has a many-to-many relationship with Course.
- Course has a many-to-many relationship with Student.
- Enrollment acts as the explicit junction entity.

## 6. API Requirements

The API shall follow REST conventions and use appropriate HTTP methods and status codes.

### 6.1 Authentication Endpoints

Authentication and token issuance are handled by the configured OAuth 2.0 authorization server. The API itself validates access tokens.

### 6.2 Student Endpoints

| Method | Endpoint | Description |
|---|---|---|
| GET | /api/students | Retrieve all students |
| GET | /api/students/{id} | Retrieve student by ID |
| POST | /api/students | Create student |
| PUT | /api/students/{id} | Update student |
| DELETE | /api/students/{id} | Delete student |
| GET | /api/students/{id}/courses | Retrieve student's courses |

### 6.3 Course Endpoints

| Method | Endpoint | Description |
|---|---|---|
| GET | /api/courses | Retrieve all courses |
| GET | /api/courses/{id} | Retrieve course by ID |
| POST | /api/courses | Create course |
| PUT | /api/courses/{id} | Update course |
| DELETE | /api/courses/{id} | Delete course |
| GET | /api/courses/{id}/students | Retrieve enrolled students and their other courses |

### 6.4 Enrollment Endpoints

| Method | Endpoint | Description |
|---|---|---|
| POST | /api/students/{studentId}/courses/{courseId} | Enroll student |
| DELETE | /api/students/{studentId}/courses/{courseId} | Remove enrollment |

### 6.5 HTTP Status Codes

The API shall use appropriate HTTP response codes:

| Status | Meaning |
|---|---|
| 200 | OK |
| 201 | Created |
| 204 | No Content |
| 400 | Bad Request |
| 401 | Unauthorized |
| 403 | Forbidden |
| 404 | Not Found |
| 409 | Conflict |
| 500 | Internal Server Error |

## 7. Non-Functional Requirements

### 7.1 Security

- All protected endpoints must require valid authentication.
- Authorization must be enforced independently of frontend validation.
- Passwords, if managed by an identity provider, must be securely hashed using an appropriate password-hashing mechanism.
- JWT signing keys and database credentials must not be hardcoded.
- Sensitive configuration must be stored securely.
- The API must use HTTPS in deployed environments.
- Input validation and protection against common API vulnerabilities must be implemented.
- Database access shall use parameterized queries through EF Core.

### 7.2 Performance

- Database queries should be optimized.
- The API should avoid N+1 query problems.
- Related entities should be loaded efficiently.
- List endpoints should support pagination.
- Database indexes should be applied where appropriate.
- The API should avoid retrieving unnecessary database columns or related entities.

### 7.3 Maintainability

- Follow SOLID principles.
- Use dependency injection.
- Maintain separation of concerns.
- Keep business logic outside controllers.
- Use DTOs for API request and response contracts.
- Use consistent naming conventions.
- Avoid unnecessary abstractions and overengineering.

### 7.4 Reliability and Data Integrity

- Database operations must maintain referential integrity.
- Enrollment operations must be protected against duplicate records.
- Related database changes must be performed transactionally when necessary.
- Exceptions must be handled centrally.
- Error responses should be consistent and must not expose sensitive internal details.

### 7.5 Documentation

- Provide Swagger/OpenAPI documentation.
- Document authentication requirements.
- Document API endpoints and request/response examples.
- Provide database setup and migration instructions.
- Provide application configuration and execution instructions.

## 8. Business Rules

| ID | Rule |
|---|---|
| BR-01 | Every student must have a unique email address. |
| BR-02 | A student can enroll in multiple courses. |
| BR-03 | A course can have multiple enrolled students. |
| BR-04 | A student cannot enroll in the same course more than once. |
| BR-05 | Enrollment requires an existing student and course. |
| BR-06 | Removing an enrollment must not delete the student or course. |
| BR-07 | Deleting a student or course must not leave orphaned enrollment records. |
| BR-08 | Only users with the appropriate permissions may perform protected operations. |
| BR-09 | Invalid or expired JWT access tokens must not grant access. |
| BR-10 | A course's student listing must include each student's other enrolled courses. |

## 9. Assumptions and Scope Decisions

The original assessment does not specify every implementation detail. The following assumptions will be used:

1. **Student information:** A student consists of an ID, first name, last name, email, and audit timestamps.
2. **Course information:** A course consists of an ID, name, optional description, and audit timestamps.
3. **Unique email:** Email addresses are unique across students, using case-insensitive comparison.
4. **Enrollment:** The system uses an explicit Enrollment entity to represent the many-to-many relationship.
5. **Duplicate enrollment:** Attempting to enroll a student in an existing course enrollment returns HTTP 409 Conflict.
6. **Deletion:** Student and course deletion will be supported. Associated enrollment records will be deleted transactionally to maintain referential integrity. This assessment does not require enrollment history.
7. **Course names:** Course names do not need to be globally unique unless a future business requirement specifies otherwise.
8. **Pagination:** List endpoints will support pagination with reasonable default and maximum page sizes.
9. **Authentication provider:** A trusted OAuth 2.0 / OpenID Connect provider will issue JWT access tokens. Authorization server implementation and user registration are outside the initial API scope.
10. **Permissions:** The API will consume permission claims from validated access tokens and enforce them using authorization policies.
11. **Authorization roles:** Roles may be used by the identity provider to manage permission assignments, but the API will enforce granular permissions.
12. **Student and course ownership:** The initial implementation will not introduce ownership-based access restrictions.
13. **Enrollment capacity:** No course capacity or enrollment limits are required in the initial scope.
14. **Soft deletion:** Soft deletion is not required for the initial implementation.
15. **API versioning:** Versioning is not mandatory for the initial assessment.

## 10. Acceptance Criteria

The implementation will be considered successful when the following conditions are met.

### Student Management
- [ ] Create a student successfully.
- [ ] Retrieve all students.
- [ ] Retrieve a student by ID.
- [ ] Update an existing student.
- [ ] Delete an existing student.
- [ ] Reject duplicate student email addresses.
- [ ] Return appropriate errors for invalid or missing students.

### Course Management
- [ ] Create a course successfully.
- [ ] Retrieve all courses.
- [ ] Retrieve a course by ID.
- [ ] Update an existing course.
- [ ] Delete an existing course.
- [ ] Return appropriate errors for invalid or missing courses.

### Enrollment Management
- [ ] Enroll a student in a course.
- [ ] Enroll the same student in multiple courses.
- [ ] Allow multiple students to enroll in the same course.
- [ ] Prevent duplicate enrollments.
- [ ] Retrieve all courses associated with a student.
- [ ] Retrieve all students enrolled in a course.
- [ ] Include each student's other enrolled courses in the course student listing.
- [ ] Remove a student's enrollment without deleting the student or course.

### Authentication and Authorization
- [ ] Validate correctly signed JWT access tokens.
- [ ] Reject expired and invalid tokens.
- [ ] Reject requests without authentication.
- [ ] Enforce individual permissions on protected endpoints.
- [ ] Return 403 when a user lacks the required permission.
- [ ] Allow authorized users to perform permitted operations.

### Quality and Documentation
- [ ] Apply EF Core migrations successfully.
- [ ] Maintain database referential integrity.
- [ ] Provide unit tests for business logic.
- [ ] Provide integration tests for API endpoints.
- [ ] Test unauthorized and forbidden requests.
- [ ] Provide Swagger/OpenAPI documentation.
- [ ] Provide a README with setup and execution instructions.
- [ ] Document AI-assisted development decisions.

## 11. Out of Scope

The following features are not required for the initial assessment:

- Student self-registration.
- Course registration approval workflows.
- Payment processing.
- Course scheduling and timetables.
- Attendance management.
- Grades and examinations.
- Notifications and emails.
- Frontend application.
- Multi-tenancy.
- Advanced reporting and analytics.
- Enrollment capacity management.

These features may be considered in future versions.

## 12. Definition of Done

The assessment is considered complete when:

1. All mandatory functional requirements are implemented.
2. Authentication and permission-based authorization are working.
3. PostgreSQL integration and EF Core migrations are functional.
4. Automated tests cover the critical business scenarios.
5. API responses follow consistent REST conventions.
6. Swagger documentation is available.
7. The project can be configured and executed using the README instructions.
8. Assumptions and architectural decisions are documented.
9. AI usage and human verification activities are documented.

---

**End of Requirements Specification**
