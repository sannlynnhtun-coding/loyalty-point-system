import { randomUUID } from "node:crypto";
import { z } from "zod";
import { isBootstrapUsername, merchantRole } from "./auth";
import { requireCondition } from "./errors";
import { name, type MerchantApplication, type State } from "@/domain/model";

export const merchantRegistration = z.object({
  shopName: name,
  email: z.string().trim().toLowerCase().pipe(z.email().max(120)),
  password: z.string().min(14).max(256),
});

export function usernameTaken(state: State, username: string) {
  return isBootstrapUsername(username) || state.members.some(row => row.username.toLowerCase() === username.toLowerCase());
}

export function merchantApplicationView({ passwordHash: _passwordHash, ...application }: MerchantApplication) {
  return application;
}

export function submitMerchantApplication(state: State, input: { shopName: string; email: string; passwordHash: string }) {
  requireCondition(!usernameTaken(state, input.email), 409, "An account already uses this email.");
  requireCondition(!state.merchantApplications.some(row => row.email === input.email && row.status === "Pending"),
    409, "A merchant application for this email is already awaiting approval.");
  const application: MerchantApplication = {
    id: randomUUID(), ...input, status: "Pending", createdAt: new Date().toISOString(),
    reviewedAt: null, reviewedBy: null, systemId: null,
  };
  state.merchantApplications.push(application);
  return { status: application.status };
}

export function reviewMerchantApplication(state: State, id: string, decision: "approve" | "reject", reviewer: string) {
  const application = state.merchantApplications.find(row => row.id === id);
  requireCondition(application, 404, "Merchant application not found.");
  requireCondition(application.status === "Pending", 409, "This application has already been reviewed.");

  if (decision === "approve") {
    requireCondition(application.passwordHash && !usernameTaken(state, application.email), 409, "Cannot create the merchant account.");
    const systemId = "merchant-" + randomUUID();
    const createdAt = new Date().toISOString();
    state.systems.push({ systemId, displayName: application.shopName, apiKey: randomUUID(), createdAt, lastApiKeyRotatedAt: null });
    state.members.push({
      id: randomUUID(), username: application.email, passwordHash: application.passwordHash,
      role: merchantRole, active: true, systemId,
    });
    application.systemId = systemId;
  }

  application.status = decision === "approve" ? "Approved" : "Rejected";
  application.reviewedAt = new Date().toISOString();
  application.reviewedBy = reviewer;
  application.passwordHash = null;
  return merchantApplicationView(application);
}
