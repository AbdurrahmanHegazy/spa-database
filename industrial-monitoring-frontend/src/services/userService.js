import { apiFetch } from "./apiClient";

const USERS_URL = "/users";

async function handleResponse(response) {
  if (!response.ok) {
    let text = "";
    try {
      text = await response.text();
    } catch {
      text = "";
    }
    const statusMessage = response.statusText ? ` (${response.status} ${response.statusText})` : ` (${response.status})`;
    throw new Error((text && text.trim()) ? `${text}${statusMessage}` : `Errore durante la richiesta utenti${statusMessage}`);
  }

  if (response.status === 204) {
    return null;
  }

  const contentType = response.headers.get("content-type");
  if (contentType?.includes("application/json")) {
    return response.json();
  }

  return null;
}

export async function getUsers() {
  const response = await apiFetch(USERS_URL);
  return handleResponse(response);
}

export async function createUser(user) {
  const response = await apiFetch(USERS_URL, {
    method: "POST",
    body: JSON.stringify(user),
  });
  return handleResponse(response);
}

export async function updateUser(id, user) {
  const response = await apiFetch(`${USERS_URL}/${id}`, {
    method: "PUT",
    body: JSON.stringify(user),
  });
  return handleResponse(response);
}

export async function deleteUser(id) {
  const response = await apiFetch(`${USERS_URL}/${id}`, {
    method: "DELETE",
  });
  return handleResponse(response);
}
