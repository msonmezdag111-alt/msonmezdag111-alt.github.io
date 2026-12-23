import { NavLink, Route, Routes } from "react-router";
import { AuthProvider, useAuth } from "./auth/AuthContext.jsx";
import LoginPage from "./pages/LoginPage.jsx";
import RegisterPage from "./pages/RegisterPage.jsx";
import ProjectsPage from "./pages/ProjectsPage.jsx";
import ProjectPage from "./pages/ProjectPage.jsx";
import BlogpostsPage from "./pages/BlogpostsPage.jsx";
import BlogpostPage from "./pages/BlogpostPage.jsx";

function Layout() {
  const { user, authStatus, logout } = useAuth();
  return (
    <>
      <header>
        <NavLink to="/" className="logo">ByteForge</NavLink>
        <nav aria-label="Hoofdnavigatie">
          <ul>
            <li><NavLink to="/projects">Projecten</NavLink></li>
            <li><NavLink to="/blogposts">Blogs</NavLink></li>
          </ul>
        </nav>
        <div className="session">
          {authStatus === "loading" && <span>Sessie controleren…</span>}
          {authStatus === "ready" && (user ? <>
            <span>{user.email} · {user.rollen.join(", ")}</span>
            <button className="btn-secondary" onClick={logout}>Uitloggen</button>
          </> : <>
            <NavLink className="btn-secondary" to="/login">Inloggen</NavLink>
            <NavLink className="btn-secondary" to="/register">Registreren</NavLink>
          </>)}
        </div>
      </header>

      <main>
        <Routes>
          <Route path="/" element={<ProjectsPage />} />
          <Route path="/projects" element={<ProjectsPage />} />
          <Route path="/projects/:projectId" element={<ProjectPage />} />
          <Route path="/blogposts" element={<BlogpostsPage />} />
          <Route path="/blogposts/:blogpostId" element={<BlogpostPage />} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="*" element={<p>Pagina niet gevonden.</p>} />
        </Routes>
      </main>

      <footer>ByteForge · gepubliceerd via GitHub Actions op Azure</footer>
    </>
  );
}

export default function App() {
  return <AuthProvider><Layout /></AuthProvider>;
}
