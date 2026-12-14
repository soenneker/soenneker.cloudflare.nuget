import type { Env } from "./types";
import { HttpError } from "./http";
const encoder = new TextEncoder();
const digest = (value: string) => crypto.subtle.digest("SHA-256", encoder.encode(value));

export async function authorize(request: Request, env: Env, write: boolean): Promise<boolean> {
  const { READ_API_KEY: readKey, PUSH_API_KEY: pushKey, INTERNAL_API_KEY: internalKey } = env;
  if (!readKey || readKey.length < 32 || !pushKey || pushKey.length < 32 || !internalKey || internalKey.length < 32)
    throw new HttpError(503, "Service credentials are not configured.");
  if (readKey === pushKey || readKey === internalKey || pushKey === internalKey)
    throw new HttpError(503, "Service credentials must be distinct.");
  let supplied = request.headers.get("X-NuGet-ApiKey") ?? "";
  const authorization = request.headers.get("Authorization") ?? "";
  if (!supplied && /^Bearer /i.test(authorization)) supplied = authorization.slice(7);
  if (!supplied && /^Basic /i.test(authorization)) {
    try { const decoded = atob(authorization.slice(6)); const colon = decoded.indexOf(":"); if (colon >= 0) supplied = decoded.slice(colon + 1); }
    catch { return false; }
  }
  const [received, pushDigest, readDigest] = await Promise.all([digest(supplied), digest(pushKey), digest(readKey)]);
  const push = crypto.subtle.timingSafeEqual(received, pushDigest);
  const read = crypto.subtle.timingSafeEqual(received, readDigest);
  return write ? push : push || read;
}
