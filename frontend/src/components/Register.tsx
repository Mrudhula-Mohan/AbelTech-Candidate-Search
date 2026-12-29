import { useState } from "react";
import api from "../api/axios";
import axios from "axios";

interface RegisterProps {
  onBackToLogin: () => void;
}

function Register({ onBackToLogin }: RegisterProps) {
  const [formData, setFormData] = useState({
    fullName: "",
    email: "",
    password: "",
    confirmPassword: "",
    dateOfBirth: "",
    gender: "",
    location: "",
    education: "",
    invitationCode: "",
  });

  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [loading, setLoading] = useState(false);

  const handleChange = (
    e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>
  ) => {
    setFormData({
      ...formData,
      [e.target.name]: e.target.value,
    });
  };

  const handleRegister = async (e: React.FormEvent<HTMLFormElement>) => {
    e.preventDefault();

    setError("");
    setSuccess("");

    if (formData.password !== formData.confirmPassword) {
      setError("Passwords do not match.");
      return;
    }

    if (
      formData.password.length < 8 ||
      !/[A-Z]/.test(formData.password) ||
      !/[a-z]/.test(formData.password) ||
      !/[0-9]/.test(formData.password)
    ) {
      setError(
        "Password must contain at least 8 characters, including uppercase, lowercase and a number."
      );
      return;
    }

    setLoading(true);

    try {
      const registrationData = {
        fullName: formData.fullName,
        email: formData.email,
        password: formData.password,
        dateOfBirth: formData.dateOfBirth,
        gender: formData.gender,
        location: formData.location,
        education: formData.education,
        invitationCode: formData.invitationCode,
      };

      await api.post("/auth/register", registrationData);

      setSuccess("Registration successful! You can now log in.");

      setTimeout(() => {
        onBackToLogin();
      }, 1500);
   } catch (err: unknown) {
  let errorMessage =
    "Registration failed. Please check your details and try again.";

  if (axios.isAxiosError(err)) {
    errorMessage =
      err.response?.data?.message || errorMessage;
  }

  setError(errorMessage);
}finally {
      setLoading(false);
    }
  };

  return (
    <div className="login-container">
      <form className="login-form register-form" onSubmit={handleRegister}>
        <h1>TalentScope</h1>
        <p>Create your account</p>

        <label>Full Name</label>
        <input
          type="text"
          name="fullName"
          placeholder="Enter your full name"
          value={formData.fullName}
          onChange={handleChange}
          required
        />

        <label>Email Address</label>
        <input
          type="email"
          name="email"
          placeholder="Enter your email"
          value={formData.email}
          onChange={handleChange}
          required
        />

        <label>Password</label>
        <input
          type="password"
          name="password"
          placeholder="At least 8 characters"
          value={formData.password}
          onChange={handleChange}
          minLength={8}
          required
        />

        <label>Confirm Password</label>
        <input
          type="password"
          name="confirmPassword"
          placeholder="Re-enter your password"
          value={formData.confirmPassword}
          onChange={handleChange}
          required
        />

        <label>Date of Birth</label>
        <input
          type="date"
          name="dateOfBirth"
          value={formData.dateOfBirth}
          onChange={handleChange}
          max={new Date().toISOString().split("T")[0]}
          required
        />

        <label>Gender</label>
        <select
          name="gender"
          value={formData.gender}
          onChange={handleChange}
          required
        >
          <option value="">Select gender</option>
          <option value="Female">Female</option>
          <option value="Male">Male</option>
          <option value="Other">Other</option>
        </select>

        <label>Location</label>
        <input
          type="text"
          name="location"
          placeholder="Enter your location"
          value={formData.location}
          onChange={handleChange}
          required
        />

        <label>Education</label>
        <select
          name="education"
          value={formData.education}
          onChange={handleChange}
          required
        >
          <option value="">Select education</option>
          <option value="B.Tech Computer Science">B.Tech Computer Science</option>
          <option value="M.Tech">M.Tech</option>
          <option value="MBA">MBA</option>
          <option value="MCA">MCA</option>
        </select>

        <label>Tenant Invitation Code</label>
        <input
          type="text"
          name="invitationCode"
          placeholder="Enter your invitation code"
          value={formData.invitationCode}
          onChange={handleChange}
          required
        />

        {error && <p className="error-message">{error}</p>}
        {success && <p className="success-message">{success}</p>}

        <button type="submit" disabled={loading}>
          {loading ? "Creating Account..." : "Create Account"}
        </button>

        <p className="register-footer">
          Already have an account?{" "}
          <button
            type="button"
            className="text-button"
            onClick={onBackToLogin}
          >
            Login
          </button>
        </p>
      </form>
    </div>
  );
}

export default Register;