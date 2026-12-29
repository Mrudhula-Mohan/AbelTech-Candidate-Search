
import requests
import time
import getpass
from datetime import datetime
from concurrent.futures import ThreadPoolExecutor

BASE_URL = "http://localhost:5257/api"

# Test configuration
BATCH_SIZE = 100
TENANT_COUNT = 2
TEST_RUN_ID = datetime.now().strftime("%Y%m%d_%H%M%S")
print("TalentScope - Concurrent Tenant Import Test")
print("-" * 50)

# Get credentials securely
tenant1_email = input("Enter Tenant 1 email: ")
tenant1_password = getpass.getpass("Enter Tenant 1 password: ")

tenant2_email = input("Enter Tenant 2 email: ")
tenant2_password = getpass.getpass("Enter Tenant 2 password: ")


def login(email, password):
    response = requests.post(
        f"{BASE_URL}/auth/login",
        json={
            "email": email,
            "password": password
        },
        timeout=15
    )

    if response.status_code != 200:
        raise RuntimeError(
            f"Login failed: HTTP {response.status_code} - {response.text}"
        )

    return response.json()["token"]


print("\nLogging in both tenants...")

try:
    tenant1_token = login(tenant1_email, tenant1_password)
    tenant2_token = login(tenant2_email, tenant2_password)
except Exception as error:
    print("Authentication error:", error)
    raise SystemExit(1)

print("Both tenants authenticated successfully.")


def generate_candidates(tenant_name):
    candidates = []

    for i in range(1, BATCH_SIZE + 1):
        candidates.append({
            "fullName": f"{tenant_name} {TEST_RUN_ID} Candidate {i}",
            "dateOfBirth": "2002-05-15",
            "gender": "Female" if i % 2 == 0 else "Male",
            "location": "Palakkad",
            "education": "B.Tech Computer Science"
        })

    return candidates


tenant1_data = generate_candidates("TenantOne")
tenant2_data = generate_candidates("TenantTwo")


def import_candidates(tenant_name, token, candidates):
    headers = {
        "Authorization": f"Bearer {token}"
    }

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
        duration = time.perf_counter() - start

        return {
            "tenant": tenant_name,
            "success": False,
            "duration": duration,
            "imported": 0,
            "error": str(error)
        }


print(f"\nBatch size per tenant: {BATCH_SIZE}")
print(f"Total candidates: {BATCH_SIZE * TENANT_COUNT}")
print("\nStarting simultaneous imports...")

overall_start = time.perf_counter()

with ThreadPoolExecutor(max_workers=2) as executor:
    future1 = executor.submit(
        import_candidates,
        "Tenant 1",
        tenant1_token,
        tenant1_data
    )

    future2 = executor.submit(
        import_candidates,
        "Tenant 2",
        tenant2_token,
        tenant2_data
    )

    results = [future1.result(), future2.result()]

total_duration = time.perf_counter() - overall_start

# Display results
print("\n" + "=" * 55)
print("CONCURRENT IMPORT TEST RESULTS")
print("=" * 55)

total_imported = 0
successful_tenants = 0

for result in results:
    print(f"\n{result['tenant']}")
    print(f"Status          : {'SUCCESS' if result['success'] else 'FAILED'}")
    print(f"Imported        : {result['imported']}")
    print(f"Duration        : {result['duration']:.3f} seconds")

    if result["success"]:
        successful_tenants += 1
        total_imported += result["imported"]
    else:
        print(f"Error           : {result['error']}")

print("\n" + "-" * 55)
print(f"Total imported       : {total_imported}")
print(f"Total duration       : {total_duration:.3f} seconds")

if total_duration > 0:
    print(f"Overall insertion rate: {total_imported / total_duration:.2f} candidates/sec")

print(f"Successful tenants   : {successful_tenants}/{TENANT_COUNT}")

if successful_tenants == TENANT_COUNT:
    print("\nBoth tenant imports completed successfully.")
else:
    print("\nOne or more tenant imports failed.")

print("\nTest completed.")
