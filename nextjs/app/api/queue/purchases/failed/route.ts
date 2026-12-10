import { handlePurchaseDelivery } from "@/server/queue/purchase-jobs";

export const maxDuration = 60;

export async function POST(request: Request) {
  try {
    return await handlePurchaseDelivery(request, true);
  } catch {
    return new Response(null, { status: 503 });
  }
}
