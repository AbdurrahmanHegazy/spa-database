import React, { useState, useEffect } from "react";

import {
  useNavigate,
  Link
} from "react-router-dom";

import { login } from "../services/AuthService";

import "../styles/login-enterprise.css";

import logo from "../assets/logo_sistemi_energetici 1920x1080 - Versione_alternativa .png";

import LoadingLogo from "../components/LoadingLogo/LoadingLogo";

export default function LoginPage() {

  const navigate = useNavigate();

  // ========================================
  // STATE
  // ========================================

  const [username, setUsername] =
    useState("");

  const [password, setPassword] =
    useState("");

  const [rememberMe, setRememberMe] =
    useState(false);

  const [loading, setLoading] =
    useState(false);

  const [error, setError] =
    useState("");

  const [showPassword, setShowPassword] =
    useState(false);

  const [passwordStrength, setPasswordStrength] =
    useState(0);

  const [usernameError, setUsernameError] =
    useState("");

  const [showLoadingScreen, setShowLoadingScreen] =
    useState(false);

  // ========================================
  // REMEMBER ME
  // ========================================

  useEffect(() => {

    const savedUsername =
      localStorage.getItem(
        "rememberUsername"
      );

    const savedRememberMe =
      localStorage.getItem(
        "rememberMe"
      ) === "true";

    if (
      savedRememberMe &&
      savedUsername
    ) {

      setUsername(savedUsername);

      setRememberMe(true);
    }

  }, []);

  // ========================================
  // PASSWORD STRENGTH
  // ========================================

  const calculatePasswordStrength = (pwd) => {

    let strength = 0;

    if (pwd.length >= 8) {
      strength += 1;
    }

    if (pwd.length >= 12) {
      strength += 1;
    }

    if (
      /[a-z]/.test(pwd) &&
      /[A-Z]/.test(pwd)
    ) {
      strength += 1;
    }

    if (/\d/.test(pwd)) {
      strength += 1;
    }

    if (/[!@#$%^&*]/.test(pwd)) {
      strength += 1;
    }

    return Math.min(strength, 3);
  };

  // ========================================
  // HANDLE PASSWORD
  // ========================================

  const handlePasswordChange = (e) => {

    const pwd = e.target.value;

    setPassword(pwd);

    setPasswordStrength(
      calculatePasswordStrength(pwd)
    );
  };

  // ========================================
  // VALIDATION
  // ========================================

  const validateForm = () => {

    let isValid = true;

    setUsernameError("");
    setError("");

    if (!username.trim()) {

      setUsernameError(
        "Inserisci il nome utente"
      );

      isValid = false;

    } else if (username.length < 3) {

      setUsernameError(
        "Il nome utente deve avere almeno 3 caratteri"
      );

      isValid = false;
    }

    if (!password) {

      setError(
        "Inserisci la password"
      );

      isValid = false;

    } else if (password.length < 6) {

      setError(
        "La password deve avere almeno 6 caratteri"
      );

      isValid = false;
    }

    return isValid;
  };

  // ========================================
  // LOGIN
  // ========================================

  const handleLogin = async (e) => {

    e.preventDefault();

    if (!validateForm()) {
      return;
    }

    setLoading(true);

    setError("");

    try {

      const res = await login(
        username,
        password
      );

      // ========================================
      // TOKEN EXTRACTION
      // ========================================

      const rawToken =
        res.accessToken ||
        res.token ||
        res.access_token;

      const token =
        typeof rawToken === "object" &&
        rawToken !== null
          ? rawToken.result ||
            rawToken.accessToken ||
            rawToken.token ||
            rawToken.access_token
          : rawToken;

      if (
        !token ||
        typeof token !== "string"
      ) {
        throw new Error(
          "Token non trovato nella risposta"
        );
      }

      // ========================================
      // SAVE TOKEN
      // ========================================

      localStorage.setItem(
        "accessToken",
        token
      );

      // ========================================
      // REMEMBER ME
      // ========================================

      if (rememberMe) {

        localStorage.setItem(
          "rememberUsername",
          username
        );

        localStorage.setItem(
          "rememberMe",
          "true"
        );

      } else {

        localStorage.removeItem(
          "rememberUsername"
        );

        localStorage.removeItem(
          "rememberMe"
        );
      }

      // ========================================
      // SHOW LOADING
      // ========================================

      setShowLoadingScreen(true);

      setTimeout(() => {

        navigate("/");

      }, 1800);

    } catch (err) {

      console.error(
        "Login error:",
        err
      );

      setError(
        err.message ||
        "Credenziali non valide"
      );

      setLoading(false);
    }
  };

  // ========================================
  // PASSWORD UI
  // ========================================

  const getPasswordStrengthClass = () => {

    if (passwordStrength === 0) {
      return "";
    }

    if (passwordStrength === 1) {
      return "password-strength-weak";
    }

    if (passwordStrength === 2) {
      return "password-strength-medium";
    }

    return "password-strength-strong";
  };

  const getPasswordStrengthText = () => {

    if (passwordStrength === 0) {
      return "";
    }

    if (passwordStrength === 1) {
      return "Debole";
    }

    if (passwordStrength === 2) {
      return "Media";
    }

    return "Forte";
  };

  // ========================================
  // LOADING SCREEN
  // ========================================

  if (showLoadingScreen) {

    return (
      <LoadingLogo
        message="Accesso alla piattaforma..."
      />
    );
  }

  // ========================================
  // RENDER
  // ========================================

  return (

    <div className="login-page">

      <form
        className="login-form"
        onSubmit={handleLogin}
      >

        {/* ========================================
            LOGO
        ======================================== */}

        <div className="login-title">

          <div className="login-logo">

            <img
              src={logo}
              alt="Logo Sistemi Energetici"
            />

            <h1 className="login-company-name">
              Sistemi Energetici
            </h1>

            <p className="login-subtitle">
              Industrial Monitoring
            </p>

          </div>

        </div>

        {/* ========================================
            ERROR ALERT
        ======================================== */}

        {error && (
          <div className="error-alert">
            {error}
          </div>
        )}

        {/* ========================================
            USERNAME
        ======================================== */}

        <div className="login-input-group">

          <label
            htmlFor="username"
            className="login-input-label"
          >
            Username
          </label>

          <input
            id="username"
            type="text"
            placeholder="Inserisci il tuo username"
            className={`login-input ${
              usernameError
                ? "error"
                : ""
            }`}
            value={username}
            onChange={(e) => {

              setUsername(
                e.target.value
              );

              setUsernameError("");
            }}
            disabled={loading}
            autoComplete="username"
          />

          {usernameError && (
            <div className="input-error">
              {usernameError}
            </div>
          )}

        </div>

        {/* ========================================
            PASSWORD
        ======================================== */}

        <div className="login-input-group">

          <label
            htmlFor="password"
            className="login-input-label"
          >
            Password
          </label>

          <div className="password-field-wrapper">

            <input
              id="password"
              type={
                showPassword
                  ? "text"
                  : "password"
              }
              placeholder="Inserisci la tua password"
              className={`login-input ${
                error ? "error" : ""
              }`}
              value={password}
              onChange={handlePasswordChange}
              disabled={loading}
              autoComplete="current-password"
              style={{
                paddingRight: "46px"
              }}
            />

            <button
              type="button"
              className="toggle-password"
              onClick={() =>
                setShowPassword(
                  !showPassword
                )
              }
              disabled={loading}
              tabIndex={-1}
            >
              {
                showPassword
                  ? "👁️"
                  : "👁️‍🗨️"
              }
            </button>

          </div>

          {/* PASSWORD STRENGTH */}

          {password && (

            <div>

              <div className="password-strength">

                <div
                  className={`password-strength-bar ${getPasswordStrengthClass()}`}
                />

              </div>

              <p
                style={{
                  fontSize: "12px",
                  color: "#64748b",
                  margin:
                    "4px 0 0 0"
                }}
              >

                Forza password:{" "}

                <strong>
                  {
                    getPasswordStrengthText()
                  }
                </strong>

              </p>

            </div>
          )}

        </div>

        {/* ========================================
            REMEMBER ME
        ======================================== */}

        <div className="remember-forgot-group">

          <label className="remember-me">

            <input
              type="checkbox"
              checked={rememberMe}
              onChange={(e) =>
                setRememberMe(
                  e.target.checked
                )
              }
              disabled={loading}
            />

            <span>
              Ricordamia
            </span>

          </label>

          {/* ========================================
              FORGOT PASSWORD
          ======================================== */}

          <Link
            to="/forgot-password"
            className="forgot-password-link"
          >
            Password dimenticata?
          </Link>

        </div>

        {/* ========================================
            LOGIN BUTTON
        ======================================== */}

        <div className="login-button-group">

          <button
            type="submit"
            className="login-button"
            disabled={loading}
          >

            {loading && (
              <span className="button-spinner" />
            )}

            {
              loading
                ? "Accesso in corso..."
                : "Accedi"
            }

          </button>

        </div>

        {/* ========================================
            SUPPORT
        ======================================== */}

        <p
          style={{
            marginTop: "24px",
            fontSize: "12px",
            color: "#64748b",
            textAlign: "center"
          }}
        >

          Hai bisogno di aiuto?{" "}

          <a
            href="#support"
            style={{
              color: "#22c55e",
              textDecoration: "none",
              fontWeight: "600"
            }}
          >
            Contatta il supporto
          </a>

        </p>

      </form>

    </div>
  );
}