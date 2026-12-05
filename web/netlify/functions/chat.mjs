import crypto from "node:crypto";

const COOKIE = "lisa_session";
const SAFE_MODELS = [
  "koboldcpp/Llama-3.2-1B-Instruct",
  "koboldcpp/Llama-3.2-3B"
];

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
function response(statusCode, data) {
  return { statusCode, headers: { "Content-Type": "application/json", "Cache-Control": "no-store" }, body: JSON.stringify(data) };
}

export const handler = async (event) => {
  if (event.httpMethod !== "POST") return response(405, { error: "Method not allowed." });
  if (!authenticated(event)) return response(401, { error: "Please sign in again." });

  const origin = event.headers?.origin;
  const host = event.headers?.host;
  if (origin && host) {
    try {
      if (new URL(origin).host !== host) return response(403, { error: "Request origin was not accepted." });
    } catch {
      return response(403, { error: "Request origin was not accepted." });
    }
  }

  let data;
  try { data = JSON.parse(event.body || "{}"); }
  catch { return response(400, { error: "Invalid request." }); }

  if (!Array.isArray(data.messages) || !data.messages.length) return response(400, { error: "Send a message first." });

  const history = data.messages.slice(-8).map(item => {
    if (!item || !["user", "assistant"].includes(item.role) || typeof item.content !== "string") return null;
    const content = item.content.trim().slice(0, 1000);
    return content ? { role: item.role, content } : null;
  }).filter(Boolean);

  if (!history.length || history[history.length - 1].role !== "user") {
    return response(400, { error: "The latest message must be from you." });
  }

  try {
    const modelListResponse = await fetch("https://oai.aihorde.net/v1/models", {
      headers: { "X-Title": "LISA AI" },
      signal: AbortSignal.timeout(7000)
    });
    if (!modelListResponse.ok) return response(503, { error: "The free AI service is temporarily unavailable. Please try again later." });

    const modelList = await modelListResponse.json();
    const availableModels = (modelList.data || [])
      .filter(model => SAFE_MODELS.includes(model.id) && Number(model.x_horde?.workers ?? model.worker_threads ?? 0) > 0)
      .map(model => model.id)
      .slice(0, 5);

    if (!availableModels.length) {
      return response(503, { error: "LISA's free volunteer AI workers are busy or offline right now. Please try again in a little while." });
    }

    const completionResponse = await fetch("https://oai.aihorde.net/v1/chat/completions", {
      method: "POST",
      headers: {
        "Authorization": "Bearer 0000000000",
        "Content-Type": "application/json",
        "X-Title": "LISA AI"
      },
      body: JSON.stringify({
        models: availableModels,
        messages: [
          {
            role: "system",
            content: "You are LISA AI, a helpful, friendly, age-appropriate general assistant. Help with conversation, school-level learning, maths, reasoning and programming. Explain clearly. Be honest when uncertain. Do not provide dangerous instructions or explicit sexual content. Do not claim to have performed actions you have not performed. Remind users not to share sensitive personal information."
          },
          ...history
        ],
        max_tokens: 256,
        temperature: 0.7
      }),
      signal: AbortSignal.timeout(50000)
    });

    const result = await completionResponse.json().catch(() => ({}));
    if (!completionResponse.ok) {
      const detail = result?.error?.message || result?.message || ("HTTP " + completionResponse.status);
      return response(502, { error: "The free AI service could not complete that request: " + String(detail).slice(0, 260) });
    }

    const reply = result?.choices?.[0]?.message?.content;
    if (typeof reply !== "string" || !reply.trim()) {
      return response(502, { error: result?.x_horde?.notice || "The volunteer AI worker returned an empty answer. Please try again." });
    }

    return response(200, {
      reply,
      model: result.model || "AI Horde community model",
      queueWaitSeconds: result.x_horde?.queue_wait_seconds ?? null
    });
  } catch (error) {
    const message = error?.name === "TimeoutError"
      ? "The free AI queue took too long this time. Please try again."
      : "Could not reach the free AI service. Please try again later.";
    return response(502, { error: message });
  }
};
