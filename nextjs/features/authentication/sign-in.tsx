"use client";
import { ArrowRight } from "lucide-react";
import Link from "next/link";
import { useState, type FormEvent } from "react";
import { type Actor } from "@/shared/types/actor";
import { api, message } from "@/shared/api/client";
import { AccountFrame, PasswordField } from "@/shared/layout/account-frame";
import { Notice } from "@/shared/components/elements";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
export function SignIn({ onLogin, initial }: { onLogin: (actor: Actor) => void; initial: string }) {
  const [pending, setPending] = useState(false);
  const [error, setError] = useState(initial);
  async function signIn(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const values = new FormData(event.currentTarget);
    setPending(true);
    setError("");
    try {
      onLogin(await api<Actor>("admin/auth/login", { method: "POST", body: {
        username: values.get("username"), password: values.get("password"),
      } }));
    } catch (error) { setError(message(error)); }
    finally { setPending(false); }
  }
  return <AccountFrame>
    <div className="account-heading"><h1>Sign in</h1></div>
    {error && <Notice>{error}</Notice>}
    <form className="form-stack account-form" onSubmit={signIn}>
      <div className="form-field">
        <label htmlFor="sign-in-user">Email or username</label>
        <Input id="sign-in-user" name="username" autoComplete="username" required maxLength={120} />
      </div>
      <PasswordField />
      <Button type="submit" className="button primary account-submit" disabled={pending}>
        {pending ? "Signing in…" : "Sign in"} <ArrowRight size={17} />
      </Button>
    </form>
    <div className="account-footer"><span>New merchant?</span> <Link href="/register" className="link-button">Register your shop <ArrowRight size={15} /></Link></div>
  </AccountFrame>;
}
