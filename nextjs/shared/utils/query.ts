



export const byRecent = <T extends { createdAt: string }>(a: T, b: T) => b.createdAt.localeCompare(a.createdAt);

export const matches = (search: string, ...values: (string | null | undefined)[]) =>
  !search || values.some(value => value?.toLocaleLowerCase().includes(search.toLocaleLowerCase()));

export function page<T>(rows: T[], query: URLSearchParams, defaultSize = 10) {
  const integer = (key: string, fallback: number, max: number) => {
    const value = Number(query.get(key) ?? fallback);
    return Number.isSafeInteger(value) && value > 0 ? Math.min(value, max) : fallback;
  };
  const page = integer("page", 1, Number.MAX_SAFE_INTEGER);
  const pageSize = integer("pageSize", defaultSize, 100);
  return { items: rows.slice((page - 1) * pageSize, page * pageSize), page, pageSize,
    totalCount: rows.length, totalPages: Math.ceil(rows.length / pageSize) };
}
