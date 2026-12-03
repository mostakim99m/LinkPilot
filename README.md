# LinkPilot

Opens links in the browser that is already open instead of always using one default browser.

<p align="center"><img src="docs/screenshot.png" alt="LinkPilot" width="400"></p>

## Features

- One browser open — the link opens there, in the same window and profile.
- Several or none open — a small picker shows the right browsers (number keys to choose).
- Hold **Shift** while clicking to always pick from all browsers.
- Handles web links and local HTML files; follows the Windows light/dark theme.

## Download

Get the latest version from **[Releases](https://github.com/mostakim99m/LinkPilot/releases/latest)**:

| File | Description |
|---|---|
| `LinkPilot-Setup-x.y.z.exe` | Installer — per-user, no admin rights needed |
| `LinkPilot-Portable-x.y.z.zip` | Portable — unzip to a permanent folder and run `register.bat` |

Requires Windows 10 or 11.

> Windows SmartScreen may warn on first run because the app is not code-signed: choose **More info › Run anyway**.

## Getting started

1. Install LinkPilot and keep **Set LinkPilot as the default browser** ticked on the last page.
2. In Windows Settings, set LinkPilot as the default for HTTP, HTTPS, .html and .htm.

## Building

Run **Actions › Build Windows › Run workflow** (version from the `VERSION` file). To build locally, run `build.bat` — it uses the C# compiler built into Windows.

You can also upload a `.zip` of the updated source to the repo root (**Add file › Upload files**): it is unpacked into the repo, built and released automatically. Bump the version first.

---

Developed by **Mostakim Alam**
