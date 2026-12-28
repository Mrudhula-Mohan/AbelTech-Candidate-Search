import requests
import time
import getpass
import statistics
from concurrent.futures import ThreadPoolExecutor, as_completed

BASE_URL = "http://localhost:5257/api"

print("Candidate Search API - Performance Benchmark")
print("-" * 50)

email = input("Enter Tenant 1 email: ")
password = getpass.getpass("Enter password: ")

# Login
login_response = requests.post(
    f"{BASE_URL}/auth/login",
    json={
        "email": email,
        "password": password
    },
    timeout=15
)

if login_response.status_code != 200:
    print("Login failed:", login_response.status_code)
    print(login_response.text)
    raise SystemExit(1)

token = login_response.json()["token"]

headers = {
    "Authorization": f"Bearer {token}"
}

print("\nLogin successful.")
print("Starting warm-up requests...")

params = {
    "page": 1,
    "pageSize": 100,
    "location": "Palakkad",
    "gender": "Female",
    "education": "B.Tech Computer Science",
    "sortBy": "createdAt",
    "sortOrder": "desc"
}

# Warm-up
for i in range(5):
    response = requests.get(
        f"{BASE_URL}/candidates/search",
        headers=headers,
        params=params,
        timeout=30
    )

    if response.status_code != 200:
        print("Warm-up failed:", response.status_code)
        print(response.text)
        raise SystemExit(1)

print("Warm-up completed.")

# Benchmark settings
TOTAL_REQUESTS = 100
WORKERS = 5

latencies = []
errors = []
successful_requests = 0

def make_request():
    start = time.perf_counter()

    try:
        response = requests.get(
            f"{BASE_URL}/candidates/search",
            headers=headers,
            params=params,
            timeout=30
        )

        elapsed = time.perf_counter() - start

        if response.status_code == 200:
            return elapsed, None

        return elapsed, f"HTTP {response.status_code}"

    except requests.RequestException as error:
        elapsed = time.perf_counter() - start
        return elapsed, str(error)


print("\nRunning benchmark...")
overall_start = time.perf_counter()

with ThreadPoolExecutor(max_workers=WORKERS) as executor:
    futures = [
        executor.submit(make_request)
        for _ in range(TOTAL_REQUESTS)
    ]

    for future in as_completed(futures):
        latency, error = future.result()
        latencies.append(latency)

        if error:
            errors.append(error)
        else:
            successful_requests += 1

total_time = time.perf_counter() - overall_start

# Results
latencies_ms = [value * 1000 for value in latencies]

print("\n" + "=" * 50)
print("PERFORMANCE TEST RESULTS")
print("=" * 50)

print(f"Total requests       : {TOTAL_REQUESTS}")
print(f"Successful requests  : {successful_requests}")
print(f"Failed requests      : {len(errors)}")
print(f"Concurrent workers   : {WORKERS}")
print(f"Total test duration  : {total_time:.2f} seconds")

print(f"Average latency      : {statistics.mean(latencies_ms):.2f} ms")
print(f"Median latency       : {statistics.median(latencies_ms):.2f} ms")
print(f"P95 latency          : {statistics.quantiles(latencies_ms, n=100)[94]:.2f} ms")

print(f"Requests per second  : {TOTAL_REQUESTS / total_time:.2f}")
print(f"Error rate           : {len(errors) / TOTAL_REQUESTS * 100:.2f}%")

if errors:
    print("\nFirst few errors:")
    for error in errors[:5]:
        print(error)

print("\nBenchmark completed.")