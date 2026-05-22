import React from "react";

import "./LoadingLogo.css";

import logo from "../../assets/Logo Sistemi-Energetici-for_Loading.png";

export default function LoadingLogo({

  message = "Caricamento in corso...",

  fullscreen = true

}) {

  return (

    <div
      className={
        fullscreen
          ? "loading-container fullscreen"
          : "loading-container"
      }
    >

      {/* ========================================
          BACKGROUND EFFECTS
      ======================================== */}

      <div className="loading-bg-grid" />

      <div className="loading-bg-glow loading-glow-1" />

      <div className="loading-bg-glow loading-glow-2" />

      {/* ========================================
          MAIN CONTENT
      ======================================== */}

      <div className="logo-wrapper">

        {/* OUTER RING */}

        <div className="ring ring-1" />

        <div className="ring ring-2" />

        {/* LOGO */}

        <img
          src={logo}
          alt="Loading Logo Sistemi Energetici"
          className="logo"
        />

        {/* LOADING TEXT */}

        <div className="loading-message">
          {message}
        </div>

        {/* LOADING DOTS */}

        <div className="loading-dots">

          <span />
          <span />
          <span />

        </div>

      </div>

    </div>
  );
}