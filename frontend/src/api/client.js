export class ApiError extends Error {
  constructor(message, status, errors = {}) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.errors = errors;
  }
}

export async function apiRequest(path, { body, ...options } = {}) {
  const headers = { ...options.headers };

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
