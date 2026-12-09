import { useEffect, useState } from "react";
import { Link, useParams } from "react-router";
import { getProject } from "../api/projects.js";

export default function ProjectPage() {
  const { projectId } = useParams();
  const [project, setProject] = useState(null);
  const [status, setStatus] = useState("loading");

  useEffect(() => {
    const controller = new AbortController();
    setStatus("loading");
    getProject(projectId, controller.signal)
      .then(data => {
        if (controller.signal.aborted) {
          return;
        }
        setProject(data);
        setStatus("success");
      })
      .catch(error => {
        if (error.name !== "AbortError") {
          if (error.status === 404 || error.status === 400) {
            setStatus("notfound");
          } else {
            setStatus("error");
          }
        }
      });
    return () => {
      controller.abort();
    };
  }, [projectId]);

  if (status === "loading") {
    return <p role="status">Project laden…</p>;
  }
  if (status === "error") {
    return <p role="alert" className="error">Ophalen mislukt. Probeer het later opnieuw.</p>;
  }
  if (status === "notfound") {
    return <section>
      <h1>Project niet gevonden</h1>
      <p>Er bestaat geen project met id {projectId}.</p>
      <Link to="/projects" className="btn-secondary">← Terug naar projecten</Link>
    </section>;
  }
  return (
    <article className="detail">
      {project.categorie && <p className="card-label">{project.categorie}</p>}
      <h1>{project.titel}</h1>
      {project.datum && <p>Datum: {project.datum}</p>}
      <p className="detail-text">{project.beschrijving}</p>
      {project.gitHubUrl && (
        <p><a href={project.gitHubUrl} target="_blank" rel="noreferrer">Bekijk op GitHub</a></p>
      )}
      <Link to="/projects" className="btn-secondary">← Terug naar projecten</Link>
    </article>
  );
}
