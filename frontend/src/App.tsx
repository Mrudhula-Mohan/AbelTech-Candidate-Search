import { useState } from "react";
import Login from "./components/Login";
import "./App.css";

function App() {
  const [token, setToken] = useState<string | null>(() => {
    return localStorage.getItem("token");
  });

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
        <div style={{ textAlign: "center", padding: "40px" }}>
          <h1>Login Successful!</h1>
          <p>You are authenticated.</p>
          <button onClick={handleLogout}>Logout</button>
        </div>
      ) : (
        <Login onLoginSuccess={handleLoginSuccess} />
      )}
    </>
  );
}

export default App;