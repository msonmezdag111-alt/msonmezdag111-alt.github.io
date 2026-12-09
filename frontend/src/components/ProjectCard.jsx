import { Link } from "react-router";

export default function ProjectCard({ project }) {
  return (
    <article className="card">
      {project.categorie && <p className="card-label">{project.categorie}</p>}
      <h3>{project.titel}</h3>
      <p>{project.beschrijving}</p>
      <Link to={`/projects/${project.id}`} className="btn-primary">
        Bekijk project <span aria-hidden="true">→</span>
      </Link>
    </article>
  );
}
