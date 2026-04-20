"use client";

import { useEffect, useState } from "react";
import { apiFetch } from "@/lib/api";

type Product = { id: string; name: string; price: number };

export default function ProductsPage() {
  const [products, setProducts] = useState<Product[]>([]);
  const [name, setName] = useState("");
  const [price, setPrice] = useState("99.99");
  const [status, setStatus] = useState("");

  async function refresh() {
    const list = await apiFetch<Product[]>("/products/api/products");
    setProducts(list);
  }

  useEffect(() => {
    refresh().catch((e) => setStatus(e.message));
  }, []);

  async function create() {
    setStatus("Creating...");
    try {
      await apiFetch<Product>("/products/api/products", {
        method: "POST",
        body: JSON.stringify({ name, price: Number(price) }),
      });
      setName("");
      await refresh();
      setStatus("Created (and published ProductCreated event).");
    } catch (e: any) {
      setStatus(e?.message ?? "Create failed");
    }
  }

  return (
    <section className="rounded-2xl border border-zinc-800 bg-zinc-900/40 p-8">
      <h1 className="text-xl font-semibold">Products</h1>
      <p className="mt-2 text-sm text-zinc-300">
        Reads and writes to Product Service through the API Gateway.
      </p>

      <div className="mt-6 grid gap-4 md:grid-cols-3">
        <label className="grid gap-2 text-sm md:col-span-2">
          Name
          <input
            className="rounded-lg border border-zinc-800 bg-zinc-950 px-3 py-2"
            value={name}
            onChange={(e) => setName(e.target.value)}
            placeholder="New product name"
          />
        </label>
        <label className="grid gap-2 text-sm">
          Price
          <input
            className="rounded-lg border border-zinc-800 bg-zinc-950 px-3 py-2"
            value={price}
            onChange={(e) => setPrice(e.target.value)}
          />
        </label>
      </div>

      <div className="mt-4 flex gap-3">
        <button
          onClick={create}
          className="rounded-lg bg-white px-4 py-2 text-sm font-medium text-zinc-950"
        >
          Create
        </button>
        <button
          onClick={() => refresh().catch((e) => setStatus(e.message))}
          className="rounded-lg border border-zinc-700 px-4 py-2 text-sm text-zinc-200"
        >
          Refresh
        </button>
      </div>

      {status ? <div className="mt-4 text-sm text-zinc-400">{status}</div> : null}

      <div className="mt-6 overflow-hidden rounded-xl border border-zinc-800">
        <table className="w-full text-left text-sm">
          <thead className="bg-zinc-950/60 text-zinc-300">
            <tr>
              <th className="px-4 py-3">Name</th>
              <th className="px-4 py-3">Price</th>
              <th className="px-4 py-3">Id</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-zinc-800">
            {products.map((p) => (
              <tr key={p.id} className="bg-zinc-900/10">
                <td className="px-4 py-3">{p.name}</td>
                <td className="px-4 py-3">${p.price.toFixed(2)}</td>
                <td className="px-4 py-3 font-mono text-xs text-zinc-400">
                  {p.id}
                </td>
              </tr>
            ))}
            {products.length === 0 ? (
              <tr>
                <td className="px-4 py-6 text-zinc-400" colSpan={3}>
                  No products yet.
                </td>
              </tr>
            ) : null}
          </tbody>
        </table>
      </div>
    </section>
  );
}

