import { useEffect, useState } from "react";

export default function BlogpostForm({ blogpost, onSave, onCancel, busy }) {
  const [titel, setTitel] = useState("");
  const [inhoud, setInhoud] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    setTitel(blogpost?.titel ?? "");
    setInhoud(blogpost?.inhoud ?? "");
    setError("");
  }, [blogpost]);

  async function submit(event) {
    event.preventDefault();
    if (titel.trim() === "") {
      setError("Vul een titel in.");
      return;
    }
    if (inhoud.trim() === "") {
      setError("Vul de inhoud van de blogpost in.");
      return;
    }
    setError("");
    await onSave({ titel: titel.trim(), inhoud: inhoud.trim() });
  }

  return <form onSubmit={submit} className="form-card">
    <h3>{blogpost ? "Blogpost wijzigen" : "Blogpost toevoegen"}</h3>
    <label htmlFor="blog-titel">Titel</label>
    <input id="blog-titel" value={titel} onChange={e => setTitel(e.target.value)}
      maxLength="100" required disabled={busy} />
    <label htmlFor="blog-inhoud">Inhoud</label>
    <textarea id="blog-inhoud" rows="8" value={inhoud} onChange={e => setInhoud(e.target.value)}
      required disabled={busy} />
    {error && <p role="alert" className="error">{error}</p>}
    <div className="actions">
      <button className="btn-primary" type="submit" disabled={busy}>{busy ? "Bezig…" : "Opslaan"}</button>
      <button className="btn-secondary" type="button" onClick={onCancel} disabled={busy}>Annuleren</button>
    </div>
  </form>;
}
