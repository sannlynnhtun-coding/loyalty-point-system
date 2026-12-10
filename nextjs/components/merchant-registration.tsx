"use client";

import { ArrowLeft, ArrowRight, CircleCheck } from "lucide-react";
import Link from "next/link";
import { type FormEvent, useState } from "react";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import { AccountFrame, PasswordField } from "@/shared/layout/account-frame";
import { api, message } from "@/shared/api/client";
import { Notice } from "@/shared/components/elements";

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

  return <AccountFrame>
    <div className="account-heading" role={submitted ? "status" : undefined}>
      {submitted && <span className="application-success"><CircleCheck size={27} aria-hidden="true" /></span>}
      <h1>{submitted ? "Application submitted" : "Register your shop"}</h1>
      <p className="muted">{submitted
        ? "You can sign in with your email after a platform admin approves your shop."
        : "Apply for a merchant account. An admin will review your application before you can sign in."}</p>
    </div>
    {error && <Notice>{error}</Notice>}
    {!submitted && <form className="form-stack account-form" onSubmit={register}>
      <div className="form-field"><label htmlFor="shop-name">Shop name</label>
        <Input id="shop-name" name="shopName" autoComplete="organization" required maxLength={120} />
      </div>
      <div className="form-field"><label htmlFor="merchant-email">Email</label>
        <Input id="merchant-email" name="email" type="email" autoComplete="email" required maxLength={120} />
      </div>
      <PasswordField registration />
      <Button type="submit" className="button primary account-submit" disabled={pending}>
        {pending ? "Submitting…" : "Submit application"} <ArrowRight size={17} />
      </Button>
    </form>}
    <div className="account-footer">
      <Link href="/" className="link-button"><ArrowLeft size={16} /> {submitted ? "Go to sign in" : "Back to sign in"}</Link>
    </div>
  </AccountFrame>;
}
