# 🪟 Windows MCP Server

[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-blue)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-blue)](#)
[![CI](https://github.com/sbroenne/mcp-windows/actions/workflows/ci.yml/badge.svg)](https://github.com/sbroenne/mcp-windows/actions/workflows/ci.yml)
[![LLM Tests](https://github.com/sbroenne/mcp-windows/actions/workflows/llm-tests.yml/badge.svg)](https://github.com/sbroenne/mcp-windows/actions/workflows/llm-tests.yml)

**Windows automation that actually works.** Uses the Windows UI Automation API to find buttons by name, not pixels. Tested with real AI models before every release.

## Why This Exists

Screenshot-based automation doesn't work reliably. Vision models guess wrong, coordinates break when windows move or DPI changes, and you burn through thousands of tokens on retry loops. We tried it (check the commit history) — it failed too often to be useful.

Windows MCP Server asks Windows directly: "What buttons exist in this window?" Windows knows. It's deterministic.

## How It Works

```
# 1. Find the window
window_management(action='find', title='Notepad') → handle='123456'

# 2. Click elements by name
ui_click(windowHandle='123456', nameContains='Save')

# 3. Type into fields
ui_type(windowHandle='123456', controlType='Edit', text='Hello World')

# 4. Fallback for games/canvas — screenshot + mouse
screenshot_control(windowHandle='123456') → element coordinates
mouse_control(action='click', x=450, y=300)
```

Same command works every time. Any machine. Any DPI. Any theme.

Browsers follow the same semantic flow: launch `msedge.exe` or `chrome.exe`, then use `ui_find`, `ui_click`, and `ui_type` on links, buttons, and fields exposed through UIA names and ARIA labels.

## Key Features

- **🧠 Semantic UI** — Find elements by name, not coordinates. Works regardless of DPI, theme, or window position.
- **� Multi-Monitor** — Full support for multiple displays with per-monitor DPI scaling.
- **🧪 LLM-Tested** — 54 tests with real AI models (GPT-4.1, GPT-5.2). 100% pass rate required for release.
- **💻 Broad App Support** — Tested against classic Windows apps, modern Windows 11 apps, and Electron apps (VS Code, Teams, Slack). Chromium browser pages follow the same ARIA-driven pattern, but browser chrome remains best-effort.
- **🔄 Full Fallback** — Screenshot + mouse + keyboard for games and custom controls.
- **🪙 Token Optimized** — Short property names, JPEG screenshots, auto-scaling. ~60% fewer tokens than standard JSON.

## Installation

**VS Code Extension** — [Install from Marketplace](https://marketplace.visualstudio.com/items?itemName=sbroenne.windows-mcp). Works with GitHub Copilot automatically.

**Plugin (GitHub Copilot CLI / Claude Code)** — Install the shared plugin bundle in [`plugin/`](plugin/README.md):

```powershell
copilot plugin install sbroenne/mcp-windows:plugin
```

For local Claude Code development:

```powershell
claude --plugin-dir .\plugin
```

On first use, the plugin downloads the current standalone release into `plugin\bin\`.

**Standalone** — [Download from Releases](https://github.com/sbroenne/mcp-windows/releases). Add to your MCP config:

```json
{ "servers": { "windows": { "command": "path\\to\\Sbroenne.WindowsMcp.exe" } } }
```

## Tools

| Tool | Purpose |
|------|---------|
| `ui_click` | Click buttons, checkboxes, menu items by name |
| `ui_type` | Type into text fields |
| `ui_find` | Discover elements in a window (with timeout/retry) |
| `ui_read` | Read text from elements (with OCR fallback) |
| `file_save` | Save files via Save As dialog |
| `screenshot_control` | Get element metadata (image optional) |
| `window_management` | Find, activate, move, resize windows |
| `mouse_control` | Coordinate-based clicks (fallback for games) |
| `keyboard_control` | Hotkeys and key sequences |
| `app` | Launch applications |

Full reference: [FEATURES.md](FEATURES.md)

## Assessment Wrapper Mode

Set `MCP_WINDOWS_WRAPPER_ONLY=1` to expose only the safeguarded assessment interaction surface for browser-visible reading, clicking, and typing:

| Tool | Purpose |
|------|---------|
| `assessment_screen_reading_snapshot` | Creates the required visible screen-reading evidence record. |
| `assessment_delayed_click` | Clicks only targets resolved from recent screen-reading evidence after the click delay. |
| `assessment_delayed_type` | Types character-by-character from recent screen-reading evidence with human pacing and conservative typo policy. |

In this mode `app`, `window_management`, and `file_save` remain available for setup and desktop file workflows. Raw browser interaction tools such as `ui_find`, `ui_read`, `screenshot_control`, `ui_click`, `ui_type`, `mouse_control`, and text-entry `keyboard_control` are not advertised through MCP discovery; if called directly in-process they return `raw_interaction_blocked`.

Evidence is appended as JSONL under `%LOCALAPPDATA%\Sbroenne.WindowsMcp\evidence\YYYY-MM-DD.jsonl` by default. Sensitive typing records redact typed text and skip final value logging.

Typing customization is live-configured from `typing-runtime-settings.json` in the
publish directory, from `%LOCALAPPDATA%\Sbroenne.WindowsMcp`, or from the portable
path supplied through `MCP_WINDOWS_TYPING_SETTINGS_FILE`.
The delayed-typing wrapper reloads it on every action, so WPM, effective-WPM,
assignment, subject, pause, typo-style, dry-run, and checkpoint tweaks do not require
a rebuild after this settings-reader build is installed. The typing loop always cancels
when focus leaves the original target window.

## ⚠️ Caution

This MCP server controls your Windows desktop. Use responsibly.

## Known Limitations

**UAC & Elevated Processes** — Windows security prevents any non-elevated process from interacting with UAC prompts or elevated (Administrator) windows. This is a fundamental Windows security boundary, not an MCP limitation.

| Scenario | What Happens | Workaround |
|----------|--------------|------------|
| `winget install` triggers UAC | AI cannot click the UAC prompt | Run terminal as Administrator first |
| App running as Administrator | UI automation tools return `ElevatedWindowActive` error | Run MCP server elevated, or use the app non-elevated |
| UAC prompt appears | AI cannot interact with secure desktop | User must manually approve |

See [FEATURES.md](FEATURES.md#known-limitations) for details.

## Testing

```bash
dotnet test                                      # All tests
dotnet test --filter "FullyQualifiedName~Unit"   # Unit only
```

**Framework coverage**: Tests run against WinForms, WinUI 3, Electron apps, and real Chromium browser app windows by default. The Chromium smoke stack now exercises both Edge and Chrome (when installed) across a deterministic local page and a required public-web slice (`demo.playwright.dev/todomvc`) using the same semantic-first UI Automation model with isolated browser state and browser-window-only cleanup.

```powershell
dotnet test .\tests\Sbroenne.WindowsMcp.Tests\Sbroenne.WindowsMcp.Tests.csproj --filter "FullyQualifiedName~ChromiumBrowser"
```

**LLM tests**: 54 tests with real AI models (GPT-4.1, GPT-5.2). 100% pass rate required for release.

```powershell
cd tests/Sbroenne.WindowsMcp.LLM.Tests
uv run pytest -v
```

Requires Azure OpenAI access. See [LLM Tests README](tests/Sbroenne.WindowsMcp.LLM.Tests/README.md).

## Related Projects

- **[pytest-aitest](https://github.com/sbroenne/pytest-aitest)** — LLM agent testing framework (powers our integration tests)
- **[Excel MCP Server](https://excelmcpserver.dev)** — AI-powered Excel automation
- **[OBS Studio MCP Server](https://github.com/sbroenne/mcp-server-obs)** — AI-powered streaming control

## Documentation

| Document | Description |
|----------|-------------|
| [FEATURES.md](FEATURES.md) | Complete tool reference — all actions, parameters, examples |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Build instructions, coding guidelines, PR process |
| [LLM Tests README](tests/Sbroenne.WindowsMcp.LLM.Tests/README.md) | How to run LLM integration tests |
| [Release Setup](.github/RELEASE_SETUP.md) | Azure OIDC and GitHub Actions configuration |

## License

MIT — see [LICENSE](LICENSE)

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md)
