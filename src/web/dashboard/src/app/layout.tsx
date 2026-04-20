import "./globals.css";

export const metadata = {
  title: "Microservices Dashboard",
  description: ".NET 8 microservices + API Gateway dashboard",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="en" className="h-full antialiased">
      <body className="min-h-full bg-zinc-950 text-zinc-50">
        <div className="mx-auto flex min-h-screen w-full max-w-6xl flex-col px-6">
          <header className="flex items-center justify-between py-6">
            <div className="text-lg font-semibold tracking-tight">
              Microservices Dashboard
            </div>
            <nav className="flex gap-4 text-sm text-zinc-300">
              <a className="hover:text-white" href="/">
                Home
              </a>
              <a className="hover:text-white" href="/auth">
                Auth
              </a>
              <a className="hover:text-white" href="/products">
                Products
              </a>
              <a className="hover:text-white" href="/orders">
                Orders
              </a>
            </nav>
          </header>
          <main className="flex-1 pb-12">{children}</main>
          <footer className="py-8 text-xs text-zinc-500">
            Talks to API Gateway at{" "}
            <span className="text-zinc-300">NEXT_PUBLIC_API_BASE_URL</span>
          </footer>
        </div>
      </body>
    </html>
  );
}
