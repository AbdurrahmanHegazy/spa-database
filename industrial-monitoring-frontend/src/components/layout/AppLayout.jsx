import { Outlet } from "react-router-dom";
import Sidebar from "./Sidebar";
import Topbar from "./Topbar";
import { useEffect, useState } from "react";

function AppLayout() {
    const [isSystemOnline, setIsSystemOnline] = useState(true);

    useEffect(() => {
        function handleSystemStatusChange(event) {
            setIsSystemOnline(event.detail.isOnline);
        }

        window.addEventListener("system-status-change", handleSystemStatusChange);

        return () => {
            window.removeEventListener("system-status-change", handleSystemStatusChange);
        };
    }, []);

    return (
        <div className="layout-shell">
            <Sidebar />

            <div className="layout-main">
                <Topbar isSystemOnline={isSystemOnline} />

                <main className="layout-content">
                    <Outlet />
                </main>
            </div>
        </div>
    );
}

export default AppLayout;