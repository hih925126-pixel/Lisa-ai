import crypto from "node:crypto";

const COOKIE = "lisa_session";
const attempts = new Map();

function equal(a, b) {
  const x = Buffer.from(String(a));
  const y = Buffer.from(String(b));
  return x.length === y.length && crypto.timingSafeEqual(x, y);
}
function sign(value) {
  return crypto.createHmac("sha256", process.env.LISA_SESSION_SECRET || "missing-secret")
    .update(value).digest("base64url");
}
function secure() {
  return process.env.CONTEXT === "production" ? "; Secure" : "";
}
function response(statusCode, data, headers = {}) {
  return { statusCode, headers: { "Content-Type": "application/json", "Cache-Control": "no-store", ...headers }, body: JSON.stringify(data) };
}

export const handler = async (event) => {
  if (event.httpMethod !== "POST") return response(405, { error: "Method not allowed." }, { Allow: "POST" });

  const origin = event.headers?.origin;
  const host = event.headers?.host;
  if (origin && host) {
    try {
      if (new URL(origin).host !== host) return response(403, { error: "Request origin was not accepted." });
    } catch {
      return response(403, { error: "Request origin was not accepted." });
    }
  }

  if (!process.env.LISA_ACCESS_PASSWORD || !process.env.LISA_SESSION_SECRET) {
    return response(503, { error: "Website setup is incomplete. Add LISA_ACCESS_PASSWORD and LISA_SESSION_SECRET in Netlify environment variables." });
  }

  const ip = event.headers?.["x-nf-client-connection-ip"] || event.headers?.["x-forwarded-for"]?.split(",")[0] || "unknown";
  const record = attempts.get(ip);
  if (record && Date.now() < record.until && record.count >= 5) {
    return response(429, { error: "Too many unsuccessful attempts. Try again in 15 minutes." });
  }

  let data;
  try { data = JSON.parse(event.body || "{}"); }
  catch { return response(400, { error: "Invalid request." }); }

  const password = typeof data.password === "string" ? data.password : "";
  if (!equal(password, process.env.LISA_ACCESS_PASSWORD)) {
    const current = record && Date.now() < record.until ? record : { count: 0, until: Date.now() + 900000 };
    current.count += 1;
    attempts.set(ip, current);
    return response(401, { error: "That password was not recognised." });
  }

  attempts.delete(ip);
  const expiry = String(Date.now() + 7 * 24 * 60 * 60 * 1000);
  const token = expiry + "." + sign(expiry);
  return response(200, { authenticated: true }, {
    "Set-Cookie": COOKIE + "=" + encodeURIComponent(token) + "; HttpOnly; SameSite=Strict; Path=/; Max-Age=604800" + secure()
  });
};
