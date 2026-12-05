# LISA AI Web v0.1

A lightweight, ChatGPT-style web interface for LISA AI. It is designed to run alongside the existing Windows desktop app and use Ollama Cloud so the user's 4GB-RAM computer does not need to run a local model.

## Included

- Responsive dark navy and neon-cyan chat interface.
- Private single-password sign-in.
- Server-side Ollama Cloud requests; the API key is never sent to the browser.
- Signed HTTP-only session cookie with a seven-day expiry.
- Basic login-attempt throttling and request-size limits.
- Conversation history saved in this browser only.
- No Python, local model, or additional Windows runtime required on the client computer.

## Current limitations

- This is the first web milestone, not yet a full multi-user account system.
- Conversation history is stored in the current browser and is not synchronised with the Windows app or other devices yet.
- The web version uses the configured Ollama model; it does not yet load a custom LISA fine-tuned adapter.
- It does not train a model automatically. Training is a separate next milestone.

## Deploy with Render

1. Create a new Web Service in Render and connect this GitHub repository: `hih925126-pixel/Lisa-ai`.
2. Set **Root Directory** to `web`.
3. Select the Node runtime.
4. Set **Build Command** to `npm install`.
5. Set **Start Command** to `npm start`.
6. Add these environment variables in Render's private Environment settings:
   - `LISA_ACCESS_PASSWORD`: choose a long, unique password. Do not reuse your GitHub password.
   - `LISA_SESSION_SECRET`: generate a random secret of at least 32 bytes. On a trusted computer with Node.js, run `node -e "console.log(require('crypto').randomBytes(32).toString('hex'))"` and paste the result into Render.
   - `OLLAMA_API_KEY`: your own Ollama API key. Never put it in source code, GitHub, screenshots, or chat.
   - `OLLAMA_MODEL`: defaults to `gpt-oss:20b-cloud`; use a model identifier available to your Ollama account.
7. Deploy, open the HTTPS address, and sign in using the password you configured.

Hosting may cost money. Check the provider's current pricing before deploying. The repository is currently public, so never commit passwords, API keys, or personal data.

## Run locally (optional)

Requires Node.js 20 or later on a development computer. The server reads environment variables from the process; it does not automatically load a `.env` file.

```sh
cd web
npm start
```

Set `LISA_ACCESS_PASSWORD`, `LISA_SESSION_SECRET`, and `OLLAMA_API_KEY` in the environment before starting the server.

## Routes

- `GET /` — web interface
- `GET /api/session` — sign-in status
- `POST /api/login` — create private session
- `POST /api/logout` — end session
- `POST /api/chat` — authenticated chat through Ollama Cloud

## Next milestones

1. Replace the single shared password with a proper account provider and database.
2. Synchronise conversations and approved memory between web and Windows.
3. Create LISA's curated training dataset and remote LoRA/QLoRA training pipeline.
4. Evaluate and integrate a LISA-specific trained adapter.
