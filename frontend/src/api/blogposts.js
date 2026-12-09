import { apiRequest } from "./client.js";

export function getBlogposts(signal) {
  return apiRequest("/blogposts", { signal });
}

export function getBlogpost(id, signal) {
  return apiRequest(`/blogposts/${id}`, { signal });
}

export function createBlogpost(blogpost) {
  return apiRequest("/blogposts", {
    method: "POST",
    body: blogpost
  });
}

export function updateBlogpost(id, blogpost) {
  return apiRequest(`/blogposts/${id}`, {
    method: "PUT",
    body: blogpost
  });
}

export function deleteBlogpost(id) {
  return apiRequest(`/blogposts/${id}`, { method: "DELETE" });
}
