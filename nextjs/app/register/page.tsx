import type { Metadata } from "next";
import { MerchantRegistrationForm } from "@/components/merchant-registration";

export const metadata: Metadata = { title: "Register your shop | Loyalty Desk" };

export default function RegisterPage() {
  return <MerchantRegistrationForm />;
}
