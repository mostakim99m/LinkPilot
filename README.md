# LinkPilot

A small Windows helper that opens links in the browser you already have open, instead of always starting your default browser.

**Download:** https://github.com/mostakim99m/LinkPilot/releases

## Features

- **One browser open:** the link opens right there, in the same window and profile.
- **Several browsers open:** a small picker shows only the open ones.
- **No browser open:** the picker shows every installed browser.
- **Hold Shift** while clicking a link to always choose from all browsers.
- Works for web links and for local `.html` / `.htm` files.
- **Picker shortcuts:** press `1`–`9` to choose, `Esc` to cancel, or **Copy link**.
- Keeps the browser profile of the open window (Chrome, Edge, Brave, Opera, Firefox and others).
- Follows the Windows light / dark theme.
- Tiny: a single small .exe that uses the .NET Framework built into Windows 10/11.

## How to use

1. Download **LinkPilot-Setup-x.y.z.exe** from Releases and run it (no admin rights needed).
   Windows SmartScreen may warn because the app is not code-signed: **More info › Run anyway**.
2. On the last page keep **Set LinkPilot as the default browser now** ticked. Windows Settings opens: set LinkPilot as the default for **HTTP, HTTPS, .html and .htm** (Windows 11: **Set default** at the top).
3. Click any link.

**Portable:** unzip **LinkPilot-Portable-x.y.z.zip** to where it will stay, e.g. `E:\LinkPilot`, and run `register.bat`. Windows remembers that exact path, so run `register.bat` again if you move the folder. `uninstall.bat` removes the registration.

To stop using it, uninstall LinkPilot (or run `uninstall.bat`) and pick another default browser in Windows Settings.

## Building

- **On GitHub:** Actions › **Build Windows** › **Run workflow**. The Setup .exe and portable zip appear under the run's Artifacts and, with *Publish a Release* ticked, as a Release. Pushing a tag like `v1.0.1` does the same.
  The version comes from the `VERSION` file.
- **On your PC:** double-click `build.bat`. It compiles `LinkPilot.exe` with the C# compiler that ships with Windows (no SDK needed) and registers it.

Written in C# 5 / WinForms for .NET Framework 4.

## Privacy

- LinkPilot only passes the clicked link on to the browser you pick. Nothing is stored or sent anywhere.
- Registration is per user only (`HKEY_CURRENT_USER`), no admin rights needed.

## বাংলায় সংক্ষেপে

লিংকে ক্লিক করলে যে ব্রাউজার আগে থেকেই খোলা আছে, সেখানেই লিংকটা খোলে। একাধিক ব্রাউজার খোলা থাকলে বেছে নেওয়ার ছোট একটা তালিকা দেখায়, আর কোনোটা খোলা না থাকলে সব ব্রাউজার দেখায়। Shift চেপে ক্লিক করলে সবসময় সব ব্রাউজার দেখাবে। Setup .exe ইনস্টল করে Windows Settings-এ LinkPilot-কে default browser করুন।

---

Made by **Mostakim Alam**
