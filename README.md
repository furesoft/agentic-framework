# Agentic Framework

**A Windows desktop workspace for building and working with AI agents.** Connect local or hosted language models, shape agents around your work, and extend them with tools and plugins.

[![CI](https://github.com/furesoft/agentic-framework/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/furesoft/agentic-framework/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-11-512BD4)](https://dotnet.microsoft.com/)

## What you can do

- **Chat with your agents** using streaming responses, persistent conversations, Markdown, Adaptive Cards, and image or text-file attachments.
- **Choose your model provider**: use LM Studio, Ollama, OpenRouter, or another OpenAI-compatible endpoint. Keep models local or connect to a hosted service.
- **Build specialized agents** with their own instructions, enabled tools, model settings, and reasoning preferences.
- **Delegate work to subagents** and follow their progress and tool activity in the conversation.
- **Extend the workspace** with built-in tools, MCP servers, and NuGet-based plugins.
- **Automate work** with scheduled triggers and optional Telegram delivery.
- **Stay in control** with configurable tool-approval modes and explicit plugin permissions.
- **Work in English or German**, with language changes supported in the app.

## Get started

### Run the app

Download a Windows installer from [GitHub Releases](https://github.com/furesoft/agentic-framework/releases) when a release is available.

### Connect a model

1. Start a model server, for example LM Studio's OpenAI-compatible server.
2. In Agentic Framework, open **Settings** and configure a provider and model. The default LM Studio endpoint is `http://localhost:1234/v1`.
3. Open a chat, choose an agent, and start a conversation.

You can also configure hosted OpenAI-compatible providers. Requests sent to a hosted provider are processed according to that provider's policies.

## Build from source

The desktop application targets **Windows 10 (version 2004 / build 19041) or later** and Windows 11. Building the solution requires the **.NET 11 SDK**.

```powershell
git clone https://github.com/furesoft/agentic-framework.git
cd agentic-framework
dotnet restore AvaloniaAgentWorkspace.slnx
dotnet build AvaloniaAgentWorkspace.slnx
dotnet test AvaloniaAgentWorkspace.slnx
dotnet run --project src/App/AvaloniaAgentWorkspace.App.csproj
```

The test suite is platform-neutral; running the desktop app requires Windows.

## Extend it

The repository includes example plugins in [`src/Plugins`](src/Plugins):

- **Time** — basic agent functions.
- **Calculator** — agent functions and a UI page.
- **Notes** — a UI page and an example of requesting filesystem permission.

The host also supports MCP tool servers and plugins loaded from NuGet packages. Plugin permission prompts are a consent mechanism, **not an operating-system sandbox**: plugins execute in the application process. Only install plugins you trust.

## Project layout

| Project | Responsibility |
| --- | --- |
| [`src/Core`](src/Core) | Platform-neutral services, agent and chat models, localization, tools, and plugin contracts |
| [`src/App`](src/App) | Avalonia desktop UI and Windows-specific integrations |
| [`src/Telegram`](src/Telegram) | Optional Telegram channel and bot integration |
| [`src/Plugins`](src/Plugins) | Example plugin projects |
| [`tests`](tests) | Automated tests for Core and Telegram functionality |

The app is built with .NET 11, Avalonia, CommunityToolkit.Mvvm, and Semantic Kernel. C# preview language features are enabled.

## Data and permissions

Application data is stored locally by default under `%APPDATA%\AvaloniaAgentWorkspace`. Provider credentials are protected using Windows DPAPI. When using a local model endpoint, prompts are sent to that endpoint; hosted providers receive the requests configured for them.

Tool access can be configured through the app's approval settings. Plugin permissions express user consent, but do not isolate plugin code from the host process.

## Releases and updates

Windows packages are published through [GitHub Releases](https://github.com/furesoft/agentic-framework/releases). The in-app updater uses Velopack; when a matching release is published, its release notes are shown in the update dialog before installation.
