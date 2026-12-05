"use strict";
const http = require("node:http");
const fs = require("node:fs");
const path = require("node:path");
const crypto = require("node:crypto");

const PORT = Number(process.env.PORT || 3000);
const COOKIE = "lisa_session";
const SAFE_MODELS = ["koboldcpp/Llama-3.2-1B-Instruct", "koboldcpp/Llama-3.2-3B"];
const failures = new Map();

function json(res, status, data, extra = {}) {
  res.writeHead(status, {
    "Content-Type": "application/json; charset=utf-8",
    "Cache-Control": "no-store",
    "X-Content-Type-Options": "nosniff",
    "X-Frame-Options": "DENY",
    "Referrer-Policy": "same-origin",
    ...extra
  });
  res.end(JSON.stringify(data));
}
function equal(a, b) {
  const x = Buffer.from(String(a));
  const y = Buffer.from(String(b));
  return x.length === y.length && crypto.timingSafeEqual(x, y);
}
function sign(value) {
  return crypto.createHmac("sha256", process.env.LISA_SESSION_SECRET || "missing-secret").update(value).digest("base64url");
}
function readCookie(req) {
  const pair = (req.headers.cookie || "").split(";").map(x => x.trim()).find(x => x.startsWith(COOKIE + "="));
  return pair ? decodeURIComponent(pair.slice(COOKIE.length + 1)) : "";
}
function authenticated(req) {
  if (!process.env.LISA_SESSION_SECRET) return false;
  const parts = readCookie(req).split(".");
  if (parts.length !== 2 || !Number.isFinite(Number(parts[0])) || Number(parts[0]) < Date.now()) return false;
  return equal(parts[1], sign(parts[0]));
}
function secureFlag(req) {
  return process.env.NODE_ENV === "production" || req.headers["x-forwarded-proto"] === "https" ? "; Secure" : "";
}
function setSession(req, res) {
  const expiry = String(Date.now() + 7 * 24 * 60 * 60 * 1000);
  const token = expiry + "." + sign(expiry);
  res.setHeader("Set-Cookie", COOKIE + "=" + encodeURIComponent(token) + "; HttpOnly; SameSite=Strict; Path=/; Max-Age=604800" + secureFlag(req));
}
function clearSession(req, res) {
  res.setHeader("Set-Cookie", COOKIE + "=; HttpOnly; SameSite=Strict; Path=/; Max-Age=0" + secureFlag(req));
}
function sameOrigin(req) {
  if (!req.headers.origin) return true;
  try { return new URL(req.headers.origin).host === req.headers.host; }
  catch { return false; }
}
async function readJson(req) {
  let raw = "";
  for await (const part of req) {
    raw += part;
    if (Buffer.byteLength(raw) > 64000) throw Object.assign(new Error("Request is too large."), { status: 413 });
  }
  try { return raw ? JSON.parse(raw) : {}; }
  catch { throw Object.assign(new Error("Invalid JSON request."), { status: 400 }); }
}

async function handleChat(req, res) {
  if (!authenticated(req)) return json(res, 401, { error: "Please sign in again." });
  if (!sameOrigin(req)) return json(res, 403, { error: "Request origin was not accepted." });

  const data = await readJson(req);
  if (!Array.isArray(data.messages) || !data.messages.length) return json(res, 400, { error: "Send a message first." });
  const messages = data.messages.slice(-8).map(item => {
    if (!item || !["user", "assistant"].includes(item.role) || typeof item.content !== "string") return null;
    const content = item.content.trim().slice(0, 1000);
    return content ? { role: item.role, content } : null;
  }).filter(Boolean);
  if (!messages.length || messages[messages.length - 1].role !== "user") {
    return json(res, 400, { error: "The latest message must be from you." });
  }

  try {
    const listResponse = await fetch("https://oai.aihorde.net/v1/models", {
      headers: { "X-Title": "LISA AI" },
      signal: AbortSignal.timeout(7000)
    });
    if (!listResponse.ok) return json(res, 503, { error: "The free AI service is temporarily unavailable." });
    const list = await listResponse.json();
    const models = (list.data || [])
      .filter(model => SAFE_MODELS.includes(model.id) && Number(model.x_horde?.workers ?? model.worker_threads ?? 0) > 0)
      .map(model => model.id)
      .slice(0, 5);
    if (!models.length) {
      return json(res, 503, { error: "LISA's free volunteer AI workers are busy or offline. Please try again later." });
    }

    const aiResponse = await fetch("https://oai.aihorde.net/v1/chat/completions", {
      method: "POST",
      headers: {
        "Authorization": "Bearer 0000000000",
        "Content-Type": "application/json",
        "X-Title": "LISA AI"
      },
      body: JSON.stringify({
        models,
        messages: [
          { role: "system", content: "You are LISA AI, a helpful, friendly, age-appropriate general assistant. Help with learning, maths, reasoning, programming and everyday questions. Explain clearly and be honest when uncertain. Do not provide dangerous instructions or explicit sexual content. Do not claim to have performed actions you have not performed. Remind users not to share sensitive personal information." },
          ...messages
        ],
        max_tokens: 256,
        temperature: 0.7
      }),
      signal: AbortSignal.timeout(50000)
    });

    const result = await aiResponse.json().catch(() => ({}));
    if (!aiResponse.ok) {
      const detail = result?.error?.message || result?.message || ("HTTP " + aiResponse.status);
      return json(res, 502, { error: "The free AI service could not complete that request: " + String(detail).slice(0, 260) });
    }
    const reply = result?.choices?.[0]?.message?.content;
    if (typeof reply !== "string" || !reply.trim()) {
      return json(res, 502, { error: result?.x_horde?.notice || "The volunteer AI worker returned an empty answer. Please try again." });
    }
    return json(res, 200, {
      reply,
      model: result.model || "AI Horde community model",
      queueWaitSeconds: result.x_horde?.queue_wait_seconds ?? null
    });
  } catch (error) {
    return json(res, 502, {
      error: error?.name === "TimeoutError"
        ? "The free AI queue took too long this time. Please try again."
        : "Could not reach the free AI service. Please try again later."
    });
  }
}

const server = http.createServer(async (req, res) => {
  try {
    const url = new URL(req.url, "http://" + (req.headers.host || "localhost"));
    if (url.pathname.startsWith("/api/")) {
      if (url.pathname === "/api/session" && req.method === "GET") {
        return json(res, 200, { authenticated: authenticated(req) });
      }
      if (url.pathname === "/api/login" && req.method === "POST") {
        if (!sameOrigin(req)) return json(res, 403, { error: "Request origin was not accepted." });
        if (!process.env.LISA_ACCESS_PASSWORD || !process.env.LISA_SESSION_SECRET) {
          return json(res, 503, { error: "Set LISA_ACCESS_PASSWORD and LISA_SESSION_SECRET before starting LISA." });
        }
        const ip = req.socket.remoteAddress || "unknown";
        const previous = failures.get(ip);
        if (previous && Date.now() < previous.until && previous.count >= 5) {
          return json(res, 429, { error: "Too many unsuccessful attempts. Try again in 15 minutes." });
        }
        const data = await readJson(req);
        if (!equal(typeof data.password === "string" ? data.password : "", process.env.LISA_ACCESS_PASSWORD)) {
          const current = previous && Date.now() < previous.until ? previous : { count: 0, until: Date.now() + 900000 };
          current.count += 1;
          failures.set(ip, current);
          return json(res, 401, { error: "That password was not recognised." });
        }
        failures.delete(ip);
        setSession(req, res);
        return json(res, 200, { authenticated: true });
      }
      if (url.pathname === "/api/logout" && req.method === "POST") {
        clearSession(req, res);
        return json(res, 200, { authenticated: false });
      }
      if (url.pathname === "/api/chat" && req.method === "POST") return await handleChat(req, res);
      return json(res, 404, { error: "API route not found." });
    }

    if (req.method !== "GET" && req.method !== "HEAD") {
      res.writeHead(405, { Allow: "GET, HEAD" });
      return res.end("Method not allowed");
    }
    if (url.pathname !== "/" && url.pathname !== "/index.html") {
      res.writeHead(404, { "Content-Type": "text/plain; charset=utf-8" });
      return res.end("Not found");
    }
    fs.readFile(path.join(__dirname, "public", "index.html"), (error, content) => {
      if (error) {
        res.writeHead(500);
        return res.end("LISA website files could not be loaded.");
      }
      res.writeHead(200, {
        "Content-Type": "text/html; charset=utf-8",
        "Cache-Control": "no-cache",
        "X-Content-Type-Options": "nosniff",
        "X-Frame-Options": "DENY",
        "Referrer-Policy": "same-origin"
      });
      if (req.method === "HEAD") return res.end();
      res.end(content);
    });
  } catch (error) {
    json(res, error.status || 500, { error: error.status ? error.message : "Unexpected server error." });
  }
});
server.listen(PORT, "0.0.0.0", () => console.log("LISA AI local web server listening on port " + PORT));
