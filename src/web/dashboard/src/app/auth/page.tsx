"use client";

import { useMemo, useState } from "react";
import { apiFetch } from "@/lib/api";
import { clearUserId, getUserId, setUserId } from "@/lib/session";

type RegisterResponse = { userId: string };

export default function AuthPage() {
  const [email, setEmail] = useState("demo@example.com");
  const [password, setPassword] = useState("Password123!");
  const [status, setStatus] = useState<string>("");
  const currentUserId = useMemo(() => {
    if (typeof window === "undefined") return null;
    return getUserId();
  }, []);

  async function register() {
    setStatus("Registering...");
    try {
      const res = await apiFetch<RegisterResponse>("/identity/api/auth/register", {
        method: "POST",
        body: JSON.stringify({ email, password }),
      });
      setUserId(res.userId);
      setStatus(`Registered as ${res.userId}`);
    } catch (e: any) {
      setStatus(e?.message ?? "Register failed");
    }
  }

  function logout() {
    clearUserId();
    setStatus("Cleared demo session");
  }

  return (
    <section className="rounded-2xl border border-zinc-800 bg-zinc-900/40 p-8">
      <h1 className="text-xl font-semibold">Auth (demo)</h1>
      <p className="mt-2 text-sm text-zinc-300">
        Uses Identity Service via the API Gateway. This demo stores the returned{" "}
        <span className="font-mono">userId</span> locally.
      </p>

      <div className="mt-6 grid gap-4 md:grid-cols-2">
        <label className="grid gap-2 text-sm">
          Email
          <input
            className="rounded-lg border border-zinc-800 bg-zinc-950 px-3 py-2"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
          />
        </label>
        <label className="grid gap-2 text-sm">
          Password
          <input
            className="rounded-lg border border-zinc-800 bg-zinc-950 px-3 py-2"
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </label>
      </div>

      <div className="mt-6 flex flex-wrap gap-3">
        <button
          onClick={register}
          className="rounded-lg bg-white px-4 py-2 text-sm font-medium text-zinc-950"
        >
          Register
        </button>
        <button
          onClick={logout}
          className="rounded-lg border border-zinc-700 px-4 py-2 text-sm text-zinc-200"
        >
          Clear session
        </button>
      </div>

      <div className="mt-6 rounded-xl border border-zinc-800 bg-zinc-950/60 p-4 text-sm">
        <div className="text-zinc-300">
          Current stored userId:{" "}
          <span className="font-mono text-white">
            {currentUserId ?? "(none)"}
          </span>
        </div>
        {status ? <div className="mt-2 text-zinc-400">{status}</div> : null}
      </div>
    </section>
  );
}

