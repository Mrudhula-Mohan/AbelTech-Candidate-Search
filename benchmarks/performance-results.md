# Performance Benchmark Results

## Test Environment

- Database: PostgreSQL 18.7
- Backend: ASP.NET Core .NET 10
- Dataset: 100,004 candidates (Tenant 1)
- Concurrent workers: 5
- Total requests: 100

## 100K Records – Unfiltered Search

### Results

| Metric | Result |
|---|---:|
| Successful Requests | 100 |
| Failed Requests | 0 |
| Average Latency | 32.24 ms |
| Median Latency | 23.77 ms |
| P95 Latency | 88.35 ms |
| Throughput | 148.71 requests/second |
| Error Rate | 0% |

### Observation

The Candidate Search API successfully processed 100 benchmark requests using 5 concurrent workers with a dataset of 100,004 candidates for Tenant 1.

All requests completed successfully with an average latency of 32.24 ms and a P95 latency of 88.35 ms.

---

## 100K Records – Filtered Search

### Test Configuration

- Dataset: 100,004 candidates (Tenant 1)
- Concurrent workers: 5
- Total requests: 100
- Filters:
  - Location: Palakkad
  - Gender: Female
  - Education: B.Tech Computer Science

### Results

| Metric | Result |
|---|---:|
| Successful Requests | 100 |
| Failed Requests | 0 |
| Average Latency | 167.77 ms |
| Median Latency | 177.48 ms |
| P95 Latency | 215.50 ms |
| Throughput | 29.08 requests/second |
| Error Rate | 0% |

### Observation

The filtered search completed all 100 requests successfully. Its average latency was higher than the unfiltered search, indicating additional query-processing overhead.

---

## 100K Records – Filtered Search After Optimisation

### Changes

- Replaced `ToLower()` comparisons with PostgreSQL `ILike()`.
- Retained case-insensitive substring matching for Location.
- Preserved existing filters and tenant isolation.

### Results

| Metric | Before | After |
|---|---:|---:|
| Average Latency | 167.77 ms | 73.64 ms |
| Median Latency | 177.48 ms | 64.82 ms |
| P95 Latency | 215.50 ms | 114.67 ms |
| Throughput | 29.08 RPS | 65.88 RPS |
| Error Rate | 0% | 0% |

### Observation

The updated filtering implementation showed improved performance in the local benchmark.

Average latency decreased by approximately 56.1%, while throughput increased by approximately 126.5%.

All 100 requests completed successfully.

---

## 1 Million Records – Performance Benchmark

### Test Configuration

- Tenant 1: 1,000,004 candidates.
- Tenant 2: 1 candidate.
- Total database records: 1,000,005.
- Concurrent workers: 5.
- Requests per run: 100.
- Warm-up requests: 5.
- Page size: 100.
- Filters: Location, gender and education.
- Sorting: Created date, descending.
- Optimisation: PostgreSQL `pg_trgm` extension and GIN index on the Location column.

### Benchmark Results

| Metric | Run 1 | Run 2 | Run 3 | Average |
|---|---:|---:|---:|---:|
| Average latency | 442.18 ms | 338.83 ms | 491.32 ms | 424.11 ms |
| Median latency | 400.28 ms | 313.92 ms | 408.86 ms | 374.35 ms |
| P95 latency | 1021.30 ms | 669.15 ms | 1136.85 ms | 942.43 ms |
| Requests/second | 11.22 | 14.42 | 10.04 | 11.89 |
| Error rate | 0% | 0% | 0% | 0% |

### Before and After Index Optimisation

Before adding the trigram index:
- Average latency: 453.58 ms
- P95 latency: 958.51 ms
- Throughput: 10.14 requests/second

After adding the index, the average results across three runs were:
- Average latency: 424.11 ms
- P95 latency: 942.43 ms
- Throughput: 11.89 requests/second

The average latency decreased by approximately 6.5%. Results varied between runs, so the improvement should be considered modest.

The PostgreSQL execution plan showed that the trigram index was used for location filtering. However, the exact count query remained a significant contributor to query execution time.

### Test Environment

| Component | Specification |
|---|---|
| Processor | 13th Gen Intel Core i5-13420H |
| RAM | 16 GB |
| Operating System | Windows 11 Home Single Language |
| Windows Version | 10.0.26300 |
| Architecture | 64-bit |
| .NET SDK | 10.0.405 |
| PostgreSQL | 18.7 |
| PostgreSQL Architecture | x86_64, 64-bit |
| Python | 3.13.5 |
| Python Requests | 2.32.4 |

## Benchmark Methodology

- The backend API was tested locally using a Python benchmark script.
- Five warm-up requests were executed before each benchmark run.
- Each benchmark run consisted of 100 HTTP requests.
- Five concurrent workers were used to simulate concurrent requests.
- Authentication was performed using JWT.
- The benchmark recorded average latency, median latency,
  P95 latency, throughput and error rate.
- Three benchmark runs were conducted for the 1-million-record test.
- Results represent local development environment performance
  and may differ under production workloads.

## Dataset Generation

The performance dataset was generated directly in PostgreSQL
using SQL and PostgreSQL's `generate_series()` function.

- Initial dataset: 100,000 synthetic candidate records.
- Additional dataset: 900,000 synthetic candidate records.
- Total Tenant 1 dataset during the 1-million-record benchmark:
  1,000,004 records, including the original test candidates.
- Tenant 2 contained one candidate during the benchmark.

Synthetic records were used to evaluate database query performance
without relying on real candidate information.

## Insertion Performance

The large synthetic dataset was inserted directly into PostgreSQL
using batch SQL operations.

The insertion duration and records-per-second rate were not
captured during dataset generation. Therefore, insertion throughput
has not been included in the benchmark results.

### Conclusion

The application successfully handled 1 million candidate records. All three post-optimisation benchmark runs completed 100 requests with zero failures.

The results demonstrate successful large-dataset testing while identifying the exact count query as an area for further optimisation.

## Concurrent Multi-Tenant Import and Isolation Test

### Objective
Verify that candidate records imported for different tenants remain isolated and that each tenant can access only its own records through the candidate search API.

### Test Setup
- Two authenticated tenants were used: Tenant 1 and Tenant 2.
- 100 candidate records were imported for each tenant.
- Candidate names used unique prefixes:
  - Tenant 1: `TenantOne Concurrent Candidate 1–100`
  - Tenant 2: `TenantTwo Concurrent Candidate 1–100`

### Results

| Test | Tenant ID | Imported Records | Search Result Count | Result |
|---|---:|---:|---:|---|
| Tenant 1 search | 1 | 100 | 200,190 | Passed |
| Tenant 2 search | 2 | 100 | 100 | Passed |

| Metric | Result |
|---|---:|
| Tenant 1 import duration | 0.072 seconds |
| Tenant 2 import duration | 0.120 seconds |
| Total elapsed time | 0.124 seconds |
| Total records imported | 200 |
| Overall insertion rate | 1,617.26 candidates/second |
| Import requests executed | 2 simultaneous requests |
| Errors | 0 |

### Isolation Verification
- Tenant 1's search returned its own imported candidate records.
- Tenant 2's search returned its own 100 imported candidate records.
- Tenant 1's imported candidate names were not present in Tenant 2's search results.
- Tenant-specific filtering is derived from the authenticated user's JWT claims rather than a client-supplied tenant ID.

**Conclusion:** The search API maintained tenant-level data isolation for the tested imported records.

**Note:** Both tenant import requests were launched concurrently using Python's ThreadPoolExecutor. Both completed successfully, importing 100 records per tenant. The test demonstrated concurrent imports and successful tenant-specific data isolation. These measurements represent one local test run and may vary across environments.

## Search Performance During Concurrent Imports

### Objective
Evaluate candidate search API performance while two tenants simultaneously import candidate records.

### Test Configuration
- Tenant count: 2
- Records imported per tenant: 100
- Total imported records: 200
- Search requests: 100
- Concurrent search workers: 5
- Search filters: Location, gender and education
- Pagination: Page 1, page size 100

### Concurrent Import Results

| Metric | Tenant 1 | Tenant 2 |
|---|---:|---:|
| Records imported | 100 | 100 |
| Import duration | 0.209 seconds | 0.263 seconds |
| Status | Success | Success |

### Search Performance Results

| Metric | Result |
|---|---:|
| Total requests | 100 |
| Successful requests | 100 |
| Failed requests | 0 |
| Average latency | 332.85 ms |
| Median latency | 293.68 ms |
| P95 latency | 711.61 ms |
| Requests per second | 14.31 |
| Error rate | 0% |
| Benchmark duration | 6.987 seconds |

### Conclusion
The candidate search API successfully handled 100 search requests while two tenants concurrently imported 200 candidate records. All imports and search requests completed successfully without errors or timeouts.

These results represent one benchmark run on the local development environment. Performance may vary depending on hardware, database size and system load.

## Benchmark Environment

The performance tests were conducted on the following local development environment:

| Component | Specification |
|---|---|
| Processor | 13th Gen Intel Core i5-13420H |
| RAM | 15.71 GB |
| Operating System | Microsoft Windows 11 Home Single Language |
| Storage Capacity | 261.25 GB |
| Available Storage During Inspection | 20.68 GB |
| File System | NTFS |
| .NET SDK | 10.0.405 |
| PostgreSQL | 18.7 (64-bit, x86_64) |

All benchmark measurements were collected using a local PostgreSQL database and locally hosted backend API. Results may vary depending on hardware, database size and system load.