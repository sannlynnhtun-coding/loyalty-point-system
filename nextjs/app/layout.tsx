import type { Metadata } from "next";
import "@fontsource-variable/manrope";
import "./globals.css";

export const metadata: Metadata = {
  title: "Loyalty Desk",
  description: "Manage customer points, rewards and loyalty integrations.",
  icons: { icon: { url: "/loyaltydesk-tab.png", type: "image/png", sizes: "32x32" } },
  robots: { index: false, follow: false },
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return <html lang="en"><body>{children}</body></html>;
}
