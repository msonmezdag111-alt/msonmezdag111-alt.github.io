import { useEffect, useState } from "react";
import { Link, useParams } from "react-router";
import { getBlogpost } from "../api/blogposts.js";

export default function BlogpostPage() {
  const { blogpostId } = useParams();
  const [blogpost, setBlogpost] = useState(null);
  const [status, setStatus] = useState("loading");

  useEffect(() => {
    const controller = new AbortController();
    setStatus("loading");
    getBlogpost(blogpostId, controller.signal)
      .then(data => {
        if (controller.signal.aborted) {
          return;
        }
        setBlogpost(data);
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
  }, [blogpostId]);

  if (status === "loading") {
    return <p role="status">Blogpost laden…</p>;
  }
  if (status === "error") {
    return <p role="alert" className="error">Ophalen mislukt. Probeer het later opnieuw.</p>;
  }
  if (status === "notfound") {
    return <section>
      <h1>Blogpost niet gevonden</h1>
      <p>Er bestaat geen blogpost met id {blogpostId}.</p>
      <Link to="/blogposts" className="btn-secondary">← Terug naar blogs</Link>
    </section>;
  }
  return (
    <article className="detail">
      <p className="card-label">Blog</p>
      <h1>{blogpost.titel}</h1>
      <p className="detail-text">{blogpost.inhoud}</p>
      <Link to="/blogposts" className="btn-secondary">← Terug naar blogs</Link>
    </article>
  );
}
