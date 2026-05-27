import React, { useEffect, useMemo, useState } from "react";
import PageStateWrapper from "../components/ui/PageStateWrapper";
import SectionCard from "../components/ui/SectionCard";

import {
    getUsers,
    createUser,
    updateUser,
    deleteUser
} from "../services/userService";

import "../styles/users.css";

export default function UserPage() {
    const [users, setUsers] = useState([]);
    const [username, setUsername] = useState("");
    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");
    const [role, setRole] = useState("Operator");
    const [editingUser, setEditingUser] = useState(null);
    const [editUsername, setEditUsername] = useState("");
    const [editEmail, setEditEmail] = useState("");
    const [editRole, setEditRole] = useState("Operator");
    const [editPassword, setEditPassword] = useState("");
    const [loading, setLoading] = useState(true);
    const [submitting, setSubmitting] = useState(false);
    const [error, setError] = useState("");
    const [successMessage, setSuccessMessage] = useState("");
    const [search, setSearch] = useState("");
    const [deleteTargetId, setDeleteTargetId] = useState(null);
    const [formError, setFormError] = useState("");

    const loadUsers = async () => {
        setLoading(true);
        setError("");

        try {
            const data = await getUsers();
            setUsers(Array.isArray(data) ? data : []);
        } catch (err) {
            console.error(err);
            setError(err.message || "Errore durante il caricamento utenti");
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadUsers();
    }, []);

    useEffect(() => {
        if (!successMessage) {
            return;
        }

        const timeout = setTimeout(() => {
            setSuccessMessage("");
        }, 3000);

        return () => clearTimeout(timeout);
    }, [successMessage]);

    const resetCreateForm = () => {
        setUsername("");
        setEmail("");
        setPassword("");
        setRole("Operator");
    };

    const validateCreateForm = () => {
        setFormError("");

        if (!username.trim()) {
            setFormError("Inserisci username");
            return false;
        }

        if (!email.trim()) {
            setFormError("Inserisci email");
            return false;
        }

        if (!password.trim()) {
            setFormError("Inserisci password");
            return false;
        }

        return true;
    };

    const handleCreate = async () => {
        setError("");
        setFormError("");

        if (!validateCreateForm()) {
            return;
        }

        setSubmitting(true);

        try {
            await createUser({
                username,
                email,
                password,
                role
            });

            setSuccessMessage("Utente creato correttamente");
            resetCreateForm();
            await loadUsers();
        } catch (err) {
            console.error(err);
            setError(err.message || "Errore durante la creazione utente");
        } finally {
            setSubmitting(false);
        }
    };

    const handleEdit = (user) => {
        setEditingUser(user);
        setEditUsername(user.username || "");
        setEditEmail(user.email || "");
        setEditRole(user.role || "Operator");
        setEditPassword("");

        window.scrollTo({
            top: 0,
            behavior: "smooth"
        });
    };

    const handleCancelEdit = () => {
        setEditingUser(null);
        setEditUsername("");
        setEditEmail("");
        setEditRole("Operator");
        setEditPassword("");
    };

    const handleUpdate = async () => {
        if (!editingUser) {
            return;
        }

        setSubmitting(true);
        setError("");

        try {
            const payload = {
                username: editUsername,
                email: editEmail,
                role: editRole
            };

            if (editPassword.trim()) {
                payload.password = editPassword;
            }

            await updateUser(editingUser.id, payload);

            setSuccessMessage("Utente aggiornato correttamente");
            handleCancelEdit();
            await loadUsers();
        } catch (err) {
            console.error(err);
            setError(err.message || "Errore durante aggiornamento utente");
        } finally {
            setSubmitting(false);
        }
    };

    const handleDelete = async (id) => {
        setDeleteTargetId(id);
    };

    const confirmDelete = async () => {
        if (!deleteTargetId) {
            return;
        }

        setSubmitting(true);
        setError("");

        try {
            await deleteUser(deleteTargetId);
            setSuccessMessage("Utente eliminato");
            setDeleteTargetId(null);
            await loadUsers();
        } catch (err) {
            console.error(err);
            setError(err.message || "Errore durante eliminazione utente");
        } finally {
            setSubmitting(false);
        }
    };

    const filteredUsers = useMemo(() => {
        return users.filter((user) => {
            const usernameMatch = user.username
                ?.toLowerCase()
                .includes(search.toLowerCase());

            const emailMatch = user.email
                ?.toLowerCase()
                .includes(search.toLowerCase());

            return usernameMatch || emailMatch;
        });
    }, [users, search]);

    return (
        <PageStateWrapper
            isLoading={loading}
            errorMessage={error}
            isEmpty={!loading && users.length === 0}
            loadingTitle="Caricamento utenti..."
            loadingMessage="Recupero utenti dal server"
            errorTitle="Errore utenti"
            emptyTitle="Nessun utente trovato"
            emptyMessage="Crea il primo account"
        >
            <div className="user-page">
                <div className="dashboard-header user-header">
                    <div>
                        <h1 className="section-card-title">Gestione Utenti</h1>
                        <p className="topbar-subtitle">
                            Gestisci accessi, ruoli e sicurezza del sistema industriale.
                        </p>
                    </div>
                </div>
                {deleteTargetId && (
                    <div className="delete-toast">
                        <span>Vuoi eliminare questo utente?</span>

                        <div className="delete-toast-actions">
                            <button onClick={confirmDelete} disabled={submitting}>
                                Elimina
                            </button>

                            <button onClick={() => setDeleteTargetId(null)} disabled={submitting}>
                                Annulla
                            </button>
                        </div>
                    </div>
                )}

                {successMessage && (
                    <div className="success-alert">
                        {successMessage}
                    </div>
                )}

                <SectionCard
                    className="enterprise-card"
                    title={editingUser ? "Modifica Utente" : "Nuovo Utente"}
                    badge={editingUser ? "Modifica" : "Nuovo"}
                >
                  {formError && (
                      <div className="form-error-alert">
                          {formError}
                      </div>
                  )}
                    <div className="user-form-grid">
                        <div className="user-form-field">
                            <label>Username</label>
                            <input
                                className="enterprise-input"
                                type="text"
                                value={editingUser ? editUsername : username}
                                onChange={(e) =>
                                    editingUser
                                        ? setEditUsername(e.target.value)
                                        : setUsername(e.target.value)
                                }
                                disabled={submitting}
                            />
                        </div>

                        <div className="user-form-field">
                            <label>Email</label>
                            <input
                                className="enterprise-input"
                                type="email"
                                value={editingUser ? editEmail : email}
                                onChange={(e) =>
                                    editingUser
                                        ? setEditEmail(e.target.value)
                                        : setEmail(e.target.value)
                                }
                                disabled={submitting}
                            />
                        </div>

                        <div className="user-form-field">
                            <label>{editingUser ? "Nuova Password" : "Password"}</label>
                            <input
                                className="enterprise-input"
                                type="password"
                                value={editingUser ? editPassword : password}
                                onChange={(e) =>
                                    editingUser
                                        ? setEditPassword(e.target.value)
                                        : setPassword(e.target.value)
                                }
                                placeholder={
                                    editingUser
                                        ? "Lascia vuoto per non modificare"
                                        : "Inserisci password"
                                }
                                disabled={submitting}
                            />
                        </div>

                        <div className="user-form-field">
                            <label>Ruolo</label>
                            <select
                                className="enterprise-select"
                                value={editingUser ? editRole : role}
                                onChange={(e) =>
                                    editingUser
                                        ? setEditRole(e.target.value)
                                        : setRole(e.target.value)
                                }
                                disabled={submitting}
                            >
                                <option>Admin</option>
                                <option>Operator</option>
                                <option>Viewer</option>
                                <option>Engineer</option>
                            </select>
                        </div>
                    </div>

                    <div className="user-form-actions">
                        {editingUser ? (
                            <>
                                <button
                                    className="action-button save"
                                    onClick={handleUpdate}
                                    disabled={submitting}
                                >
                                    Salva modifiche
                                </button>

                                <button
                                    className="action-button cancel"
                                    onClick={handleCancelEdit}
                                    disabled={submitting}
                                >
                                    Annulla
                                </button>
                            </>
                        ) : (
                            <button
                                className="primary-btn"
                                onClick={handleCreate}
                                disabled={submitting}
                            >
                                {submitting ? "Creazione..." : "Crea Utente"}
                            </button>
                        )}
                    </div>
                </SectionCard>

                <SectionCard
                    title="Utenti Registrati"
                    badge={`${filteredUsers.length} account`}
                >
                    <div className="users-toolbar">
                        <input
                            className="enterprise-input user-search-input"
                            type="text"
                            placeholder="Cerca utente o email..."
                            value={search}
                            onChange={(e) => setSearch(e.target.value)}
                        />
                    </div>

                    <div className="user-table-wrapper">
                        <table className="enterprise-table">
                            <thead>
                                <tr>
                                    <th>ID</th>
                                    <th>Username</th>
                                    <th>Email</th>
                                    <th>Ruolo</th>
                                    <th className="text-right">Azioni</th>
                                </tr>
                            </thead>

                            <tbody>
                                {filteredUsers.map((user) => (
                                    <tr key={user.id}>
                                        <td>{user.id}</td>
                                        <td>{user.username}</td>
                                        <td>{user.email || "-"}</td>
                                        <td>
                                            <span className={`role-badge ${user.role?.toLowerCase()}`}>
                                                {user.role}
                                            </span>
                                        </td>
                                        <td>
                                            <div className="table-actions">
                                                <button
                                                    className="primary-btn"
                                                    onClick={() => handleEdit(user)}
                                                    disabled={submitting}
                                                >
                                                    Modifica
                                                </button>

                                                <button
                                                    className="delete-btn"
                                                    onClick={() => handleDelete(user.id)}
                                                    disabled={submitting}
                                                >
                                                    Elimina
                                                </button>
                                            </div>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                </SectionCard>
            </div>
        </PageStateWrapper>
    );
}