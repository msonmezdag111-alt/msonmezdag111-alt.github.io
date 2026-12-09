import { useState } from "react";
import { Link, useLocation, useNavigate } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";

export default function LoginPage() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const registeredMessage = location.state?.message;

  async function submit(event) {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      await login({ email, wachtwoord: password });
      navigate("/projects");
    } catch (error) {
      if (error.status === 401) {
        setError("E-mailadres of wachtwoord klopt niet.");
      } else {
        setError(error.message);
      }
    } finally {
      setBusy(false);
    }
  }

  return <section className="narrow">
    <h1>Inloggen</h1>
    {registeredMessage && <p role="status" className="success">{registeredMessage}</p>}
    <form onSubmit={submit} className="form-card">
      <label htmlFor="login-email">E-mailadres</label>
      <input id="login-email" type="email" autoComplete="username" value={email} required
        onChange={event => setEmail(event.target.value)} />
      <label htmlFor="login-password">Wachtwoord</label>
      <input id="login-password" type="password" autoComplete="current-password" value={password} required
        onChange={event => setPassword(event.target.value)} />
      {error && <p role="alert" className="error">{error}</p>}
      <button className="btn-primary" disabled={busy}>{busy ? "Bezig…" : "Inloggen"}</button>
    </form>
    <p>Nog geen account? <Link to="/register">Registreren als Gast</Link></p>
  </section>;
}
