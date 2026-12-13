import { apiRequest, resetCsrfToken } from "./client.js";

export function register(data) {
  return apiRequest("/auth/register", { method: "POST", body: data });
}

export async function login(data) {
  const gebruiker = await apiRequest("/auth/login", { method: "POST", body: data });
  resetCsrfToken(); // het oude token hoorde bij de anonieme gebruiker
  return gebruiker;
}

export function getMe() {
  return apiRequest("/auth/me");
}

export async function logout() {
  try {
    return await apiRequest("/auth/logout", { method: "POST" });
  } finally {
    resetCsrfToken();
  }
}
