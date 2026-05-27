import { createBrowserRouter, Navigate } from "react-router-dom";
import AppLayout from "../components/layout/AppLayout";
import DashboardPage from "../pages/DashboardPage";
import MonitoringPage from "../pages/MonitoringPage";
import TrendsPage from "../pages/TrendsPage";
import AlertsPage from "../pages/AlertsPage";
import TagDetailsPage from "../pages/TagDetailsPage";
import NotFoundPage from "../pages/NotFoundPage";
import OpcUaExplorerPage from "../pages/OpcUaExplorerPage";
import LoginPage from "../pages/LoginPageEnterprise";
import ForgotPasswordPage from "../pages/ForgotPasswordPage";
import ResetPasswordPage from "../pages/ResetPasswordPage";
import ChangePasswordPage from "../pages/ChangePasswordPage";
import UserPage from "../pages/UserPage";
import { isAuthenticated } from "../services/AuthService";
import EnergyCalculationPage from "../pages/EnergyCalculationPage";

111111111111111111

function ProtectedRoute({ children }) {
    if (!isAuthenticated()) {
        return <Navigate to="/login" replace />;
    }

    return children;
}

const appRouter = createBrowserRouter([
    {
        path: "/login",
        element: <LoginPage />,
    },
    {
        path: "/forgot-password",
        element: <ForgotPasswordPage />,
    },
    {
        path: "/reset-password",
        element: <ResetPasswordPage />,
    },
    {
        path: "/change-password",
        element: <ChangePasswordPage />,
    },
    {
        path: "/",
        element: (
            <ProtectedRoute>
                <AppLayout />
            </ProtectedRoute>
        ),
        children: [
            {
                index: true,
                element: <DashboardPage />,
            },
            {
                path: "monitoring",
                element: <MonitoringPage />,
            },
            {
                path: "trends",
                element: <TrendsPage />,
            },
            {
                path: "alerts",
                element: <AlertsPage />,
            },
            {
                path: "tags/:tagId",
                element: <TagDetailsPage />,
            },
            {
                path: "opcua-explorer",
                element: <OpcUaExplorerPage />,
            },
            {
                path: "energy-calculation",
                element: <EnergyCalculationPage />,
            },
            {
                path: "user",
                element: <UserPage />,
            },
        ],
    },
    {
        path: "*",
        element: <NotFoundPage />,
    },
]);

export default appRouter;