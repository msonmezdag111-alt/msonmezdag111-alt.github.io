import { useEffect, useState } from "react";
import BlogpostCard from "../components/BlogpostCard.jsx";
import BlogpostForm from "../components/BlogpostForm.jsx";
import ErrorMessage from "../components/ErrorMessage.jsx";
import { useAuth } from "../auth/AuthContext.jsx";
import { getBlogposts, createBlogpost, updateBlogpost, deleteBlogpost } from "../api/blogposts.js";

export default function BlogpostsPage() {
  const { canEdit, refreshUser } = useAuth();
  const [blogposts, setBlogposts] = useState([]);
  const [status, setStatus] = useState("loading");
  const [error, setError] = useState(null);
  const [message, setMessage] = useState("");
  const [editing, setEditing] = useState(undefined);
  const [busy, setBusy] = useState(false);

  async function loadBlogposts(signal) {
    const data = await getBlogposts(signal);
    if (signal?.aborted) {
      return;
    }
    setBlogposts(data);
    if (data.length > 0) {
      setStatus("success");
    } else {
      setStatus("empty");
    }
  }

  useEffect(() => {
    const controller = new AbortController();
    loadBlogposts(controller.signal).catch((error) => {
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

  async function saveBlogpost(blogpost) {
    setBusy(true);
    setError(null);
    setMessage("");
    try {
      if (editing) {
        await updateBlogpost(editing.id, blogpost);
      } else {
        await createBlogpost(blogpost);
      }

      setEditing(undefined);
      await loadBlogposts();
      setMessage("Blogpost opgeslagen.");
    } catch (error) {
      handleError(error);
    } finally {
      setBusy(false);
    }
  }

  async function removeBlogpost(blogpost) {
    if (!window.confirm(`Blogpost '${blogpost.titel}' verwijderen? Dit kan niet ongedaan worden gemaakt.`)) {
      return;
    }
    setBusy(true);
    setError(null);
    setMessage("");
    try {
      await deleteBlogpost(blogpost.id);
      await loadBlogposts();
      setMessage("Blogpost verwijderd.");
    } catch (error) {
      handleError(error);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section aria-labelledby="blogposts-title">
      <h1 id="blogposts-title">Blogs</h1>
      <p className="intro">Wat ik onderweg leer, in korte blogposts.</p>

      {message && <p role="status" className="success">{message}</p>}
      <ErrorMessage error={error} />

      {canEdit && (
        <>
          <button className="btn-primary" onClick={() => setEditing(null)} disabled={busy}>
            Nieuwe blogpost
          </button>

          {editing !== undefined && (
            <BlogpostForm
              blogpost={editing}
              onSave={saveBlogpost}
              onCancel={() => setEditing(undefined)}
              busy={busy}
            />
          )}
        </>
      )}

      {status === "loading" && <p role="status">Blogposts laden…</p>}
      {status === "error" && <p>De lijst is niet beschikbaar.</p>}
      {status === "empty" && <p>Er zijn nog geen blogposts.</p>}

      {status === "success" && (
        <ul className="card-grid">
          {blogposts.map((blogpost) => (
            <li key={blogpost.id}>
              <BlogpostCard blogpost={blogpost} />

              {canEdit && (
                <div className="actions">
                  <button className="btn-secondary" onClick={() => setEditing(blogpost)} disabled={busy}>
                    Wijzigen
                  </button>
                  <button className="btn-secondary" onClick={() => removeBlogpost(blogpost)} disabled={busy}>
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
