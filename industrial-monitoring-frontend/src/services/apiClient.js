import { broadcastSystemStatus } from "../utils/systemStatus";

const API_BASE_URL = "http://localhost:5090/api";

export async function apiGet(path) {
    try {
        const response = await fetch(`${API_BASE_URL}${path}`);

        if (!response.ok) {
            broadcastSystemStatus(false);
            throw new Error(`GET ${path} failed with status ${response.status}`);
        }

        const data = await response.json();
        broadcastSystemStatus(true);
        return data;
    } catch (error) {
        broadcastSystemStatus(false);
        throw error;
    }
}

export function buildQueryString(params) {
    const searchParams = new URLSearchParams();

    Object.entries(params).forEach(([key, value]) => {
        if (value !== undefined && value !== null && value !== "") {
            searchParams.append(key, value);
        }
    });

    const queryString = searchParams.toString();
    return queryString ? `?${queryString}` : "";
}

export async function apiFetch(path, options = {}) {
    try {
        const response = await fetch(`${API_BASE_URL}${path}`, {
            headers: {
                "Content-Type": "application/json",
                ...(options.headers || {})
            },
            ...options
        });

        if (!response.ok) {
            broadcastSystemStatus(false);
        } else {
            broadcastSystemStatus(true);
        }

        return response;
    } catch (error) {
        broadcastSystemStatus(false);
        throw error;
    }
}