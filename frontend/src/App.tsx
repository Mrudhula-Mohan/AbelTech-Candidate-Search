import { useState } from "react";
import Login from "./components/Login";
import Register from "./components/Register";
import CandidateSearch from "./components/CandidateSearch";
import "./App.css";

function App() {
  const [token, setToken] = useState<string | null>(() => {
    return localStorage.getItem("token");
  });

  const [showRegister, setShowRegister] = useState(false);

  const handleLoginSuccess = (newToken: string) => {
    setToken(newToken);
  };

  const handleLogout = () => {
    localStorage.removeItem("token");
    setToken(null);
  };

  return (
    <>
      {token ? (
        <CandidateSearch onLogout={handleLogout} />
      ) : showRegister ? (
        <Register onBackToLogin={() => setShowRegister(false)} />
      ) : (
        <Login
          onLoginSuccess={handleLoginSuccess}
          onRegisterClick={() => setShowRegister(true)}
        />
      )}
    </>
  );
}

export default App;