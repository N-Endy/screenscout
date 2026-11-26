import type { Metadata } from "next";
import { Providers } from "@/components/providers";
import "./globals.css";

export const metadata: Metadata = {
  title: "DoomsDay — Cheapest Movie Tickets & Live Showtimes in Lagos",
  description:
    "Find available movie tickets, compare real cinema prices in Naira, and check showtimes across Lagos cinemas.",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="en" className="h-full antialiased">
      <body className="min-h-full bg-zinc-50 text-zinc-950 font-sans flex flex-col">
        <Providers>{children}</Providers>
      </body>
    </html>
  );
}
