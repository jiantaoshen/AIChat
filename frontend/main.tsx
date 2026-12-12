import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { ChatPanel } from "@/components/ChatPanel";
import "./globals.css";

const root = document.getElementById("root");
if (!root) {
  throw new Error("Missing app root element.");
}

createRoot(root).render(
  <StrictMode>
    <ChatPanel />
  </StrictMode>,
);
