import requests
import time
import getpass
import statistics
from datetime import datetime
from concurrent.futures import ThreadPoolExecutor, as_completed
from threading import Barrier

BASE_URL = "http://localhost:5257/api"

BATCH_SIZE = 100
TOTAL_REQUESTS = 100
WORKERS = 5
TEST_RUN_ID = datetime.now().strftime("%Y%m%d_%H%M%S")

print("TalentScope - Search Benchmark During Concurrent Imports")
print("-" * 60)

# Get credentials
tenant1_email = input("Enter Tenant 1 email: ")
tenant1_password = getpass.getpass("Enter Tenant 1 password: ")

tenant2_email = input("Enter Tenant 2 email: ")
tenant2_password = getpass.getpass("Enter Tenant 2 password: ")


def login(email, password):
    response = requests.post(
        f"{BASE_URL}/auth/login",
        json={"email": email, "password": password},
        timeout=15
    )

    if response.status_code != 200:
        raise RuntimeError(
            f"Login failed: HTTP {response.status_code}"
        )

    return response.json()["token"]


try:
    token1 = login(tenant1_email, tenant1_password)
    token2 = login(tenant2_email, tenant2_password)
except Exception as error:
    print("Authentication failed:", error)
    raise SystemExit(1)

print("\nBoth tenants authenticated successfully.")

headers1 = {"Authorization": f"Bearer {token1}"}
headers2 = {"Authorization": f"Bearer {token2}"}


def generate_candidates(tenant_name):
    return [
        {
            "fullName": (
                f"{tenant_name} {TEST_RUN_ID} Candidate {i}"
            ),
            "dateOfBirth": "2002-05-15",
            "gender": "Female" if i % 2 == 0 else "Male",
            "location": "Palakkad",
            "education": "B.Tech Computer Science"
        }
        for i in range(1, BATCH_SIZE + 1)
    ]


tenant1_data = generate_candidates("TenantOne")
tenant2_data = generate_candidates("TenantTwo")


# Search configuration
params = {
    "page": 1,
    "pageSize": 100,
    "location": "Palakkad",
    "gender": "Female",
    "education": "B.Tech Computer Science",
    "sortBy": "createdAt",
    "sortOrder": "desc"
}


# Warm-up before concurrent test
print("\nWarming up search API...")

for _ in range(5):
    response = requests.get(
        f"{BASE_URL}/candidates/search",
        headers=headers1,
        params=params,
        timeout=30
    )

    if response.status_code != 200:
        print("Warm-up failed:", response.status_code)
        raise SystemExit(1)

print("Warm-up completed.")


# All three operations wait here and start together
start_barrier = Barrier(3)


def import_candidates(tenant_name, headers, candidates):
    start_barrier.wait()

    start = time.perf_counter()

    try:
        response = requests.post(
            f"{BASE_URL}/candidateimports",
            headers=headers,
            json={"candidates": candidates},
            timeout=120
        )

        duration = time.perf_counter() - start

        if response.status_code == 200:
            return {
                "tenant": tenant_name,
                "success": True,
                "duration": duration,
                "imported": response.json().get("importedCount", 0),
                "error": None
            }

        return {
            "tenant": tenant_name,
            "success": False,
            "duration": duration,
            "imported": 0,
            "error": f"HTTP {response.status_code}: {response.text}"
        }

    except requests.RequestException as error:
        return {
            "tenant": tenant_name,
            "success": False,
            "duration": time.perf_counter() - start,
            "imported": 0,
            "error": str(error)
        }


def search_request():
    start = time.perf_counter()

    try:
        response = requests.get(
            f"{BASE_URL}/candidates/search",
            headers=headers1,
            params=params,
            timeout=30
        )

        elapsed = time.perf_counter() - start

        if response.status_code == 200:
            return elapsed, None

        return elapsed, f"HTTP {response.status_code}"

    except requests.RequestException as error:
        return time.perf_counter() - start, str(error)


def run_search_benchmark():
    start_barrier.wait()

    latencies = []
    errors = []

    overall_start = time.perf_counter()

    with ThreadPoolExecutor(max_workers=WORKERS) as executor:
        futures = [
            executor.submit(search_request)
            for _ in range(TOTAL_REQUESTS)
        ]

        for future in as_completed(futures):
            latency, error = future.result()
            latencies.append(latency)

            if error:
                errors.append(error)

    total_time = time.perf_counter() - overall_start

    return latencies, errors, total_time


print("\nStarting simultaneous operations...")
print("Two imports + search benchmark will run together.")

overall_start = time.perf_counter()

with ThreadPoolExecutor(max_workers=3) as executor:

    future1 = executor.submit(
        import_candidates,
        "Tenant 1",
        headers1,
        tenant1_data
    )

    future2 = executor.submit(
        import_candidates,
        "Tenant 2",
        headers2,
        tenant2_data
    )

    future_search = executor.submit(run_search_benchmark)

    import_results = [future1.result(), future2.result()]
    search_latencies, search_errors, search_duration = future_search.result()

overall_duration = time.perf_counter() - overall_start


# Display import results
print("\n" + "=" * 60)
print("CONCURRENT IMPORT RESULTS")
print("=" * 60)

total_imported = 0

for result in import_results:
    print(f"\n{result['tenant']}")
    print("Status:", "SUCCESS" if result["success"] else "FAILED")
    print("Imported:", result["imported"])
    print(f"Duration: {result['duration']:.3f} seconds")

    if result["error"]:
        print("Error:", result["error"])

    total_imported += result["imported"]


# Display search results
print("\n" + "=" * 60)
print("SEARCH PERFORMANCE DURING IMPORTS")
print("=" * 60)

successful = len(search_latencies) - len(search_errors)

print("Total search requests:", TOTAL_REQUESTS)
print("Successful requests:", successful)
print("Failed requests:", len(search_errors))
print("Concurrent search workers:", WORKERS)
print(f"Benchmark duration: {search_duration:.3f} seconds")

if search_latencies:
    latencies_ms = [x * 1000 for x in search_latencies]

    print(f"Average latency: {statistics.mean(latencies_ms):.2f} ms")
    print(f"Median latency: {statistics.median(latencies_ms):.2f} ms")

    if len(latencies_ms) >= 2:
        p95 = statistics.quantiles(
            latencies_ms, n=100
        )[94]
        print(f"P95 latency: {p95:.2f} ms")

    print(
        f"Requests per second: "
        f"{successful / search_duration:.2f}"
    )

print(f"Search error rate: {len(search_errors) / TOTAL_REQUESTS * 100:.2f}%")

if search_errors:
    print("\nSearch errors:")
    for error in search_errors[:5]:
        print(error)


# Summary
print("\n" + "=" * 60)
print("OVERALL SUMMARY")
print("=" * 60)

print("Total imported:", total_imported)
print(f"Overall elapsed time: {overall_duration:.3f} seconds")
print("Successful imports:", sum(r["success"] for r in import_results), "/ 2")

print("\nTest completed.")