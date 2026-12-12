// This file defines the root HTML layout, metadata, language hint, and the shared website-style Tailwind/shadcn global theme.
import type { Metadata } from "next";
import type { ReactNode } from "react";
import "./globals.css";

export const metadata: Metadata = {
  title: "Local Qwen AI Avatar",
  description:
    "Text-driven local Qwen 4B avatar with LLamaSharp, Kokoro, ASP.NET Core, and Next.js",
};

export default function RootLayout({ children }: Readonly<{ children: ReactNode }>) {
  return (
    <html lang="en">
      <body>{children}</body>
    </html>
  );
}
