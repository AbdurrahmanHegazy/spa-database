function Topbar({ isSystemOnline }) {
    return (
        <header className="topbar">
            <div>
                <h1 className="topbar-title">Industrial Monitoring</h1>
                <p className="topbar-subtitle">Real-time operations dashboard</p>
            </div>

            <div className="status-indicator">
                <span className={`status-dot ${isSystemOnline ? "online" : "offline"}`}></span>
                <span>{isSystemOnline ? "System Online" : "System Offline"}</span>
            </div>
        </header>
    );
}

export default Topbar;