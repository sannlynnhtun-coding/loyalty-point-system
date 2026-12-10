"use client";

import { Eye, EyeOff } from "lucide-react";
import { useId, useState, type ReactNode } from "react";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import { Brand } from "@/shared/components/elements";

export function AccountFrame({ children }: { children: ReactNode }) {
  return <main className="login-shell">
    <aside className="login-visual">
      <Brand />
      <p>Manage points, rewards, and merchant shops from one workspace.</p>
    </aside>
    <div className="login-content"><div className="login-card">
      <div className="login-mobile-brand"><Brand /></div>
      {children}
    </div></div>
  </main>;
}

export function PasswordField({ registration = false }: { registration?: boolean }) {
  const id = useId();
  const [visible, setVisible] = useState(false);
  return <div className="form-field">
    <label htmlFor={id}>Password</label>
    <div className="password-control">
      <Input id={id} name="password" type={visible ? "text" : "password"} autoComplete={registration ? "new-password" : "current-password"}
        required minLength={registration ? 14 : undefined} maxLength={256} aria-describedby={registration ? id + "-hint" : undefined} />
      <Button type="button" variant="ghost" size="icon" className="password-toggle"
        aria-label={visible ? "Hide password" : "Show password"} aria-controls={id} onClick={() => setVisible(value => !value)}>
        {visible ? <EyeOff size={18} aria-hidden="true" /> : <Eye size={18} aria-hidden="true" />}
      </Button>
    </div>
    {registration && <small id={id + "-hint"}>Use at least 14 characters.</small>}
  </div>;
}
