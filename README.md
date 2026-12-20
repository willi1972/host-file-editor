# Windows Hosts Editor

A native Windows WPF application for editing the Windows `hosts` file (`C:\Windows\System32\drivers\etc\hosts`) with automatic rolling backups and DNS cache flushing.

## Features

- **Add, Edit, Delete, and Duplicate Entries**: Manage IPv4 and IPv6 mappings with built-in IP and hostname validation plus quick-fill presets (`127.0.0.1`, `::1`, `0.0.0.0`).
- **Per-Entry Comments**: Add or edit inline `# comments` for every entry, with a live formatted preview of the exact hosts line.
- **One-Click Enable / Disable**: Toggle individual entries active or commented-out without deleting them. Preserves Microsoft header comments and custom section markers (e.g. `## Local - Start ##`).
- **Automatic 2-Version Backup Rotation**: Before saving changes, automatically creates a timestamped backup in `C:\ProgramData\HostsEditor\Backups` and retains **2 previous versions**, deleting the earliest version whenever a newer backup is saved. Includes an in-app **Backups** viewer with file preview and one-click restore.
- **Native DNS Cache Flush**: Automatically flushes the Windows DNS resolver cache (`DnsFlushResolverCache` via `dnsapi.dll`, with `ipconfig /flushdns` fallback) after saving, plus a manual **Flush DNS** button.
- **Native Windows Experience**: Embedded UAC Administrator manifest, Per-Monitor V2 HiDPI support, instant search/filter across IPs, hostnames, and comments, and zero external runtime dependencies.

## Usage

Run `bin\HostsEditor.exe` (Windows will prompt for Administrator permission so it can update `C:\Windows\System32\drivers\etc\hosts`).

### Keyboard Shortcuts

- `Ctrl+N` — Add new entry
- `Enter` or double-click — Edit selected entry / comment
- `Delete` — Delete selected entry
- `Ctrl+F` — Filter entries
- `Ctrl+S` — Save, back up, and flush DNS
- `F5` — Reload hosts file from disk

## Building & Testing

Uses the built-in Windows .NET Framework C# compiler (`csc.exe`) with no additional SDK installation required:

```powershell
.\build.ps1 -RunTests
```
