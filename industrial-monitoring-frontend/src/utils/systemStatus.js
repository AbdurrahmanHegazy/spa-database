export function broadcastSystemStatus(isOnline) {
    window.dispatchEvent(
        new CustomEvent("system-status-change", {
            detail: { isOnline },
        })
    );
}