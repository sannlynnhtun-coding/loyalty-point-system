"use client";
import { useEffect, useState, type ReactNode } from "react";
import { type Actor } from "@/shared/types/actor";
import { api, message, RequestError } from "@/shared/api/client";
import { AccountFrame } from "@/shared/layout/account-frame";
import { Busy } from "@/shared/components/elements";
import { SignIn } from "./sign-in";
export function SessionBoundary({ children }: { children: (actor: Actor, endSession: (reason?: string) => void) => ReactNode }) {
  const [actor, setActor] = useState<Actor | null | undefined>(undefined);
  const [sessionError, setSessionError] = useState("");
  useEffect(() => {
    const controller = new AbortController();
    api<Actor>("admin/auth/me", { signal: controller.signal }).then(setActor).catch(error => {
      if (controller.signal.aborted) return;
      if (!(error instanceof RequestError && error.status === 401)) setSessionError(message(error));
      setActor(null);
    });
    return () => controller.abort();
  }, []);

  if (actor === undefined) return <AccountFrame><Busy /></AccountFrame>;
  if (!actor) return <SignIn initial={sessionError} onLogin={setActor} />;
  return children(actor, (reason = "") => { setSessionError(reason); setActor(null); });
}
