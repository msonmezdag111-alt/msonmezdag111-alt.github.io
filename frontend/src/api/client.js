export class ApiError extends Error {
  constructor(message, status, errors = {}) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.errors = errors;
  }
}

// CSRF-bescherming: schrijvende verzoeken sturen een token mee in de header X-XSRF-TOKEN.
// Het token staat alleen in het geheugen (niet in localStorage). Het hoort bij de gebruiker
// van dat moment, daarom wordt het na login en logout weggegooid en opnieuw opgehaald.
const SCHRIJVEND = ["POST", "PUT", "PATCH", "DELETE"];
let csrfToken = null;

export function resetCsrfToken() {
  csrfToken = null;
}

async function haalCsrfTokenOp() {
  if (csrfToken === null) {
    const result = await fetch("/api/antiforgery/token", { credentials: "include" });
    if (!result.ok) {
      throw new ApiError("Kon geen beveiligingstoken ophalen. Vernieuw de pagina.", result.status);
    }
    csrfToken = (await result.json()).token;
  }
  return csrfToken;
}

export async function apiRequest(path, { body, ...options } = {}, opnieuwGeprobeerd = false) {
  const headers = { ...options.headers };
  const method = (options.method ?? "GET").toUpperCase();

  if (SCHRIJVEND.includes(method)) {
    headers["X-XSRF-TOKEN"] = await haalCsrfTokenOp();
  }

  if (body !== undefined && headers["Content-Type"] === undefined) {
    headers["Content-Type"] = "application/json";
  }

  const request = {
    ...options,
    credentials: "include",
    headers
  };

  if (body !== undefined) {
    request.body = JSON.stringify(body);
  }

  let result;
  try {
    result = await fetch(`/api${path}`, request);
  } catch (error) {
    if (error.name === "AbortError") {
      throw error;
    }
    throw new ApiError("De API is niet bereikbaar. Controleer of de backend draait.", 0);
  }

  if (!result.ok) {
    const details = await result.json().catch(() => ({}));

    // Verlopen of verkeerd CSRF-token: één keer een nieuw token halen en opnieuw proberen.
    if (result.status === 400 && details.code === "csrf" && !opnieuwGeprobeerd) {
      resetCsrfToken();
      return apiRequest(path, { body, ...options }, true);
    }
    const messages = {
      400: "Controleer de invoer.",
      401: "Je bent niet ingelogd of je sessie is verlopen. Log (opnieuw) in.",
      403: "Je bent ingelogd, maar je rol mag dit niet. Alleen een Editor of Admin mag projecten en blogposts toevoegen, wijzigen of verwijderen.",
      404: "Niet gevonden.",
      500: "Er ging iets mis op de server."
    };
    const message = details.message ?? messages[result.status] ?? `HTTP ${result.status}`;
    throw new ApiError(message, result.status, details.errors);
  }

  if (result.status === 204) {
    return null;
  }
  return result.json();
}
