import { useEffect, useState } from "react";
import ProjectCard from "../components/ProjectCard.jsx";
import ProjectForm from "../components/ProjectForm.jsx";
import ErrorMessage from "../components/ErrorMessage.jsx";
import { useAuth } from "../auth/AuthContext.jsx";
import { getProjects, createProject, updateProject, deleteProject } from "../api/projects.js";

export default function ProjectsPage() {
  const { canEdit, refreshUser } = useAuth();
  const [projects, setProjects] = useState([]);
  const [status, setStatus] = useState("loading");
  const [error, setError] = useState(null);
  const [message, setMessage] = useState("");
  const [editing, setEditing] = useState(undefined);
  const [busy, setBusy] = useState(false);

  async function loadProjects(signal) {
    const data = await getProjects(signal);
    if (signal?.aborted) {
      return;
    }
    setProjects(data);
    if (data.length > 0) {
      setStatus("success");
    } else {
      setStatus("empty");
    }
  }

  useEffect(() => {
    const controller = new AbortController();
    loadProjects(controller.signal).catch((error) => {
      if (error.name !== "AbortError") {
        setError(error);
        setStatus("error");
      }
    });
    return () => {
      controller.abort();
    };
  }, []);

  function handleError(error) {
    setError(error);
    if (error.status === 401) {
      refreshUser();
    }
  }

  async function saveProject(project) {
    setBusy(true);
    setError(null);
    setMessage("");
    try {
      if (editing) {
        await updateProject(editing.id, project);
      } else {
        await createProject(project);
      }

      setEditing(undefined);
      await loadProjects();
      setMessage("Project opgeslagen.");
    } catch (error) {
      handleError(error);
    } finally {
      setBusy(false);
    }
  }

  async function removeProject(project) {
    if (!window.confirm(`Project '${project.titel}' verwijderen? Dit kan niet ongedaan worden gemaakt.`)) {
      return;
    }
    setBusy(true);
    setError(null);
    setMessage("");
    try {
      await deleteProject(project.id);
      await loadProjects();
      setMessage("Project verwijderd.");
    } catch (error) {
      handleError(error);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section aria-labelledby="projects-title">
      <h1 id="projects-title">Mijn projecten</h1>
      <p className="intro">Projecten waaraan ik heb gewerkt. Kies een project en bekijk de details.</p>

      {message && <p role="status" className="success">{message}</p>}
      <ErrorMessage error={error} />

      {canEdit && (
        <>
          <button className="btn-primary" onClick={() => setEditing(null)} disabled={busy}>
            Nieuw project
          </button>

          {editing !== undefined && (
            <ProjectForm
              project={editing}
              onSave={saveProject}
              onCancel={() => setEditing(undefined)}
              busy={busy}
            />
          )}
        </>
      )}

      {status === "loading" && <p role="status">Projecten laden…</p>}
      {status === "error" && <p>De lijst is niet beschikbaar.</p>}
      {status === "empty" && <p>Er zijn nog geen projecten.</p>}

      {status === "success" && (
        <ul className="card-grid">
          {projects.map((project) => (
            <li key={project.id}>
              <ProjectCard project={project} />

              {canEdit && (
                <div className="actions">
                  <button className="btn-secondary" onClick={() => setEditing(project)} disabled={busy}>
                    Wijzigen
                  </button>
                  <button className="btn-secondary" onClick={() => removeProject(project)} disabled={busy}>
                    Verwijderen
                  </button>
                </div>
              )}
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
