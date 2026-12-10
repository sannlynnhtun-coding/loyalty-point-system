import { report } from "@/features/daily-report/server/report";
import type { AdminContext, Output } from "@/server/api/context";
export function handleReports(context: AdminContext): Output | undefined {
    const { state, method, path, query, id, access, response } = context;
    if (method === "GET" && ["admin/dashboard/insights", "admin/reports/daily"].includes(path.join("/"))) {
        access(path[1] === "dashboard" ? "admin.GetDashboardInsights" : "admin.GetDailyReport");
        return response(report(state, id, query, path[2]));
    }
}
