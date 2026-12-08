"use client";

import { ArrowRight } from "lucide-react";
import Link from "next/link";
import { type FormEvent, useState } from "react";
import { api, message } from "./client";
import { Brand, Notice } from "./elements";

export function MerchantRegistrationForm() {
  const [submitted, setSubmitted] = useState(false);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState("");

  async function register(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (pending) return;
    const fields = new FormData(event.currentTarget);
    setPending(true);
    setError("");
    try {
      await api("merchants/register", { method: "POST", body: {
        shopName: fields.get("shopName"), email: fields.get("email"), password: fields.get("password"),
      } });
      setSubmitted(true);
    } catch (error) {
      setError(message(error));
    } finally {
      setPending(false);
    }
  }

  return <main className="login-shell"><div className="login-card">
    <Brand />
    <div role={submitted ? "status" : undefined}>
      <h1>{submitted ? "Application submitted" : "Register your shop"}</h1>
      <p className="muted">{submitted
        ? "You can sign in with your email after a platform admin approves your shop."
        : "Apply for a merchant account. A platform admin will review your application before you can sign in."}</p>
    </div>
    {error && <Notice>{error}</Notice>}
    {!submitted && <form className="form-stack" onSubmit={register}>
      <label>Shop name<input name="shopName" autoComplete="organization" required maxLength={120} /></label>
      <label>Email<input name="email" type="email" autoComplete="email" required maxLength={120} /></label>
      <div>
        <label>Password<input name="password" type="password" autoComplete="new-password" required minLength={14} maxLength={256} aria-describedby="password-hint" /></label>
        <small id="password-hint" className="muted">Use at least 14 characters.</small>
      </div>
      <button className="button primary" disabled={pending}>{pending ? "Submitting…" : "Submit application"} <ArrowRight size={17} /></button>
    </form>}
    <Link href="/" className="link-button">{submitted ? "Go to sign in" : "Back to sign in"}</Link>
  </div></main>;
}
