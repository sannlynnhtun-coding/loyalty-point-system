
export type { Actor } from "@/shared/types/actor";

export type Page<T> = { items: T[]; totalCount: number; totalPages: number; page: number };
