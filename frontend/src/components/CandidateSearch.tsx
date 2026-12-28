import { useEffect, useState } from "react";
import api from "../api/axios";

interface Candidate {
  id: number;
  fullName: string;
  dateOfBirth: string;
  gender: string;
  location: string;
  education: string;
  createdAt: string;
  lastLoginAt: string | null;
}

interface CandidateSearchProps {
  onLogout: () => void;
}

interface SearchFilters {
  minAge: string;
  maxAge: string;
  gender: string;
  location: string;
  education: string;
  createdFrom: string;
  createdTo: string;
  lastLoginFrom: string;
  lastLoginTo: string;
}

const initialFilters: SearchFilters = {
  minAge: "",
  maxAge: "",
  gender: "",
  location: "",
  education: "",
  createdFrom: "",
  createdTo: "",
  lastLoginFrom: "",
  lastLoginTo: "",
};

function CandidateSearch({ onLogout }: CandidateSearchProps) {
  const [candidates, setCandidates] = useState<Candidate[]>([]);
  const [filters, setFilters] = useState<SearchFilters>(initialFilters);
  const [appliedFilters, setAppliedFilters] =
  useState<SearchFilters>(initialFilters);
 const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [page, setPage] = useState(1);
const [pageSize, setPageSize] = useState(10);
const [totalRecords, setTotalRecords] = useState(0);
const [totalPages, setTotalPages] = useState(0);
const [sortBy, setSortBy] = useState("createdAt");
const [sortOrder, setSortOrder] = useState("desc");

 useEffect(() => {
  let ignore = false;

  const loadCandidates = async () => {
    try {
      const params = {
        ...Object.fromEntries(
          Object.entries(appliedFilters).filter(
            ([, value]) => value !== ""
          )
        ),
        page,
        pageSize,
        sortBy,
        sortOrder,
      };

      const response = await api.get("/candidates/search", { params });

      if (!ignore) {
        setCandidates(response.data.candidates);
        setTotalRecords(response.data.pagination.totalRecords);
        setTotalPages(response.data.pagination.totalPages);
        setError("");
      }
    } catch {
      if (!ignore) {
        setError("Unable to load candidates. Please try again.");
      }
    } finally {
      if (!ignore) {
        setLoading(false);
      }
    }
  };

  loadCandidates();

  return () => {
    ignore = true;
  };
}, [page, pageSize, appliedFilters, sortBy, sortOrder]);

  const handleFilterChange = (
    field: keyof SearchFilters,
    value: string,
  ) => {
    setFilters((previous) => ({
      ...previous,
      [field]: value,
    }));
  };

 const handleSearch = (event: React.FormEvent<HTMLFormElement>) => {
  event.preventDefault();
  setLoading(true);
  setPage(1);
  setAppliedFilters({ ...filters });
};

 const handleReset = () => {
  setFilters(initialFilters);
  setLoading(true);
  setPage(1);
  setAppliedFilters(initialFilters);
};

  return (
    <div className="dashboard">
      <header className="dashboard-header">
        <div>
         <h1>TalentScope</h1>
<p>Candidate Search & Recruitment Platform</p>
        </div>

        <button onClick={onLogout}>Logout</button>
      </header>

      <main className="dashboard-content">
        <h2>Candidate Search</h2>
        <p>Find candidates using relevant search criteria.</p>

        <form className="filter-form" onSubmit={handleSearch}>
          <div className="filter-grid">
            <div className="filter-field">
              <label>Minimum Age</label>
              <input
                type="number"
                min="0"
                placeholder="Min age"
                value={filters.minAge}
                onChange={(e) =>
                  handleFilterChange("minAge", e.target.value)
                }
              />
            </div>

            <div className="filter-field">
              <label>Maximum Age</label>
              <input
                type="number"
                min="0"
                placeholder="Max age"
                value={filters.maxAge}
                onChange={(e) =>
                  handleFilterChange("maxAge", e.target.value)
                }
              />
            </div>

            <div className="filter-field">
              <label>Gender</label>
              <select
                value={filters.gender}
                onChange={(e) =>
                  handleFilterChange("gender", e.target.value)
                }
              >
                <option value="">All</option>
                <option value="Female">Female</option>
                <option value="Male">Male</option>
                <option value="Other">Other</option>
              </select>
            </div>

            <div className="filter-field">
              <label>Location</label>
              <input
                type="text"
                placeholder="Enter location"
                value={filters.location}
                onChange={(e) =>
                  handleFilterChange("location", e.target.value)
                }
              />
            </div>

            <div className="filter-group education-filter">
  <label>Education</label>

  {[
    "B.Tech Computer Science",
    "MBA",
    "M.Tech",
  ].map((course) => (
    <label key={course} className="checkbox-option">
      <input
        type="checkbox"
        checked={filters.education.split(",").includes(course)}
        onChange={(e) => {
          const selected = filters.education
            ? filters.education.split(",")
            : [];

          const updated = e.target.checked
            ? [...selected, course]
            : selected.filter((item) => item !== course);

          setFilters({
            ...filters,
            education: updated.join(","),
          });
        }}
      />
      {course}
    </label>
  ))}
</div>
            <div className="filter-field">
              <label>Created From</label>
              <input
                type="date"
                value={filters.createdFrom}
                onChange={(e) =>
                  handleFilterChange("createdFrom", e.target.value)
                }
              />
            </div>

            <div className="filter-field">
              <label>Created To</label>
              <input
                type="date"
                value={filters.createdTo}
                onChange={(e) =>
                  handleFilterChange("createdTo", e.target.value)
                }
              />
            </div>

            <div className="filter-field">
              <label>Last Login From</label>
              <input
                type="date"
                value={filters.lastLoginFrom}
                onChange={(e) =>
                  handleFilterChange("lastLoginFrom", e.target.value)
                }
              />
            </div>

            <div className="filter-field">
              <label>Last Login To</label>
              <input
                type="date"
                value={filters.lastLoginTo}
                onChange={(e) =>
                  handleFilterChange("lastLoginTo", e.target.value)
                }
              />
            </div>
          </div>

          <div className="filter-actions">
            <button type="submit" disabled={loading}>
              Search Candidates
            </button>

            <button type="button" onClick={handleReset}>
              Reset Filters
            </button>
          </div>
        </form>
        <div className="sorting-controls">
  <div>
    <label>Sort By</label>
    <select
      value={sortBy}
      onChange={(e) => {
        setSortBy(e.target.value);
        setPage(1);
      }}
    >
      <option value="createdAt">Created Date</option>
      <option value="lastLoginAt">Last Login</option>
      <option value="age">Age</option>
    </select>
  </div>

  <div>
    <label>Order</label>
    <select
      value={sortOrder}
      onChange={(e) => {
        setSortOrder(e.target.value);
        setPage(1);
      }}
    >
      <option value="desc">Descending</option>
      <option value="asc">Ascending</option>
    </select>
  </div>
</div>

        {loading && <p>Loading candidates...</p>}

        {error && <p className="error-message">{error}</p>}

        {!loading && !error && candidates.length === 0 && (
          <p>No candidates found.</p>
        )}
{!loading && candidates.length > 0 && (
  <>
    <div className="table-container">
      <table>
        <thead>
          <tr>
            <th>ID</th>
            <th>Full Name</th>
            <th>Date of Birth</th>
            <th>Gender</th>
            <th>Location</th>
            <th>Education</th>
            <th>Created At</th>
            <th>Last Login</th>
          </tr>
        </thead>

        <tbody>
          {candidates.map((candidate) => (
            <tr key={candidate.id}>
              <td>{candidate.id}</td>
              <td>{candidate.fullName}</td>
              <td>{candidate.dateOfBirth}</td>
              <td>{candidate.gender}</td>
              <td>{candidate.location}</td>
              <td>{candidate.education}</td>
              <td>
                {new Date(candidate.createdAt).toLocaleDateString()}
              </td>
              <td>
                {candidate.lastLoginAt
                  ? new Date(candidate.lastLoginAt).toLocaleString()
                  : "Never"}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>

    <div className="pagination">
      <div className="pagination-info">
        Total Candidates: {totalRecords}
      </div>

      <div className="pagination-controls">
        <button
          onClick={() => setPage((prev) => prev - 1)}
          disabled={page === 1}
        >
          Previous
        </button>

        <span>
          Page {page} of {totalPages || 1}
        </span>

        <button
          onClick={() => setPage((prev) => prev + 1)}
          disabled={page >= totalPages}
        >
          Next
        </button>

        <select
          value={pageSize}
          onChange={(e) => {
            setPageSize(Number(e.target.value));
            setPage(1);
          }}
        >
          <option value={2}>2 per page</option>
          <option value={10}>10 per page</option>
          <option value={25}>25 per page</option>
          <option value={50}>50 per page</option>
        </select>
      </div>
    </div>
  </>
)}
      </main>
    </div>
  );
}

export default CandidateSearch;