# TalentScope
### Multi-Tenant Candidate Search & Recruitment Platform

TalentScope is a candidate search and recruitment management application developed as part of the AbelTech Software Engineering Assessment.

Built using ASP.NET Core Web API, React, TypeScript and PostgreSQL, the application provides secure authentication, tenant-isolated candidate records, advanced search filters, pagination, sorting and database-level performance optimisation.

## 1. Features

### Authentication and Security
- User registration with input validation.
- Secure password hashing using ASP.NET Core password hashing.
- JWT-based authentication.
- Protected API endpoints using JWT Bearer authentication.
- Token expiry validation.
- Automatic update of candidate last login time.
- Tenant assignment through invitation codes.
- Generic authentication error responses.

### Candidate Search
- Search candidates using multiple filters:
  - Minimum and maximum age.
  - Gender.
  - Location.
  - Education (multiple selections).
  - Account creation date range.
  - Last login date range.
- Database-level pagination.
- Sorting by creation date, last login date and age.
- Case-insensitive gender and location filtering.
- Automatically excludes the currently authenticated user's own candidate profile from search results.

### Multi-Tenancy
- Supports multiple independent tenants.
- Candidate records are associated with a tenant.
- Tenant identity is derived from authenticated users' JWT claims.
- Candidate search is restricted to the authenticated user's tenant.
- Invitation codes are stored as SHA-256 hashes rather than plain text.
- Prevents users from overriding their tenant identity through client-supplied query parameters.
- Excludes the authenticated user's own candidate record from search results.

### Performance Optimisation
- Database-level filtering, counting and pagination.
- Entity Framework Core query optimisation.
- PostgreSQL indexes for frequently used search operations.
- PostgreSQL GIN trigram index for location substring searches.
- Performance benchmarking with concurrent API requests.

## 2. Technology Stack

| Component | Technology |
|---|---|
| Backend | ASP.NET Core Web API (.NET 10) |
| Frontend | React + TypeScript |
| Database | PostgreSQL 18 |
| ORM | Entity Framework Core 10 |
| Authentication | JWT Bearer |
| Password Hashing | ASP.NET Core PasswordHasher |
| HTTP Client | Axios |
| Performance Testing | Python, Requests |
| Version Control | Git and GitHub |

## 3. Project Structure

```text
AbelTech-Candidate-Search/
│
├── backend/
│   └── CandidateSearch.Api/
│       ├── Controllers/
│       ├── Data/
│       ├── DTOs/
│       ├── Models/
│       ├── Migrations/
│       ├── Program.cs
│       └── appsettings.json
│
├── frontend/
│   ├── src/
│   │   ├── api/
│   │   ├── components/
│   │   ├── App.tsx
│   │   └── ...
│   └── package.json
│
├── benchmarks/
│   ├── benchmark_search.py
│   ├── test_concurrent_imports.py
│   ├── benchmark_during_imports.py
│   └── performance-results.md
|
└── README.md
```

## 4. Prerequisites

Install the following before running the application:

- .NET 10 SDK
- Node.js and npm
- PostgreSQL
- Python 3
- Git

## 5. Backend Setup

### Step 1: Configure the database

Create a PostgreSQL database named:

```sql
CREATE DATABASE abeltech_candidate_search;
```

Navigate to the backend project:

```powershell
cd backend/CandidateSearch.Api
```

Configure the database connection using .NET User Secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=abeltech_candidate_search;Username=postgres;Password=<your-password>"
```

Configure JWT settings:

```powershell
dotnet user-secrets set "Jwt:Key" "<your-strong-secret-key>"
dotnet user-secrets set "Jwt:Issuer" "AbelTechCandidateSearch"
dotnet user-secrets set "Jwt:Audience" "AbelTechCandidateSearchUsers"
dotnet user-secrets set "Jwt:ExpiryMinutes" "60"
```

Use your own database password and a securely generated JWT signing key. Do not commit secrets to GitHub.

### Step 2: Apply database migrations

From the backend project directory, run:

```powershell
dotnet ef database update
```

This creates the required database schema and applies the migrations, including the PostgreSQL trigram extension and location search index.

### Step 3: Run the backend

```powershell
dotnet run
```

Backend API base URL:

`http://localhost:5257/api`

## 6. Frontend Setup

Open another terminal and navigate to the frontend directory:

```powershell
cd frontend
```

Install dependencies:

```powershell
npm.cmd install
```

Start the development server:

```powershell
npm.cmd run dev
```

Open the application in your browser:

`http://localhost:5173`

## 7. API Endpoints

| Method | Endpoint | Description | Authentication |
|---|---|---|---|
| POST | `/api/auth/register` | Register a new user and candidate | No |
| POST | `/api/auth/login` | Authenticate user and generate JWT | No |
| GET | `/api/candidates/search` | Search candidates with filters | Yes |
| POST | `/api/candidateimports` | Import candidates for the authenticated tenant | Yes |

### Registration

The registration endpoint validates user details, checks for duplicate email addresses, validates the tenant invitation code and securely hashes the password.

The tenant is assigned based on the invitation code rather than a client-supplied tenant ID.

### Login

The login endpoint validates the credentials, updates the candidate's last login timestamp and returns a JWT.

Invalid credentials return a generic authentication error.

### Candidate Search

The candidate search endpoint supports filtering, pagination and sorting.

Example:

`GET /api/candidates/search?page=1&pageSize=10&gender=Female&location=Palakkad&sortBy=createdAt&sortOrder=desc`

The endpoint requires a valid JWT

The authenticated user's tenant ID is extracted from the token, ensuring that candidate searches remain tenant-specific.

## 8. Multi-Tenant Architecture

The application uses tenant-based data isolation.

Each user belongs to a tenant, and each candidate record is associated with a tenant ID.

The tenant ID is included as a claim in the JWT during authentication.

For protected candidate operations:

1. The user authenticates and receives a JWT.
2. The API validates the JWT.
3. The tenant ID is extracted from the authenticated user's claims.
4. Database queries are restricted to that tenant.
5. Records belonging to other tenants are not returned.

Invitation codes are securely hashed using SHA-256 before being stored in the database.

Tenant invitation codes are provisioned separately and should not be exposed in the source repository.

## 9. Test Data and Tenant Setup

The application uses tenant invitation codes during registration.

To register a user:

1. Obtain the invitation code provisioned for the intended tenant.
2. Send a registration request to `/api/auth/register`.
3. Provide the required user details and invitation code.
4. The backend validates the invitation code and assigns the corresponding tenant ID.
5. Log in using `/api/auth/login` to obtain a JWT.

For multi-tenancy verification:

- Register users under at least two different tenants.
- Authenticate using each tenant's credentials.
- Search for candidates using the respective JWT.
- Verify that each tenant receives only its own candidates.
- Attempt to override the tenant ID using a query parameter and verify that the authenticated tenant remains unchanged.
- Verify that the authenticated user's own candidate profile is excluded from search results.

The large synthetic performance dataset was generated directly in PostgreSQL. Refer to `benchmarks/performance-results.md` for dataset and benchmark details.

## 10. Performance Testing

Performance testing was conducted using a Python benchmarking script that sends concurrent requests to the candidate search API.



### Test Configuration

- Dataset: Approximately 1 million candidate records.

- Requests per benchmark run: 100.

- Concurrent workers: 5.

- Warm-up requests: 5.

- Page size: 100.

- Metrics:

  - Average latency
  - Median latency
  - 95th percentile latency (P95)
  - Requests per second (RPS)
  - Error rate

### Running the Benchmark

Ensure that the backend is running.

From the repository root:
```powershell
python -m pip install requests
python benchmarks/benchmark_search.py
```
The script prompts for login credentials and obtains a JWT before sending benchmark requests.

Detailed benchmark results, hardware specifications and optimisation comparisons are available in:

benchmarks/performance-results.md

### Search Performance During Concurrent Imports

A separate benchmark script, `benchmark_during_imports.py`, was used to evaluate candidate search performance while two tenants simultaneously imported candidate records.

The test involved:
- Two tenants importing 100 candidate records each.
- Concurrent execution of both import operations.
- 100 candidate search requests using 5 concurrent workers.
- Search requests executed while the imports were in progress.

**Results from one local test run:**

| Metric | Result |
|---|---:|
| Total imported records | 200 |
| Successful imports | 2/2 |
| Search requests | 100 |
| Successful search requests | 100 |
| Average search latency | 332.85 ms |
| Median search latency | 293.68 ms |
| P95 latency | 711.61 ms |
| Throughput | 14.31 RPS |
| Search error rate | 0% |

Both tenants successfully imported their records. The search API also completed all requests without errors during the concurrent imports.

The results demonstrate the application's behaviour under this test workload. Performance may vary depending on the hardware and database load.

### Database Optimisation

The application uses PostgreSQL indexes to improve candidate retrieval.

A GIN trigram index was introduced for location substring searches:
```sql
CREATE EXTENSION IF NOT EXISTS pg_trgm;

CREATE INDEX IF NOT EXISTS ix_candidates_location_trgm
ON public."Candidates"
USING GIN ("Location" gin_trgm_ops);
```
The migration for this index is included in the repository so that it can be reproduced when setting up the database.

## 11. Testing and Verification

The following areas were tested during development:

1. User registration and login.
2. Password hashing and authentication.
3. JWT-protected API access.
4. Unauthorized access handling.
5. Candidate filtering and sorting.
6. Database-level pagination and result counts.
7. Multiple tenant registration and login.
8. Tenant-specific candidate search.
9. Candidate self-exclusion for authenticated users.
10. Tenant isolation by attempting to override the tenant ID through query parameters.
11. Performance benchmarking with approximately one million records.
12. Concurrent candidate imports by two different tenants.
13. Tenant data isolation after concurrent imports.
14. Candidate search performance during simultaneous imports.

### Performance Summary

The application was tested with approximately 1 million candidate records.

| Metric | Result |
|---|---:|
| Average latency | 424.11 ms |
| Average P95 latency | 942.43 ms |
| Average throughput | 11.89 RPS |
| Error rate | 0% |

Results represent the average of three benchmark runs after index optimisation.
See `benchmarks/performance-results.md` for detailed results.

## 12. Limitations and Future Improvements

- Performance testing was conducted on a local development machine with approximately one million candidate records. Testing with 10 million records remains future work due to local system resource constraints.
- Insertion duration and throughput were measured for the concurrent 200-record import test. Insertion performance for the original one-million-record dataset generation was not recorded.
- Concurrent imports and candidate search during simultaneous imports were tested with two tenants. Further large-scale load testing is required.
- Tenant provisioning currently relies on separately managed invitation codes.
- Further optimisation can be explored for complex combinations of search filters and exact count queries.
- Automated integration and load-testing coverage can be expanded.
- Additional administrative features, such as tenant management and enhanced candidate import management, can be introduced.

## 13. AI Tool Usage Disclosure

AI tools were used as development assistance during the project for understanding unfamiliar technologies, exploring implementation approaches, debugging, and improving documentation.

The implementation, integration and testing process involved reviewing the generated suggestions, adapting them to the application and verifying functionality through local development and API testing.

## 14. Project Information

Application: TalentScope
Category: Multi-Tenant Recruitment Management Platform
Assessment: AbelTech Software Engineering Assessment
Repository: AbelTech-Candidate-Search