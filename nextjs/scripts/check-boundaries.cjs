const fs = require("node:fs");
const path = require("node:path");
const ts = require("typescript");

const root = path.resolve(__dirname, "..");
const walk = dir => fs.readdirSync(dir, { withFileTypes: true }).flatMap(entry => {
  if (["node_modules", ".next", ".git"].includes(entry.name)) return [];
  const file = path.join(dir, entry.name);
  return entry.isDirectory() ? walk(file) : /\.tsx?$/.test(file) ? [file] : [];
});
const sources = new Map(walk(root).map(file => [file, ts.createSourceFile(file, fs.readFileSync(file, "utf8"), ts.ScriptTarget.Latest, true)]));
const relative = file => path.relative(root, file).split(path.sep).join("/");
const resolve = (file, specifier) => {
  const base = specifier.startsWith("@/") ? path.join(root, specifier.slice(2)) : specifier.startsWith(".") ? path.resolve(path.dirname(file), specifier) : null;
  return base && [base, base + ".ts", base + ".tsx", path.join(base, "index.ts"), path.join(base, "index.tsx")].find(candidate => sources.has(candidate));
};
const edges = new Map();
for (const [file, source] of sources) {
  const imports = source.statements.flatMap(node => {
    if (ts.isImportDeclaration(node)) {
      const clause = node.importClause;
      if (clause?.isTypeOnly) return [];
      if (clause?.namedBindings && ts.isNamedImports(clause.namedBindings) && !clause.name && clause.namedBindings.elements.every(element => element.isTypeOnly)) return [];
      return [node.moduleSpecifier.text];
    }
    if (ts.isExportDeclaration(node) && node.moduleSpecifier && !node.isTypeOnly) {
      if (node.exportClause && ts.isNamedExports(node.exportClause) && node.exportClause.elements.every(element => element.isTypeOnly)) return [];
      return [node.moduleSpecifier.text];
    }
    return [];
  });
  edges.set(file, imports);
}
const failures = [];
let clientEntries = 0;
for (const [entry, source] of sources) {
  if (!source.statements.some(node => ts.isExpressionStatement(node) && ts.isStringLiteral(node.expression) && node.expression.text === "use client")) continue;
  clientEntries++;
  const visited = new Set();
  const visit = (file, chain) => {
    if (visited.has(file)) return;
    visited.add(file);
    for (const specifier of edges.get(file) ?? []) {
      if (/^(node:|google-auth-library|@upstash\/)/.test(specifier)) failures.push([...chain, relative(file), specifier].join(" -> "));
      const target = resolve(file, specifier);
      if (!target) continue;
      if (/^(server\/)|\/server\//.test(relative(target))) failures.push([...chain, relative(file), relative(target)].join(" -> "));
      else visit(target, [...chain, relative(file)]);
    }
  };
  visit(entry, []);
}
for (const [file, imports] of edges) {
  if (!relative(file).startsWith("domain/")) continue;
  for (const specifier of imports) {
    const target = resolve(file, specifier);
    if (target && /^(app|features|server|shared)\//.test(relative(target))) failures.push(`${relative(file)} -> ${relative(target)}: domain dependency points outward`);
  }
}
if (failures.length) {
  console.error([...new Set(failures)].join("\n"));
  process.exit(1);
}
console.log(`Module boundaries passed for ${clientEntries} client entry points and domain dependencies.`);
