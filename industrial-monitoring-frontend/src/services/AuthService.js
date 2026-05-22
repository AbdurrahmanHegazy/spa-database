// ========================================
// IMPORT API CLIENT
// ========================================

import { apiFetch } from "./apiClient";

// ========================================
// TOKEN HELPERS
// ========================================

function decodeBase64Url(value) {

  try {

    const base64 =
      value
        .replace(/-/g, "+")
        .replace(/_/g, "/");

    const decoded =
      atob(base64);

    return decodeURIComponent(
      decoded
        .split("")
        .map(
          (char) =>
            `%${(
              "00" +
              char.charCodeAt(0).toString(16)
            ).slice(-2)}`
        )
        .join("")
    );

  } catch {

    return null;
  }
}

// ========================================
// TOKEN VALIDATION
// ========================================

export function isTokenValid(
  token =
    localStorage.getItem(
      "accessToken"
    )
)
{
  if (!token)
  {
    return false;
  }

  const parts =
    token.split(".");

  if (parts.length !== 3)
  {
    return false;
  }

  const payload =
    decodeBase64Url(
      parts[1]
    );

  if (!payload)
  {
    return false;
  }

  try {

    const parsed =
      JSON.parse(payload);

    if (!parsed.exp)
    {
      return true;
    }

    return (
      Date.now() <
      parsed.exp * 1000
    );

  } catch {

    return false;
  }
}

// ========================================
// CHECK AUTH
// ========================================

export function checkAuth()
{
  const token =
    localStorage.getItem(
      "accessToken"
    );

  if (!token)
  {
    return false;
  }

  if (!isTokenValid(token))
  {
    localStorage.removeItem(
      "accessToken"
    );

    return false;
  }

  return true;
}

// ========================================
// IS AUTHENTICATED
// ========================================

export function isAuthenticated()
{
  return checkAuth();
}

// ========================================
// GET TOKEN
// ========================================

export function getToken()
{
  const token =
    localStorage.getItem(
      "accessToken"
    );

  if (!token)
  {
    return null;
  }

  if (!isTokenValid(token))
  {
    localStorage.removeItem(
      "accessToken"
    );

    return null;
  }

  return token;
}

// ========================================
// LOGIN
// ========================================

export async function login(
  username,
  password
)
{
  const response =
    await apiFetch(
      "/auth/login",
      {
        method: "POST",

        body: JSON.stringify({
          username,
          password
        })
      }
    );

  let data = null;

  try {

    data =
      await response.json();

  } catch {

    data = null;
  }

  // ========================================
  // ERROR
  // ========================================

  if (!response.ok)
  {
    console.error(
      "LOGIN ERROR:",
      data
    );

    throw new Error(
      data?.error ||
      data?.message ||
      "Credenziali non valide"
    );
  }

  // ========================================
  // TOKEN EXTRACTION
  // ========================================

  const accessToken =
    data?.accessToken ||
    data?.token ||
    data?.access_token;

  const refreshToken =
    data?.refreshToken;

  if (!accessToken)
  {
    throw new Error(
      "Token access mancante"
    );
  }

  // ========================================
  // SAVE TOKENS
  // ========================================

  localStorage.setItem(
    "accessToken",
    accessToken
  );

  if (refreshToken)
  {
    localStorage.setItem(
      "refreshToken",
      refreshToken
    );
  }

  return data;
}

// ========================================
// LOGOUT
// ========================================

export function logout()
{
  localStorage.removeItem(
    "accessToken"
  );

  localStorage.removeItem(
    "refreshToken"
  );

  localStorage.removeItem(
    "rememberUsername"
  );

  localStorage.removeItem(
    "rememberMe"
  );

  window.location.href =
    "/login";
}

// ========================================
// REFRESH TOKEN
// ========================================

export async function refreshToken()
{
  const storedRefreshToken =
    localStorage.getItem(
      "refreshToken"
    );

  if (!storedRefreshToken)
  {
    throw new Error(
      "Refresh token mancante"
    );
  }

  const response =
    await apiFetch(
      "/auth/refresh",
      {
        method: "POST",

        body: JSON.stringify({
          refreshToken:
            storedRefreshToken
        })
      }
    );

  let data = null;

  try {

    data =
      await response.json();

  } catch {

    data = null;
  }

  if (!response.ok)
  {
    logout();

    throw new Error(
      data?.error ||
      "Sessione scaduta"
    );
  }

  localStorage.setItem(
    "accessToken",
    data.accessToken
  );

  if (data.refreshToken)
  {
    localStorage.setItem(
      "refreshToken",
      data.refreshToken
    );
  }

  return data;
}

// ========================================
// FORGOT PASSWORD
// ========================================

export async function forgotPassword(
  email
)
{
  const response =
    await apiFetch(
      "/auth/forgot-password-email",
      {
        method: "POST",

        body: JSON.stringify({
          email
        })
      }
    );

  let data = null;

  try {

    data =
      await response.json();

  } catch {

    data = null;
  }

  // ========================================
  // ERROR
  // ========================================

  if (!response.ok)
  {
    console.error(
      "FORGOT PASSWORD ERROR:",
      data
    );

    throw new Error(
      data?.error ||
      data?.message ||
      `Errore HTTP ${response.status}`
    );
  }

  return data;
}

// ========================================
// VERIFY RESET TOKEN
// ========================================

export async function verifyResetToken(
  token
)
{
  const response =
    await apiFetch(
      "/auth/verify-reset-token",
      {
        method: "POST",

        body: JSON.stringify({
          token
        })
      }
    );

  let data = null;

  try {

    data =
      await response.json();

  } catch {

    data = null;
  }

  if (!response.ok)
  {
    throw new Error(
      data?.error ||
      "Token non valido o scaduto"
    );
  }

  return data;
}

// ========================================
// RESET PASSWORD
// ========================================

export async function resetPassword(
  token,
  newPassword
)
{
  const response =
    await apiFetch(
      "/auth/reset-password",
      {
        method: "POST",

        body: JSON.stringify({
          token,
          newPassword
        })
      }
    );

  let data = null;

  try {

    data =
      await response.json();

  } catch {

    data = null;
  }

  if (!response.ok)
  {
    console.error(
      "RESET PASSWORD ERROR:",
      data
    );

    throw new Error(
      data?.error ||
      data?.message ||
      "Errore reset password"
    );
  }

  return data;
}

// ========================================
// CHANGE PASSWORD
// ========================================

export async function changePassword(
  currentPassword,
  newPassword
)
{
  const response =
    await apiFetch(
      "/auth/change-password",
      {
        method: "POST",

        body: JSON.stringify({
          currentPassword,
          newPassword
        })
      }
    );

  let data = null;

  try {

    data =
      await response.json();

  } catch {

    data = null;
  }

  if (!response.ok)
  {
    throw new Error(
      data?.error ||
      data?.message ||
      "Errore cambio password"
    );
  }

  return data;
}