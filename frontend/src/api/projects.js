import { apiRequest } from "./client.js";

export function getProjects(signal) {
  return apiRequest("/projects", { signal });
}

export function getProject(id, signal) {
  return apiRequest(`/projects/${id}`, { signal });
}

export function createProject(project) {
  return apiRequest("/projects", {
    method: "POST",
    body: project
  });
}

export function updateProject(id, project) {
  return apiRequest(`/projects/${id}`, {
    method: "PUT",
    body: project
  });
}

export function deleteProject(id) {
  return apiRequest(`/projects/${id}`, { method: "DELETE" });
}
