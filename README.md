# Clear Token · AI token tracker for Windows

A lightweight Windows desktop widget for **Claude Code, OpenAI Codex and WorkBuddy**. Track token usage, estimated costs and active tasks at a glance. See how much of your five-hour and weekly Codex quota remains without leaving your desktop.

[Download v2.1 for Windows x64](https://github.com/Murphy56888/ClearToken/releases/download/v2.1/ClearToken-2.1.exe) · [Verify SHA-256](https://github.com/Murphy56888/ClearToken/releases/download/v2.1/SHA256SUMS) · [Release notes](https://github.com/Murphy56888/ClearToken/releases/tag/v2.1) · [简体中文](README.zh-CN.md) · [MIT license](LICENSE)

![Compact widget showing simulated activity for each supported app](docs/activity.gif)

Hover to expand. See today’s totals, a seven-day trend and a breakdown by model, app or session. The preview uses sample data.

![Clear Token 2.1 dashboard, compact view and settings](docs/preview.jpg)

## Choose your language

Clear Token follows the Windows display language and falls back to English. Right-click the widget, open **Language** (the globe icon), then select a language. The change takes effect immediately and persists across restarts.

English · 简体中文 · 繁體中文 · 日本語 · 한국어 · Español · Français · Deutsch · Português (Brasil)

The widget uses local logs directly. You can run it without CC Switch. Estimates support USD and CNY with a manual exchange rate. You can enter decimals with a period or comma in settings. The rate CSV uses periods.

## Getting started

Exit the previous version first. If it runs at sign-in, disable that option in the old version and enable it in the new one after choosing a permanent folder. Run the portable EXE on Windows 10 or 11 x64 with .NET Framework 4.8. The binary is unsigned. Verify the checksum or build locally.

Hover to expand, drag the header to move, click it to keep the panel open and press Esc to collapse. Right-click for settings. Compare models, apps or sessions by cost or tokens. Hover over the footer for per-app counts and parsing issues. Activity indicators use local signals and may lag or misidentify tasks.

## What is measured

The widget refreshes every 30 seconds. It scans local JSONL files for the current calendar month and the last seven days in local time. It caches selected metadata in memory and reparses changed files. Missing logs, cloud-only activity and changes to log formats may lead to incomplete results.

| Source | Default directory under your home folder | Method |
| --- | --- | --- |
| WorkBuddy | `.workbuddy/projects` | Individual calls, excluding conversation summaries |
| Claude Code | `.claude/projects` | Assistant messages deduplicated by ID |
| Codex | `.codex/sessions`, `.codex/archived_sessions` | Differences between cumulative counters, falling back to per-call records |

Absolute `CLAUDE_CONFIG_DIR` and `CODEX_HOME` overrides are supported. Session labels show only the app and the first recorded call of the day. Activity detection can use process state, stop buttons and read-only access to the WorkBuddy task database.

<img src="docs/sessions.jpg" alt="Sessions with sample data" width="350">

## Cost estimates and quota

Costs are reference estimates. Subscription terms, pricing tiers, discounts and vendor rates may change the actual charge. An asterisk marks partial coverage. Missing prices and detected incomplete cache splits leave the call in the token and request totals. Cache hit rate uses inputs with known splits. Days with only unpriced calls appear as gaps.

Use the CSV option in the context menu to edit `%LOCALAPPDATA%\ClearToken\prices.csv`. Each entry overrides one model ID. Prices are USD per million tokens. Save as UTF-8. The next refresh reprices the displayed history. Example format follows.

```csv
model,input,output,cache_read,cache_write
example-model,2,10,0.2,2.5
```

Usage calculations run locally. The scanner reads files that can contain private conversations. It does not export or persist conversation text. Settings and custom rates stay under `%LOCALAPPDATA%\ClearToken`.

The optional quota check is on by default. About every three minutes, the widget asks a signature-verified local Codex client for the five-hour and weekly limits. Codex uses its own signed-in session and network connection. The widget does not read account keys. If the query fails, a labeled local snapshot may appear for up to 15 minutes, subject to the reset time. Snapshots reflect the account that wrote the log. Missing or expired values appear as dashes. Disable quota checks from the context menu.

## Build and test

Run in Windows PowerShell from the repository root. The isolated test uses synthetic logs. Local builds go to src/dist.

```powershell
.\src\build.ps1
.\src\build.ps1 -Test
.\src\test\Check.exe --local
Get-FileHash .\downloads\ClearToken-2.1.exe -Algorithm SHA256
```

For the UI checks, run `cd src` and then `.\test\Check.exe --languages` in a Windows desktop session. This exercises every language, the picker and the menu with simulated usage. App icons and task indicators may be detected locally. Translations are embedded from [strings.txt](src/strings.txt).

Code is MIT licensed. Third-party names and marks belong to their respective owners. Clear Token is an independent project.
