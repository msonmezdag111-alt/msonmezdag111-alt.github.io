import { Link } from "react-router";

export default function BlogpostCard({ blogpost }) {
  let preview = blogpost.inhoud;
  if (preview.length > 150) {
    preview = preview.slice(0, 150) + "…";
  }
  return (
    <article className="card">
      <p className="card-label">Blog</p>
      <h3>{blogpost.titel}</h3>
      <p>{preview}</p>
      <Link to={`/blogposts/${blogpost.id}`} className="btn-primary">
        Lees verder <span aria-hidden="true">→</span>
      </Link>
    </article>
  );
}
