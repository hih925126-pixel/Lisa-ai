import crypto from "node:crypto";

const COOKIE = "lisa_session";
const secure = () => process.env.CONTEXT === "production" ? "; Secure" : "";

function readCookie(event) {
  const raw = event.headers?.cookie || "";
  const pair = raw.split(";").map(x => x.trim()).find(x => x.startsWith(COOKIE + "="));
  return pair ? decodeURIComponent(pair.slice(COOKIE.length + 1)) : "";
}

function sign(value) {
  return crypto.createHmac("sha256", process.env.LISA_SESSION_SECRET || "missing-secret")
    .update(value).digest("base64url");
}

function equal(a, b) {
  const x = Buffer.from(String(a));
  const y = Buffer.from(String(b));
  return x.length === y.length && crypto.timingSafeEqual(x, y);
}

function authenticated(event) {
  if (!process.env.LISA_SESSION_SECRET) return false;
  const parts = readCookie(event).split(".");
  if (parts.length !== 2 || !Number.isFinite(Number(parts[0])) || Number(parts[0]) < Date.now()) return false;
  return equal(parts[1], sign(parts[0]));
}

export const handler = async (event) => {
  if (event.httpMethod !== "GET") {
    return { statusCode: 405, headers: { Allow: "GET", "Cache-Control": "no-store" }, body: "Method not allowed" };
  }
  return {
    statusCode: 200,
    headers: { "Content-Type": "application/json", "Cache-Control": "no-store" },
    body: JSON.stringify({ authenticated: authenticated(event) })
  };
};
