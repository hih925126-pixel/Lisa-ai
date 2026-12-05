"use strict";
const http = require("node:http");
const fs = require("node:fs");
const path = require("node:path");
const crypto = require("node:crypto");

const PORT = Number(process.env.PORT || 3000);
const COOKIE = "lisa_session";
const failures = new Map();

function send(res, status, data, headers = {}) {
  res.writeHead(status, {
    "Content-Type": "application/json; charset=utf-8",
    "Cache-Control": "no-store",
    "X-Content-Type-Options": "nosniff",
    "X-Frame-Options": "DENY",
    "Referrer-Policy": "same-origin",
    ...headers
  });
  res.end(JSON.stringify(data));
}
function equal(a, b) {
  const x = Buffer.from(String(a));
  const y = Buffer.from(String(b));
  return x.length === y.length && crypto.timingSafeEqual(x, y);
}
function signature(value) {
  return crypto.createHmac("sha256", process.env.LISA_SESSION_SECRET).update(value).digest("base64url");
}
function cookie(req) {
  const item = (req.headers.cookie || "").split(";").map(x => x.trim()).find(x => x.startsWith(COOKIE + "="));
  return item ? decodeURIComponent(item.slice(COOKIE.length + 1)) : "";
}
function authenticated(req) {
  if (!process.env.LISA_SESSION_SECRET) return false;
  const parts = cookie(req).split(".");
  if (parts.length !== 2 || !Number.isFinite(Number(parts[0])) || Number(parts[0]) < Date.now()) return false;
  return equal(parts[1], signature(parts[0]));
}
function secureFlag() {
  return process.env.NODE_ENV === "production" ? "; Secure" : "";
}
function setSession(res) {
  const expiry = String(Date.now() + 7 * 24 * 60 * 60 * 1000);
  res.setHeader("Set-Cookie", COOKIE + "=" + encodeURIComponent(expiry + "." + signature(expiry)) +
    "; HttpOnly; SameSite=Strict; Path=/; Max-Age=604800" + secureFlag());
}
function clearSession(res) {
  res.setHeader("Set-Cookie", COOKIE + "=; HttpOnly; SameSite=Strict; Path=/; Max-Age=0" + secureFlag());
}
function correctOrigin(req) {
  if (!req.headers.origin) return true;
  try { return new URL(req.headers.origin).host === req.headers.host; } catch { return false; }
}
async function body(req) {
  let raw = "";
  for await (const part of req) {
    raw += part;
    if (Buffer.byteLength(raw) > 65536) throw Object.assign(new Error("Request too large."), { status: 413 });
  }
  try { return raw ? JSON.parse(raw) : {}; }
  catch { throw Object.assign(new Error("Invalid JSON."), { status: 400 }); }
}
function ip(req) { return req.socket.remoteAddress || "unknown"; }
function blocked(key) {
  const entry = failures.get(key);
  if (!entry) return false;
  if (Date.now() > entry.until) { failures.delete(key); return false; }
  return entry.count >= 5;
}
function failed(key) {
  let entry = failures.get(key);
  if (!entry || Date.now() > entry.until) entry = { count: 0, until: Date.now() + 900000 };
  entry.count++;
  failures.set(key, entry);
}

async function api(req, res, route) {
  if (!correctOrigin(req)) return send(res, 403, { error: "Request origin was not accepted." });

  if (route === "/api/session" && req.method === "GET") {
    return send(res, 200, { authenticated: authenticated(req) });
  }
  if (route === "/api/login" && req.method === "POST") {
    if (!process.env.LISA_ACCESS_PASSWORD || !process.env.LISA_SESSION_SECRET) {
      return send(res, 503, { error: "Website setup is incomplete. Add LISA_ACCESS_PASSWORD and LISA_SESSION_SECRET in your hosting settings." });
    }
    const key = ip(req);
    if (blocked(key)) return send(res, 429, { error: "Too many unsuccessful attempts. Try again in 15 minutes." });
    const data = await body(req);
    if (!equal(typeof data.password === "string" ? data.password : "", process.env.LISA_ACCESS_PASSWORD)) {
      failed(key);
      return send(res, 401, { error: "That password was not recognised." });
    }
    failures.delete(key);
    setSession(res);
    return send(res, 200, { authenticated: true });
  }
  if (route === "/api/logout" && req.method === "POST") {
    clearSession(res);
    return send(res, 200, { authenticated: false });
  }
  if (route === "/api/chat" && req.method === "POST") {
    if (!authenticated(req)) return send(res, 401, { error: "Please sign in again." });
    if (!process.env.OLLAMA_API_KEY) return send(res, 503, { error: "AI is not configured. Add OLLAMA_API_KEY in your hosting settings." });

    const data = await body(req);
    if (!Array.isArray(data.messages) || !data.messages.length) return send(res, 400, { error: "Send a message first." });
    const messages = data.messages.slice(-20).map(item => {
      if (!item || !["user", "assistant"].includes(item.role) || typeof item.content !== "string") return null;
      const content = item.content.slice(0, 12000);
      return content.trim() ? { role: item.role, content } : null;
    }).filter(Boolean);
    if (!messages.length || messages[messages.length - 1].role !== "user") return send(res, 400, { error: "The latest message must be from you." });

    try {
      const result = await fetch("https://ollama.com/v1/chat/completions", {
        method: "POST",
        headers: {
          "Authorization": "Bearer " + process.env.OLLAMA_API_KEY,
          "Content-Type": "application/json"
        },
        body: JSON.stringify({
          model: process.env.OLLAMA_MODEL || "gpt-oss:20b-cloud",
          messages: [{ role: "system", content: "You are LISA AI, a helpful, careful, friendly general-purpose assistant. Explain clearly and be honest when uncertain. Do not claim to have performed actions you have not performed." }, ...messages],
          stream: false
        }),
        signal: AbortSignal.timeout(90000)
      });
      const data = await result.json().catch(() => ({}));
      if (!result.ok) {
        const detail = data && data.error && data.error.message ? String(data.error.message).slice(0, 300) : "HTTP " + result.status;
        return send(res, 502, { error: "The AI provider could not complete the request: " + detail });
      }
      const reply = data && data.choices && data.choices[0] && data.choices[0].message && data.choices[0].message.content;
      if (typeof reply !== "string" || !reply.trim()) return send(res, 502, { error: "The AI provider returned an empty response." });
      return send(res, 200, { reply });
    } catch (error) {
      return send(res, 502, { error: error && error.name === "TimeoutError" ? "The AI request timed out." : "Could not reach the AI service. Try again." });
    }
  }
  return send(res, 404, { error: "Route not found." });
}

const server = http.createServer(async (req, res) => {
  try {
    const url = new URL(req.url, "http://" + (req.headers.host || "localhost"));
    if (url.pathname.startsWith("/api/")) return await api(req, res, url.pathname);
    if (req.method !== "GET" && req.method !== "HEAD") {
      res.writeHead(405, { Allow: "GET, HEAD" }); return res.end("Method not allowed");
    }
    if (url.pathname !== "/" && url.pathname !== "/index.html") {
      res.writeHead(404, { "Content-Type": "text/plain; charset=utf-8" }); return res.end("Not found");
    }
    fs.readFile(path.join(__dirname, "public", "index.html"), (error, html) => {
      if (error) { res.writeHead(500); return res.end("LISA website files could not be loaded."); }
      res.writeHead(200, {
        "Content-Type": "text/html; charset=utf-8",
        "Cache-Control": "no-cache",
        "X-Content-Type-Options": "nosniff",
        "X-Frame-Options": "DENY",
        "Referrer-Policy": "same-origin",
        "Permissions-Policy": "camera=(), microphone=(), geolocation=()"
      });
      if (req.method === "HEAD") return res.end();
      res.end(html);
    });
  } catch (error) {
    send(res, error.status || 500, { error: error.status ? error.message : "Unexpected server error." });
  }
});
server.listen(PORT, "0.0.0.0", () => console.log("LISA AI web server listening on port " + PORT));
