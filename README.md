# MyWin
> **A collection of custom command-line utilities for Windows 10/11 Pro**
> Designed as a single unified BusyBox-style CLI engine.

---

## 🚀 About the Project
This project was born out of a few practical needs when working on Windows terminal environments:
1. **Muscle Memory Bridge**: If you switch frequently between Linux and Windows, typing commands like `pwd`, `clear`, or `touch` in CMD/PowerShell can be annoying. This tool acts as a bridge so those commands work natively.
2. **Enhanced CLI Tools**: Windows lacks some lightweight, safe helpers. For example, `wintrash` safely moves files to the Recycle Bin instead of deleting them permanently, and `wincrypt` is a quick local file locker with a file-shredding option.
3. **BusyBox Architecture**: To keep things clean, all 18+ tools are compiled into a single binary (`mywin.exe`). The program automatically routes execution based on the first argument (e.g. `mywin.exe winfetch`) or if you rename/symlink the binary (e.g. rename it to `winfetch.exe` and run it directly).

---

## 📂 Project Structure
```text
CustomTools/
 ├── bin/                    <- Location of compiled mywin.exe and shortcut binaries
 ├── src/                    <- C# Source files (.cs)
 │    ├── main.cs             <- Unified entry point / CLI router
 │    ├── about.cs            <- Centralized versioning & author metadata
 │    ├── clipfind.cs
 │    ├── crypt.cs            <- AES-256 and custom stream cipher file locker
 │    └── ... (other CS files)
 ├── LICENSE                 <- Proprietary License file
 └── README.md               <- Documentation
```

---

## 🛠️ Utilities Reference

You can invoke all commands using: `mywin.exe <command> [arguments]`.  
If you rename or symlink `mywin.exe` to `<command>.exe` (e.g., `wincrypt.exe`), it runs that command directly without needing the first argument.

| Command | Option / Args | Description | Example Usage |
| :--- | :--- | :--- | :--- |
| `clear` | None | Clears the command line screen buffer. | `mywin clear` |
| `winpwd` | `-c`, `--copy` | Displays the current directory path. `-c` copies it to clipboard. | `mywin winpwd -c` |
| `wintouch` | `-h`, `-c`, `-a`, `-m`, `-d`, `-r` | File/folder creator with customizable timestamps. | `mywin wintouch -d "2026-06-05 12:00:00" file.txt` |
| `winpaste` | None | Outputs the clipboard text content directly to the console. | `mywin winpaste > output.txt` |
| `winports` | `-k <port>` | Lists listening ports & process names. `-k` kills the process on that port. | `mywin winports -k 8080` |
| `wintrash` | `<files>` | Deletes files/folders by moving them to the Recycle Bin. | `mywin wintrash doc.docx` |
| `winuptime` | None | Displays system uptime and boot time. | `mywin winuptime` |
| `winclipfind`| `-i <pattern>` | Searches clipboard text for a specific pattern or regex. | `mywin winclipfind "error"` |
| `winfetch`  | None | Clean ASCII dashboard of system specifications. | `mywin winfetch` |
| `winwifi` | `-qr <SSID>` | Reveals saved WiFi passwords. `-qr` generates a QR connection link. | `mywin winwifi -qr MyHomeWiFi` |
| `wincrypt` | `-e`, `-d`, `-ec`, `-dc` | AES-256 or Custom XOR stream cipher file locker with shredding. | `mywin wincrypt -ec secret.txt mypassword` |
| `winnettool` | `ip`, `speed`, `scan` | Displays public IP (GeoIP), tests internet speed, or scans ports. | `mywin winnettool speed` |
| `winmonitor` | None | Real-time CPU, RAM load, and top 10 memory processes. | `mywin winmonitor` |
| `windrop` | `<file> [-p <port>]`| LAN file sharing server with firewalls and active rate limiting. | `mywin windrop file.zip` |
| `winadvancedinfo`| None | In-depth hardware diagnostics with gradual reveal animation. | `mywin winadvancedinfo` |
| `winpsx` | `tree`, `find`, `lock`, `kill` | Process hierarchy, process tree killer, and file lock scanner. | `mywin winpsx lock file.xlsx` |
| `winnettoring`| `-i <ip>`, `-p <proto>`, `--port <num>`, `-x` | Real-time raw IP packet sniffer with Wi-Fi network warning. | `mywin winnettoring -p tcp -x` |
| `windns` | `resolve`, `bench` | Resolves DNS records and benchmarks global DNS servers. | `mywin windns bench google.com` |
| `winhash` | `-f <file> [-c <hash>]`, `-d` | Fast checksum calculator and verifier (MD5/SHA1/256/512). | `mywin winhash -f file.exe` |

---

## 💻 Manual Compilation

Compile the entire project into a single binary using the built-in Windows C# compiler:

```cmd
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:exe /platform:x64 /out:bin\mywin.exe /r:System.Windows.Forms.dll /r:Microsoft.VisualBasic.dll /r:System.Management.dll src\*.cs
```

---

## 🚀 Global Installation & BusyBox Usage

### Method 1: Router Style (Single Binary Command)
1. Copy `bin\mywin.exe` to a directory in your system PATH (like `C:\Windows\System32\`).
2. Run any command: `mywin <command> [args]` (e.g. `mywin winfetch`).

### Method 2: BusyBox Symlink / Rename Style
1. Create a renamed copy or a hardlink/symlink of `mywin.exe` for each utility in your PATH (e.g., `wincrypt.exe -> mywin.exe`).
2. Run the command directly: `wincrypt -ec secret.txt mypassword`. The program automatically routes execution based on the calling binary name.

---

## ⚖️ Legal & Privacy Info

### 1. Privacy Policy Disclosure
*   **winnettool**: Queries `ipapi.co` via HTTPS to retrieve public IP, city, country, and ISP info. No personally identifiable information (PII) is sent other than the querying IP address.
*   **windns**: Communicates with public DNS servers (Google, Cloudflare, Quad9, AdGuard) via UDP to benchmark response speeds and resolve records.
*   This software is run locally and does not collect, store, or transmit any keyboard inputs, clipboard contents, or personal files.

### 2. Third-Party Software Attribution
*   **Obfuscar**: Used to protect compiled binaries. Licensed under the MIT License. Copyright (c) 2007-2018 Ryan Williams and contributors.
