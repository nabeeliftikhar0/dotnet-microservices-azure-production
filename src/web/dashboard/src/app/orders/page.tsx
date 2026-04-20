"use client";

import { useEffect, useMemo, useState } from "react";
import { apiFetch } from "@/lib/api";
import { getUserId } from "@/lib/session";

type Product = { id: string; name: string; price: number };
type Order = {
  orderId: string;
  userId: string;
  total: number;
  status: string;
  createdAtUtc: string;
};

export default function OrdersPage() {
  const userId = useMemo(() => (typeof window === "undefined" ? null : getUserId()), []);
  const [products, setProducts] = useState<Product[]>([]);
  const [orders, setOrders] = useState<Order[]>([]);
  const [selectedProductId, setSelectedProductId] = useState<string>("");
  const [qty, setQty] = useState("1");
  const [status, setStatus] = useState("");

  async function refresh() {
    const [p, o] = await Promise.all([
      apiFetch<Product[]>("/products/api/products"),
      apiFetch<Order[]>("/orders/api/orders"),
    ]);
    setProducts(p);
    setOrders(o);
    if (!selectedProductId && p[0]) setSelectedProductId(p[0].id);
  }

  useEffect(() => {
    refresh().catch((e) => setStatus(e.message));
  }, []);

  async function placeOrder() {
    if (!userId) {
      setStatus("Please register first on the Auth page (demo userId is required).");
      return;
    }
    const product = products.find((p) => p.id === selectedProductId);
    if (!product) {
      setStatus("Select a product.");
      return;
    }

    setStatus("Placing order...");
    try {
      await apiFetch("/orders/api/orders", {
        method: "POST",
        body: JSON.stringify({
          userId,
          lines: [
            {
              productId: product.id,
              quantity: Number(qty),
              unitPrice: product.price,
            },
          ],
        }),
      });
      await refresh();
      setStatus("Order placed (and published OrderPlaced event).");
    } catch (e: any) {
      setStatus(e?.message ?? "Place order failed");
    }
  }

  return (
    <section className="rounded-2xl border border-zinc-800 bg-zinc-900/40 p-8">
      <h1 className="text-xl font-semibold">Orders</h1>
      <p className="mt-2 text-sm text-zinc-300">
        Places orders through the API Gateway. Order Service also performs a
        downstream readiness check with Polly retry/circuit breaker.
      </p>

      <div className="mt-6 grid gap-4 md:grid-cols-3">
        <label className="grid gap-2 text-sm md:col-span-2">
          Product
          <select
            className="rounded-lg border border-zinc-800 bg-zinc-950 px-3 py-2"
            value={selectedProductId}
            onChange={(e) => setSelectedProductId(e.target.value)}
          >
            {products.map((p) => (
              <option key={p.id} value={p.id}>
                {p.name} (${p.price.toFixed(2)})
              </option>
            ))}
          </select>
        </label>
        <label className="grid gap-2 text-sm">
          Quantity
          <input
            className="rounded-lg border border-zinc-800 bg-zinc-950 px-3 py-2"
            value={qty}
            onChange={(e) => setQty(e.target.value)}
          />
        </label>
      </div>

      <div className="mt-4 flex gap-3">
        <button
          onClick={placeOrder}
          className="rounded-lg bg-white px-4 py-2 text-sm font-medium text-zinc-950"
        >
          Place order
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
              <th className="px-4 py-3">Order</th>
              <th className="px-4 py-3">Status</th>
              <th className="px-4 py-3">Total</th>
              <th className="px-4 py-3">User</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-zinc-800">
            {orders.map((o) => (
              <tr key={o.orderId} className="bg-zinc-900/10">
                <td className="px-4 py-3 font-mono text-xs text-zinc-300">
                  {o.orderId}
                </td>
                <td className="px-4 py-3">{o.status}</td>
                <td className="px-4 py-3">${o.total.toFixed(2)}</td>
                <td className="px-4 py-3 font-mono text-xs text-zinc-400">
                  {o.userId}
                </td>
              </tr>
            ))}
            {orders.length === 0 ? (
              <tr>
                <td className="px-4 py-6 text-zinc-400" colSpan={4}>
                  No orders yet.
                </td>
              </tr>
            ) : null}
          </tbody>
        </table>
      </div>
    </section>
  );
}

