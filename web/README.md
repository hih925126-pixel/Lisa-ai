# LISA AI Web v0.2 — Free AI Horde + Netlify

A ChatGPT-style LISA web app designed to run without paid AI API credits. It uses the AI Horde OpenAI-compatible chat front, which routes requests to volunteer-operated models. LISA uses the documented anonymous key, so you do not need to create or store a separate AI API key.

## What is included

- Responsive dark navy and neon-cyan chat interface.
- Password-protected private workspace using a signed, HTTP-only session cookie.
- Netlify Functions for login, logout, session checks and chat requests.
- AI Horde anonymous access with no paid API key.
- Two allow-listed general assistant models: Llama 3.2 1B Instruct and Llama 3.2 3B, when online workers are available.
- Conversation history stored in the current browser only.
- No Python, local AI model or extra Windows runtime required on the computer using the website.

## Important limitations

- AI Horde is a community service run by volunteer workers. Anonymous requests have the lowest queue priority, so replies can be slow, and the service can be busy or temporarily unavailable.
- The anonymous allowance is limited by the service's free input/output allowances. Requests above the free allowance may be refused. LISA limits replies to 256 generated tokens to help stay within the free allowance.
- Prompts are sent to volunteer-operated AI workers. Do not enter passwords, private details, personal information or anything you would not want processed by a third-party worker.
- Netlify Free has a hard monthly limit of 300 credits. When the limit is reached, sites pause until the next billing cycle. The Free plan does not allow extra credits to be auto-recharged, so it will not silently turn into a paid service.
- The password is a single shared password, not separate user accounts. It is intended for one private workspace.
- Conversation history stays in this browser and does not synchronise with the Windows app or other devices yet.
- This is not LISA's own trained model yet. The AI Horde models are existing models. LISA-specific model training is a later project.

## Deploy free on Netlify

1. Sign in to Netlify and choose **Add new project** / **Import an existing project**.
2. Connect your GitHub account and select **hih925126-pixel/Lisa-ai**.
3. Netlify reads the repository's root netlify.toml automatically. It sets the base directory to `web`, the publish directory to `public`, and the Functions directory to `netlify/functions`.
4. Deploy the site.
5. In the Netlify site dashboard, open **Site configuration → Environment variables** (the menu wording can vary).
6. Add these two variables:
   - `LISA_ACCESS_PASSWORD`: make a long, unique password for your LISA website. Do not reuse your GitHub password.
   - `LISA_SESSION_SECRET`: make a random secret. In Windows PowerShell, you can generate one with:
     ```powershell
     [guid]::NewGuid().ToString("N") + [guid]::NewGuid().ToString("N")
     ```
     Copy the output into the Netlify environment variable. Do not put it in GitHub or share it.
7. Trigger a new deploy after saving the variables.
8. Open your Netlify website URL and sign in using your LISA password.

No Ollama API key, Cloudflare account, paid API subscription or payment card is needed for this version. Netlify Free has a hard monthly usage limit and pauses projects when it is reached; do not upgrade or enable paid add-ons if you want to keep the project at £0.

## Run locally (optional)

You can run the included Node server on a development computer with Node.js 20 or later. No Python package or API key is needed. Set the two environment variables first:

```powershell
$env:LISA_ACCESS_PASSWORD = "your-long-private-password"
$env:LISA_SESSION_SECRET = [guid]::NewGuid().ToString("N") + [guid]::NewGuid().ToString("N")
node server.js
```

Then open http://localhost:3000. The website itself still sends chat requests to AI Horde's volunteer workers.

## Technical routes

- `GET /api/session` — check the signed-in state.
- `POST /api/login` — create a private session.
- `POST /api/logout` — end the session.
- `POST /api/chat` — call AI Horde through a Netlify Function.

## Next milestones

1. Add proper individual accounts and persistent storage only if a suitable free service is available.
2. Synchronise approved memories across the website and Windows app.
3. Prepare LISA's curated training dataset.
4. Investigate genuinely free community or local training options. Fine-tuning availability is not guaranteed.
