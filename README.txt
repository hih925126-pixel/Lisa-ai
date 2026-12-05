# LISA AI — Ollama Edition (Windows 11)

A lightweight Windows desktop starter for Lisa AI, with Ollama Cloud and optional local Ollama support.

## What is included
- Windows desktop UI using C# WinForms / .NET 8.
- Ollama Cloud connection using the official OpenAI-compatible endpoint: `https://ollama.com/v1`.
- Optional local Ollama connection: `http://localhost:11434/v1`.
- Optional custom OpenAI-compatible provider.
- Chat history for the current session.
- Small local commands: `calculator`, `notepad`, and `file explorer`.
- Optional Windows text-to-speech.
- Provider/model settings saved locally. API key is deliberately NOT saved; it is held in memory for the current app session only.
- No bundled AI model, no auto-download, no automatic Ollama startup, and no always-on background AI service.

## Recommended setup for a 4GB RAM laptop: Ollama Cloud
1. Install the .NET 8 SDK on the computer you use to build Lisa.
2. Create an Ollama account and an API key from the account's API key settings page.
3. Keep the API key private. Do not paste it into public chats, screenshots, or source files.
4. Extract this ZIP.
5. Double-click `Build single EXE.bat`.
6. After the build succeeds, find `LisaAI.exe` in `publish\`.
7. Open Lisa, click Settings, choose `Ollama Cloud`, keep the default cloud model or enter a model identifier available to your Ollama account, paste the API key, and save.

Ollama Cloud requests use `https://ollama.com/v1/chat/completions` with a Bearer API key. Cloud usage may be subject to Ollama account limits, credits, or plan terms.

## Optional local Ollama
Local mode is NOT recommended on a 4GB RAM PC because model memory use can make Windows slow. If you later have a more capable PC:
1. Install Ollama from its official website.
2. Start Ollama yourself.
3. Download a model using Ollama's own app or instructions.
4. In Lisa Settings choose `Ollama Local` and enter the exact local model name.
5. Lisa connects to `http://localhost:11434/v1/chat/completions`. Local requests do not require an API key.

Lisa does not install, start, stop, or download Ollama or any model.

## Build requirements
- Windows 10/11 x64.
- .NET 8 SDK (only needed to build).
- Internet connection for package restore on the first build.
- The published single-file app is self-contained and does not require Python or a separately installed .NET runtime.

## Important limitations
This is a functional starter app, not a finished autonomous agent:
- It does not have a real 3D avatar.
- It does not perform unrestricted screen control, browser automation, or arbitrary computer actions.
- Its local commands are deliberately limited to Calculator, Notepad, and File Explorer.
- Voice output uses Windows' built-in speech synthesis and is optional.
- API keys are session-only; re-enter the key after restarting Lisa.
- The project has not been compiled or tested on your specific laptop in this environment.

## Project files
- `LisaAI.csproj` — .NET project configuration.
- `Program.cs` — Lisa desktop app and provider integration.
- `Build single EXE.bat` — publishes one self-contained Windows x64 executable.
