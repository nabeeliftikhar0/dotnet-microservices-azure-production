export default function Home() {
  return (
    <section className="rounded-2xl border border-zinc-800 bg-zinc-900/40 p-8">
      <h1 className="text-2xl font-semibold tracking-tight">
        .NET 8 Microservices (Production-Leaning)
      </h1>
      <p className="mt-3 max-w-2xl text-sm leading-6 text-zinc-300">
        This dashboard consumes the API Gateway and demonstrates auth, product,
        and order flows across independently deployed services.
      </p>

      <div className="mt-6 grid gap-4 md:grid-cols-3">
        <a
          href="/auth"
          className="rounded-xl border border-zinc-800 bg-zinc-950/50 p-5 hover:bg-zinc-950"
        >
          <div className="text-sm font-medium">Auth</div>
          <div className="mt-1 text-xs text-zinc-400">
            Register and store a demo session
          </div>
        </a>
        <a
          href="/products"
          className="rounded-xl border border-zinc-800 bg-zinc-950/50 p-5 hover:bg-zinc-950"
        >
          <div className="text-sm font-medium">Products</div>
          <div className="mt-1 text-xs text-zinc-400">
            Browse and create products
          </div>
        </a>
        <a
          href="/orders"
          className="rounded-xl border border-zinc-800 bg-zinc-950/50 p-5 hover:bg-zinc-950"
        >
          <div className="text-sm font-medium">Orders</div>
          <div className="mt-1 text-xs text-zinc-400">
            Place an order and publish events
          </div>
        </a>
      </div>
    </section>
  );
}
