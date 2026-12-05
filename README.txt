# LISA AI — Free Community AI Edition

This repository contains two parts:

- A lightweight Windows 11 desktop application (C# WinForms / .NET 8).
- A ChatGPT-style web application in the web/ folder.

## Free AI connection

Both versions are being configured to use AI Horde's OpenAI-compatible chat front with its documented anonymous key. You do not need to create or paste an AI API key for this free option.

AI Horde is operated by volunteers. Anonymous requests have lower priority than registered requests, so LISA may wait in a queue or report that no suitable worker is available. The free allowance and available models can change. LISA currently checks for two general-purpose Llama 3.2 models before sending a request.

Prompts are sent to volunteer-operated computers. Do not enter passwords, private details, personal information, or anything sensitive into LISA's AI chat.

## Windows desktop app

- Default provider: AI Horde (Free).
- Optional older providers remain available in Settings: Ollama Cloud, local Ollama, and a custom OpenAI-compatible API.
- The free provider does not require an API key.
- Local Ollama is not recommended for a 4GB RAM computer.
- Optional Windows text-to-speech.
- Small local commands: Calculator, Notepad, and File Explorer.
- The app does not train a model on your computer.

## Web app

See web/README.md for the free Netlify setup.

- Private password-protected workspace.
- Free AI Horde requests without a personal API key.
- Conversation history currently stays in the browser being used.
- The first web release does not yet have separate accounts or synchronised memory.
- Netlify Free uses a hard monthly usage limit. When its limit is reached, the site pauses until the next cycle.

## Build the Windows executable

The GitHub Actions workflow builds a self-contained Windows x64 executable.

1. Open the repository's Actions tab.
2. Select "Build LISA AI for Windows".
3. Open the completed run.
4. Download the LisaAI-Windows-x64 artifact.
5. Extract the ZIP to find LisaAI.exe.

The published single-file application does not require Python or a separately installed .NET runtime.

## Training roadmap

LISA is not yet an independently trained foundation model. The first goal is to create a carefully checked dataset and a safe evaluation set. Later, investigate a small LoRA adapter using free cloud/community resources when available. Free training time and GPUs are not guaranteed.
