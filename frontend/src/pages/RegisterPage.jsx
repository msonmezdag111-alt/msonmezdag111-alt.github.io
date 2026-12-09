import { useState } from "react";
import { Link, useNavigate } from "react-router";
import { register } from "../api/auth.js";
import ErrorMessage from "../components/ErrorMessage.jsx";

export default function RegisterPage() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState(null);
  const [busy, setBusy] = useState(false);
  const navigate = useNavigate();

  async function submit(event) {
    event.preventDefault();
    setError(null);
    setBusy(true);
    try {
      await register({ email, wachtwoord: password });
      navigate("/login", { state: { message: "Account aangemaakt met de rol Gast. Je kunt nu inloggen." } });
    } catch (error) {
      setError(error);
    } finally {
      setBusy(false);
    }
  }

  return <section className="narrow">
    <h1>Registreren</h1>
    <p>Een nieuw account krijgt van de backend de rol Gast. Daarmee kun je alles bekijken.</p>
    <form onSubmit={submit} className="form-card">
      <label htmlFor="register-email">E-mailadres</label>
      <input id="register-email" type="email" autoComplete="username" required value={email}
        onChange={event => setEmail(event.target.value)} />
      <label htmlFor="register-password">
        Wachtwoord (minimaal 8 tekens, met hoofdletter, kleine letter, cijfer en leesteken)
      </label>
      <input id="register-password" type="password" autoComplete="new-password" minLength="8" maxLength="128" required
        value={password} onChange={event => setPassword(event.target.value)} />
      <ErrorMessage error={error} />
      <button className="btn-primary" disabled={busy}>{busy ? "Bezig…" : "Account maken"}</button>
    </form>
    <p><Link to="/login">Terug naar inloggen</Link></p>
  </section>;
}
