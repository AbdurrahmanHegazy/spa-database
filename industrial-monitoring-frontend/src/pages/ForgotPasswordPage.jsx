import React, { useState } from "react";

import { Link } from "react-router-dom";

import {
  forgotPassword
} from "../services/AuthService";

import "../styles/forgot-password.css";

import logo from "../assets/logo_sistemi_energetici 1920x1080 - Versione_alternativa .png";

export default function ForgotPasswordPage() {

  const [email, setEmail] =
    useState("");

  const [loading, setLoading] =
    useState(false);

  const [success, setSuccess] =
    useState(false);

  const [error, setError] =
    useState("");

  const handleSubmit =
    async (e) => {

      e.preventDefault();

      setError("");

      if (!email.trim()) {

        setError(
          "Inserisci una email valida"
        );

        return;
      }

      try {

        setLoading(true);

        await forgotPassword(email);

        setSuccess(true);

      } catch (err) {

        console.error(err);

        setError(
          err.message ||
          "Errore invio email"
        );

      } finally {

        setLoading(false);
      }
    };

  return (

    <div className="forgot-page">

      <div className="forgot-card">

        <div className="forgot-header">

          <img
            src={logo}
            alt="Logo"
            className="forgot-logo"
          />

          <h1>
            Recupero Password
          </h1>

          <p>
            Inserisci la tua email
          </p>

        </div>

        {success ? (

          <div className="success-box">

            <div className="success-icon">
              ✓
            </div>

            <h2>Email inviata</h2>

            <p>
              Controlla la tua casella email
            </p>

            <Link
              to="/login"
              className="back-login-btn"
            >
              Torna al Login
            </Link>

          </div>

        ) : (

          <form onSubmit={handleSubmit}>

            {error && (
              <div className="forgot-error">
                {error}
              </div>
            )}

            <div className="forgot-field">

              <label>Email</label>

              <input
                type="email"
                placeholder="Inserisci email"
                value={email}
                onChange={(e) =>
                  setEmail(
                    e.target.value
                  )
                }
                disabled={loading}
              />

            </div>

            <button
              type="submit"
              className="forgot-btn"
              disabled={loading}
            >

              {
                loading
                  ? "Invio..."
                  : "Invia Email"
              }

            </button>

            <Link
              to="/login"
              className="forgot-back-link"
            >
              ← Torna al login
            </Link>

          </form>
        )}

      </div>

    </div>
  );
}