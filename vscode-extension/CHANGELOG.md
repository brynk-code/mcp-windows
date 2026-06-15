# Changelog

All notable changes to the Windows MCP Server extension will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- **5 Focused UI Tools** - Split `ui_automation` into specialized tools for better LLM understanding:
  - `ui_find` â€” Find elements by name, type, or ID (with timeout/retry via `timeoutMs`)
  - `ui_click` â€” Click buttons, tabs, checkboxes
  - `ui_type` â€” Type text into edit controls
  - `ui_read` â€” Read text from elements (UIA + OCR fallback)
  - `file_save` â€” Save files via Save As dialog (English Windows only)
- **Dedicated `app` tool** - Launch applications with `app(programPath='notepad.exe')`
  - Separated from window_management for clearer intent
  - Automatic window detection after launch
  - Returns window handle for subsequent operations
- **Close with discardChanges** - `window_management(action='close', handle='...', discardChanges=true)`
  - Automatically dismisses "Save?" dialogs by clicking "Don't Save"
  - English Windows only (detects English button text)
- **Path auto-normalization** - Forward slashes automatically converted to backslashes
  - `ui_type(text='C:/Users/file.txt')` â†’ types `C:\Users\dudei