import {
  useState,
  useEffect
} from "react";

import {
  useSearchParams,
  useNavigate,
  Link
} from "react-router-dom";

import {
  resetPassword,
  verifyResetToken
} from "../services/AuthService";

import "../styles/reset-password-enterprise.css";

import logo from "../assets/logo_sistemi_energetici 1920x1080 - Versione_alternativa .png";

export default function ResetPasswordPage() {

  const [params] =
    useSearchParams();

  const navigate =
    useNavigate();

  const token =
    params.get("token");

  // ========================================
  // STATE
  // ========================================

  const [password, setPassword] =
    useState("");

  const [
    confirmPassword,
    setConfirmPassword
  ] = useState("");

  const [error, setError] =
    useState("");

  const [success, setSuccess] =
    useState("");

  const [loading, setLoading] =
    useState(false);

  const [
    verifyingToken,
    setVerifyingToken
  ] = useState(true);

  const [
    tokenValid,
    setTokenValid
  ] = useState(false);

  const [
    showPassword,
    setShowPassword
  ] = useState(false);

  const [
    showConfirmPassword,
    setShowConfirmPassword
  ] = useState(false);

  const [
    passwordStrength,
    setPasswordStrength
  ] = useState(0);

  // ========================================
  // VERIFY TOKEN
  // ========================================

  useEffect(() => {

    async function verify() {

      try {

        if (!token) {
          setTokenValid(false);
          return;
        }

        await verifyResetToken(token);

        setTokenValid(true);

      }
      catch (err) {

        console.error(err);

        setTokenValid(false);

      }
      finally {

        setVerifyingToken(false);
      }
    }

    verify();

  }, [token]);

  // ========================================
  // PASSWORD STRENGTH
  // ========================================

  function calculateStrength(value) {

    let strength = 0;

    if (value.length >= 8)
      strength++;

    if (
      /[A-Z]/.test(value)
    )
      strength++;

    if (
      /\d/.test(value)
    )
      strength++;

    if (
      /[^A-Za-z0-9]/.test(value)
    )
      strength++;

    return Math.min(strength, 3);
  }

  // ========================================
  // HANDLE PASSWORD
  // ========================================

  function handlePasswordChange(e) {

    const value =
      e.target.value;

    setPassword(value);

    setPasswordStrength(
      calculateStrength(value)
    );
  }

  // ========================================
  // PASSWORD LABEL
  // ========================================

  function getStrengthText() {

    if (passwordStrength === 1)
      return "Debole";

    if (passwordStrength === 2)
      return "Media";

    if (passwordStrength === 3)
      return "Forte";

    return "";
  }

  // ========================================
  // SUBMIT
  // ========================================

  async function handleSubmit(e) {

    e.preventDefault();

    setError("");
    setSuccess("");

    try {

      setLoading(true);

      // ========================================
      // VALIDATION
      // ========================================

      if (!password.trim()) {

        setError(
          "Inserisci la nuova password"
        );

        return;
      }

      if (password.length < 8) {

        setError(
          "La password deve avere almeno 8 caratteri"
        );

        return;
      }

      const strongPassword =
        /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/;

      if (!strongPassword.test(password)) {

        setError(
          "La password deve contenere maiuscola, numero e simbolo"
        );

        return;
      }

      if (
        password !== confirmPassword
      ) {

        setError(
          "Le password non coincidono"
        );

        return;
      }

      if (!token) {

        setError(
          "Token mancante"
        );

        return;
      }

      // ========================================
      // API
      // ========================================

      await resetPassword(
        token,
        password
      );

      setSuccess(
        "Password aggiornata con successo"
      );

      setTimeout(() => {

        navigate("/login");

      }, 2200);

    }
    catch (err) {

      console.error(err);

      setError(
        err.message ||
        "Errore reset password"
      );

    }
    finally {

      setLoading(false);
    }
  }

  // ========================================
  // VERIFY LOADING
  // ========================================

  if (verifyingToken) {

    return (

      <div className="reset-page">

        <div className="reset-card loading-card">

          <div className="reset-spinner" />

          <h2>
            Verifica link sicuro...
          </h2>

        </div>

      </div>
    );
  }

  // ========================================
  // INVALID TOKEN
  // ========================================

  if (!tokenValid) {

    return (

      <div className="reset-page">

        <div className="reset-card">

          <div className="reset-error-icon">
            ⚠️
          </div>

          <h1>
            Link non valido
          </h1>

          <p className="reset-description">

            Il link di recupero password
            è scaduto oppure non è valido.

          </p>

          <Link
            to="/forgot-password"
            className="reset-primary-btn"
          >
            Richiedi nuovo reset
          </Link>

        </div>

      </div>
    );
  }

  // ========================================
  // PAGE
  // ========================================

  return (

    <div className="reset-page">

      <form
        className="reset-card"
        onSubmit={handleSubmit}
      >

        {/* ========================================
            HEADER
        ======================================== */}

        <div className="reset-header">

          <img
            src={logo}
            alt="Industrial Monitoring"
            className="reset-logo"
          />

          <h1>
            Nuova Password
          </h1>

          <p className="reset-description">

            Inserisci una nuova password
            sicura per il tuo account.

          </p>

        </div>

        {/* ========================================
            SUCCESS
        ======================================== */}

        {success && (

          <div className="reset-success">

            {success}

          </div>
        )}

        {/* ========================================
            ERROR
        ======================================== */}

        {error && (

          <div className="reset-error">

            {error}

          </div>
        )}

        {/* ========================================
            PASSWORD
        ======================================== */}

        <div className="reset-field">

          <label>
            Nuova Password
          </label>

          <div className="password-wrapper">

            <input
              type={
                showPassword
                  ? "text"
                  : "password"
              }

              placeholder="
Inserisci nuova password
"

              value={password}

              onChange={
                handlePasswordChange
              }

              disabled={loading}
            />

            <button
              type="button"
              className="toggle-password"
              onClick={() =>
                setShowPassword(
                  !showPassword
                )
              }
            >
              {
                showPassword
                  ? "🙈"
                  : "👁️"
              }
            </button>

          </div>

          {password && (

            <>

              <div className="password-strength">

                <div
                  className={`password-strength-bar strength-${passwordStrength}`}
                />

              </div>

              <p className="password-strength-text">

                Sicurezza password:

                <strong>
                  {" "}
                  {getStrengthText()}
                </strong>

              </p>

            </>
          )}

        </div>

        {/* ========================================
            CONFIRM PASSWORD
        ======================================== */}

        <div className="reset-field">

          <label>
            Conferma Password
          </label>

          <div className="password-wrapper">

            <input
              type={
                showConfirmPassword
                  ? "text"
                  : "password"
              }

              placeholder="
Conferma password
"

              value={confirmPassword}

              onChange={(e) =>
                setConfirmPassword(
                  e.target.value
                )
              }

              disabled={loading}
            />

            <button
              type="button"
              className="toggle-password"
              onClick={() =>
                setShowConfirmPassword(
                  !showConfirmPassword
                )
              }
            >
              {
                showConfirmPassword
                  ? "🙈"
                  : "👁️"
              }
            </button>

          </div>

        </div>

        {/* ========================================
            SECURITY INFO
        ======================================== */}

        <div className="reset-security-box">

          🔒 Il link di recupero è valido
          per 15 minuti.

        </div>

        {/* ========================================
            SUBMIT
        ======================================== */}

        <button
          type="submit"
          className="reset-submit-btn"
          disabled={loading}
        >

          {
            loading
              ? "Aggiornamento..."
              : "Aggiorna Password"
          }

        </button>

        {/* ========================================
            FOOTER
        ======================================== */}

        <div className="reset-footer">

          <Link to="/login">

            Torna al login

          </Link>

        </div>

      </form>

    </div>
  );
}