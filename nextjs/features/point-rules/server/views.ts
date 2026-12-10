

import { type Rule } from "@/domain/model";

export const ruleView = (rule: Rule) => ({ ...rule, isActive: rule.status === "Published" });
