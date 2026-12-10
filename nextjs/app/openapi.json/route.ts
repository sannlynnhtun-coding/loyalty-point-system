import { openApiDocument } from "@/features/integrations/openapi";

export const dynamic = "force-static";

export function GET() {
  return Response.json(openApiDocument);
}
