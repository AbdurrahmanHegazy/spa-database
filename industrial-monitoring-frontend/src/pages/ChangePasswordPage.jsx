import { useState } from "react";

function ChangePasswordPage()
{
    const [currentPassword, setCurrentPassword] =
        useState("");

    const [newPassword, setNewPassword] =
        useState("");

    const [confirmPassword,
        setConfirmPassword] =
        useState("");

    const [error, setError] =
        useState("");

    const [success, setSuccess] =
        useState("");

    const [loading, setLoading] =
        useState(false);

    const handleChangePassword =
        async () =>
    {
        setError("");

        setSuccess("");

        if (
            newPassword !==
            confirmPassword
        )
        {
            setError(
                "Le password non coincidono"
            );

            return;
        }

        if (newPassword.length < 8)
        {
            setError(
                "Password troppo corta"
            );

            return;
        }

        try
        {
            setLoading(true);

            const response =
                await fetch(
                    "http://localhost:5090/api/auth/change-password",
                    {
                        method: "POST",

                        headers:
                        {
                            "Content-Type":
                                "application/json",
                            "Authorization": `Bearer ${localStorage.getItem("accessToken")}`,
                        },

                        body: JSON.stringify({
                            currentPassword,
                            newPassword,
                        }),
                    }
                );

            if (!response.ok)
            {
                throw new Error();
            }

            setSuccess(
                "Password aggiornata con successo"
            );

            setTimeout(() =>
            {
                window.location.href =
                    "/login";
            }, 2000);
        }
        catch
        {
            setError(
                "Errore cambio password"
            );
        }

        setLoading(false);
    };

    return (
        <div
            className="
            min-h-screen
            flex
            items-center
            justify-center
            bg-gray-100"
        >
            <div
                className="
                bg-white
                p-10
                rounded-xl
                shadow-xl
                w-[400px]"
            >
                <h1
                    className="
                    text-3xl
                    font-bold
                    mb-6
                    text-center"
                >
                    Primo Accesso
                </h1>

                <p
                    className="
                    text-gray-600
                    mb-6
                    text-center"
                >
                    Devi cambiare
                    la password temporanea
                </p>

                {error && (
                    <div
                        className="
                        bg-red-100
                        text-red-600
                        p-3
                        rounded-lg
                        mb-4"
                    >
                        {error}
                    </div>
                )}

                {success && (
                    <div
                        className="
                        bg-green-100
                        text-green-600
                        p-3
                        rounded-lg
                        mb-4"
                    >
                        {success}
                    </div>
                )}

                <input
                    type="password"
                    placeholder="Password Attuale"
                    value={currentPassword}
                    onChange={(e) =>
                        setCurrentPassword(
                            e.target.value
                        )
                    }
                    className="
                    w-full
                    border
                    p-3
                    rounded-lg
                    mb-4"
                />

                <input
                    type="password"
                    placeholder="Nuova Password"
                    value={newPassword}
                    onChange={(e) =>
                        setNewPassword(
                            e.target.value
                        )
                    }
                    className="
                    w-full
                    border
                    p-3
                    rounded-lg
                    mb-4"
                />

                <input
                    type="password"
                    placeholder="Conferma Password"
                    value={confirmPassword}
                    onChange={(e) =>
                        setConfirmPassword(
                            e.target.value
                        )
                    }
                    className="
                    w-full
                    border
                    p-3
                    rounded-lg
                    mb-6"
                />

                <button
                    onClick={
                        handleChangePassword
                    }
                    disabled={loading}
                    className="
                    w-full
                    bg-blue-600
                    text-white
                    p-3
                    rounded-lg
                    hover:bg-blue-700"
                >
                    {
                        loading
                        ? "Aggiornamento..."
                        : "Aggiorna Password"
                    }
                </button>
            </div>
        </div>
    );
}

export default ChangePasswordPage;