# SnowLauncher

**SnowLauncher** is a lightweight, high-performance C# .NET Windows application designed to boost productivity for IT support engineers, system administrators, and ServiceNow users. It automatically detects ServiceNow ticket numbers and email addresses copied to your clipboard and presents an unobtrusive, floating quick-action dashboard near your taskbar.

Give us a Star [![GitHub Stars](https://img.shields.io/github/stars/Dinesh6777/SnowLauncher?style=social)](https://github.com/Dinesh6777/SnowLauncher)

---

## Key Features

- ⚡ **Automatic Clipboard Monitoring**: Instant background detection of ServiceNow tickets (`INC`, `RITM`, `REQ`, `CHG`, `CTASK`, `SCTASK`, `PRB`) and email addresses copied from any app (Teams, Edge, Outlook, PDF, Notepad, etc.).
- 🚀 **One-Click ServiceNow Navigation**: Instantly open ServiceNow tickets in your primary browser or target specific browser profiles.
- 🌐 **Chrome & Edge Profile Detection**: Automatically scans and lists browser profiles (e.g. Work, Personal, Admin) for target navigation.
- 💬 **Quick Comms Integration**: One-click to start a Microsoft Teams chat (`msteams:/l/chat/...`) or open an Outlook email draft with ticket context.
- 🛠️ **System Tray Control**: Runs discreetly in your Windows System Tray with instant test popups and configuration menus.
- 💻 **VDI & Enterprise Compatible**: Supports portable deployment, user-level startup shortcut registration, and local/Roaming INI fallback when running from read-only directories.

---

## How to Run

### 1. Launching the Application
- Double-click **`SnowLauncher.exe`**.
- Upon first launch, a setup window will prompt you to enter your organization's **ServiceNow Sub-Domain** (e.g., enter `acme` for `https://acme.service-now.com`).
- SnowLauncher will start and run quietly in your Windows **System Tray** (near the clock).

### 2. Using Quick Ticket Navigation
1. Copy any ServiceNow ticket number to your clipboard from any application (Teams, Edge, Outlook, Notepad, PDF, etc.):
   - **Supported Formats**: `INC...`, `RITM...`, `REQ...`, `CHG...`, `CTASK...`, `SCTASK...`, `PRB...` (e.g., `INC1234567`).
2. A quick-action dashboard popup will instantly appear at the bottom-right of your screen.
3. Click:
   - **Open INC1234567**: Opens the ticket directly in your default web browser.
   - **Chrome**: Launches Chrome using your selected browser profile.
   - **Edge**: Launches Microsoft Edge using your selected browser profile.

### 3. Using Quick Comms (Email & Teams)
1. Copy any email address (e.g., `user@company.com`) to your clipboard.
2. The quick-action dashboard popup will appear:
   - Click **Teams Chat** to start a Microsoft Teams conversation.
   - Click **Outlook Email** to compose an Outlook email draft.

### 4. System Tray Controls
Right-click the **SnowLauncher** icon in your System Tray to access settings:
- **ServiceNow Sub-Domain...**: Update your ServiceNow sub-domain at any time.
- **Clipboard Monitoring Active**: Toggle automatic clipboard monitoring on/off.
- **Run at Windows Startup (VDI & PC)**: Toggle auto-start when logging into Windows.
- **Chrome Profile / Edge Profile**: Select your preferred browser profile for opening links.
- **Test Ticket / Email Popup**: Preview popup behavior on demand.
---

## Configuration (`SnowLauncher.ini`)

SnowLauncher stores configuration settings in `SnowLauncher.ini` alongside the executable (or in `%APPDATA%\SnowLauncher\SnowLauncher.ini` if running from a read-only directory).

### Example `SnowLauncher.ini`

```ini
[Settings]
SubDomain=acme
SendFeedback=https://github.com/Dinesh6777/SnowLauncher/discussions/2
ChromeProfile=Default
EdgeProfile=Profile 1
IsMonitoring=1
RunAtStartup=1
```

### Configuration Options

| Parameter | Default Value | Description |
| :--- | :--- | :--- |
| `SubDomain` | *(Prompted on first run)* | Your organization's ServiceNow instance sub-domain (e.g., `https://<SubDomain>.service-now.com`). |
| `SendFeedback` | `https://github.com/Dinesh6777/SnowLauncher/discussions/2` | Target link for the "Send Feedback" hyperlink. Supports web URLs (`https://...`) or email addresses (`support@company.com` or `mailto:...`). |
| `ChromeProfile` | *(Auto / Default)* | Target Chrome profile directory (e.g., `Default`, `Profile 1`). |
| `EdgeProfile` | *(Auto / Default)* | Target Edge profile directory (e.g., `Default`, `Profile 1`). |
| `IsMonitoring` | `1` | Enable (`1`) or disable (`0`) background clipboard text monitoring. |
| `RunAtStartup` | `0` | Enable (`1`) or disable (`0`) auto-start at Windows logon. |

---

## App Dashboard Footer

The floating dashboard displays an interactive footer:
```
Love this? Send Feedback
```
Clicking **Send Feedback** launches the configured `SendFeedback` URL or opens your mail client according to `SnowLauncher.ini`.

---

## Prerequisites & Building

### Requirements
- **OS**: Windows 10 / Windows 11 / Windows Server (VDI compatible)
- **Framework**: .NET 10.0 SDK (for building)

### Build Commands

To build the executable:
```bash
dotnet build -c Release
```

To produce a single-file portable executable with embedded runtimes:
```bash
dotnet publish -c Release
```

Or run `build.bat` included in the project directory.

---

## License

This project is licensed under the [MIT License](LICENSE).
