import { useEffect, useState } from "react";

export default function ProjectForm({ project, onSave, onCancel, busy }) {
  const [titel, setTitel] = useState("");
  const [beschrijving, setBeschrijving] = useState("");
  const [categorie, setCategorie] = useState("");
  const [gitHubUrl, setGitHubUrl] = useState("");
  const [datum, setDatum] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    setTitel(project?.titel ?? "");
    setBeschrijving(project?.beschrijving ?? "");
    setCategorie(project?.categorie ?? "");
    setGitHubUrl(project?.gitHubUrl ?? "");
    setDatum(project?.datum ?? "");
    setError("");
  }, [project]);

  async function submit(event) {
    event.preventDefault();
    if (titel.trim() === "") {
      setError("Vul een titel in.");
      return;
    }
    if (beschrijving.trim() === "") {
      setError("Vul een beschrijving in.");
      return;
    }
    if (gitHubUrl !== "" && !gitHubUrl.startsWith("http")) {
      setError("De GitHub-link moet beginnen met http:// of https://.");
      return;
    }
    setError("");
    await onSave({
      titel: titel.trim(),
      beschrijving: beschrijving.trim(),
      categorie: categorie.trim(),
      gitHubUrl: gitHubUrl.trim(),
      datum: datum.trim()
    });
  }

  return <form onSubmit={submit} className="form-card">
    <h3>{project ? "Project wijzigen" : "Project toevoegen"}</h3>
    <label htmlFor="titel">Titel</label>
    <input id="titel" value={titel} onChange={e => setTitel(e.target.value)}
      maxLength="100" required disabled={busy} />
    <label htmlFor="beschrijving">Beschrijving</label>
    <textarea id="beschrijving" rows="4" value={beschrijving} onChange={e => setBeschrijving(e.target.value)}
      required disabled={busy} />
    <label htmlFor="categorie">Categorie (bijv. Java, Python, Web)</label>
    <input id="categorie" value={categorie} onChange={e => setCategorie(e.target.value)}
      maxLength="50" disabled={busy} />
    <label htmlFor="gitHubUrl">GitHub-link (optioneel)</label>
    <input id="gitHubUrl" type="url" value={gitHubUrl} onChange={e => setGitHubUrl(e.target.value)}
      disabled={busy} />
    {project && <>
      <label htmlFor="datum">Datum (bijv. 2026-12)</label>
      <input id="datum" value={datum} onChange={e => setDatum(e.target.value)} disabled={busy} />
    </>}
    {error && <p role="alert" className="error">{error}</p>}
    <div className="actions">
      <button className="btn-primary" type="submit" disabled={busy}>{busy ? "Bezig…" : "Opslaan"}</button>
      <button className="btn-secondary" type="button" onClick={onCancel} disabled={busy}>Annuleren</button>
    </div>
  </form>;
}
