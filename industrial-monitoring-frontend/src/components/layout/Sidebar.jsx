import { NavLink, useNavigate } from "react-router-dom";

const navItems = [
    { label: "Dashboard", path: "/" },
    { label: "Monitoring", path: "/monitoring" },
    { label: "Trends", path: "/trends" },
    { label: "Alerts", path: "/alerts" },
    { label: "OPC UA Explorer", path: "/opcua-explorer" },
];

function Sidebar() {
    const navigate = useNavigate();

    function handleLogout() {
        localStorage.removeItem("accessToken");
        localStorage.removeItem("refreshToken");
        navigate("/login");
    }

    return (
        <aside className="sidebar">
            <div className="sidebar-brand">
                <h2>IndMon</h2>
                <span>Industrial Monitoring</span>
            </div>

            <nav className="sidebar-nav">
                {navItems.map((item) => (
                    <NavLink
                        key={item.path}
                        to={item.path}
                        className={({ isActive }) =>
                            isActive ? "sidebar-link active" : "sidebar-link"
                        }
                    >
                        {item.label}
                    </NavLink>
                ))}
            </nav>

            <button className="sidebar-logout-button" onClick={handleLogout}>
                Logout
            </button>
        </aside>
    );
}



export default Sidebar;