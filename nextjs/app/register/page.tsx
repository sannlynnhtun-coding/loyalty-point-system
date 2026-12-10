import type { Metadata } from "next";
import { MerchantRegistrationForm } from "@/features/merchant-registration/registration-screen";

export const metadata: Metadata = { title: "Register your shop | Loyalty Desk" };

export default function RegisterPage() {
  return <MerchantRegistrationForm />;
}
