import type { Metadata } from "next";
import { Providers } from "@/components/providers";
import "./globals.css";

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || "http://localhost:3000";

export const metadata: Metadata = {
  metadataBase: new URL(siteUrl),
  title: {
    default: "ScreenScout — Cheapest Movie Tickets & Live Showtimes in Lagos",
    template: "%s",
  },
  description:
    "Find available movie tickets, compare real cinema prices in Naira (₦), and check showtimes across Lagos cinemas.",
  icons: {
    icon: [
      { url: "/icon.svg", type: "image/svg+xml" },
      { url: "/icon-192.png", sizes: "192x192", type: "image/png" },
      { url: "/icon-512.png", sizes: "512x512", type: "image/png" },
    ],
    apple: [{ url: "/apple-touch-icon.png", sizes: "180x180", type: "image/png" }],
  },
  appleWebApp: {
    capable: true,
    title: "ScreenScout",
    statusBarStyle: "default",
  },
  openGraph: {
    title: "ScreenScout — Lagos Cinema Ticket Finder",
    description:
      "Compare live movie showtimes, Naira ticket prices, availability, and Lagos traffic corridors before you book.",
    type: "website",
    locale: "en_NG",
  },
  twitter: {
    card: "summary",
    title: "ScreenScout — Lagos Cinema Ticket Finder",
    description:
      "Compare live movie showtimes, Naira prices, and availability across Lagos cinemas.",
  },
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
