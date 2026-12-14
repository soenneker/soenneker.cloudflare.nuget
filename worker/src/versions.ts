import { HttpError } from "./http";
export function normalizeId(id: string): string {
  if (!/^[a-z0-9_][a-z0-9_.-]{0,99}$/i.test(id)) throw new HttpError(400, "Invalid package ID.");
  return id.toLowerCase();
}
export function normalizeVersion(version: string): string {
  if (version.length > 256 || !/^\d+(?:\.\d+){0,3}(?:-[a-z0-9-]+(?:\.[a-z0-9-]+)*)?(?:\+[a-z0-9.-]+)?$/i.test(version))
    throw new HttpError(400, "Invalid package version.");
  const plus = version.indexOf("+");
  const clean = (plus < 0 ? version : version.slice(0, plus)).toLowerCase();
  const dash = clean.indexOf("-"); const core = (dash < 0 ? clean : clean.slice(0, dash)).split(".").map(Number);
  if (core.some(n => n > 2147483647)) throw new HttpError(400, "Invalid package version.");
  while (core.length < 3) core.push(0);
  if (core.length === 4 && core[3] === 0) core.pop();
  return core.join(".") + (dash < 0 ? "" : clean.slice(dash));
}
export function compareVersions(a: string, b: string): number {
  // Compare normalized numeric components without splitting either version on every sort comparison.
  let ai = 0, bi = 0;
  for (let component = 0; component < 4; component++) {
    let x = 0, y = 0;
    while (ai < a.length) {
      const digit = a.charCodeAt(ai) - 48;
      if (digit < 0 || digit > 9) break;
      x = x * 10 + digit;
      ai++;
    }
    while (bi < b.length) {
      const digit = b.charCodeAt(bi) - 48;
      if (digit < 0 || digit > 9) break;
      y = y * 10 + digit;
      bi++;
    }
    if (x !== y) return x - y;
    if (a[ai] === ".") ai++;
    if (b[bi] === ".") bi++;
  }
  const ar = a.slice(ai + 1), br = b.slice(bi + 1);
  if (!ar || !br) return ar ? -1 : br ? 1 : 0;
  const ap = ar.split("."), bp = br.split(".");
  for (let i = 0; i < Math.max(ap.length, bp.length); i++) {
    if (ap[i] === undefined) return -1; if (bp[i] === undefined) return 1;
    const x = ap[i], y = bp[i], xn = /^\d+$/.test(x), yn = /^\d+$/.test(y);
    if (xn && yn) { const d = BigInt(x) - BigInt(y); if (d) return d < 0n ? -1 : 1; }
    else if (xn !== yn) return xn ? -1 : 1;
    else if (x !== y) return x < y ? -1 : 1;
  }
  return 0;
}
