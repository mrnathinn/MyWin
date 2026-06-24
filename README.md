# 🛠️ MyWin

> **A premium, high-performance BusyBox-style CLI engine for Windows 10/11 Pro**  
> Acts as a lightweight, secure utility suite and a muscle-memory bridge for Linux developers in Windows terminal environments.

[![License](https://img.shields.io/badge/license-MIT-blue.svg)](https://opensource.org/licenses/MIT)
[![Version](https://img.shields.io/badge/version-1.0.0--beta-blue.svg)](#)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-cyan.svg)](#)

---

## 🚀 About the Project

When frequently jumping between Linux and Windows terminals, typing commands like `pwd`, `clear`, or `touch` in PowerShell or CMD is a constant source of friction. **MyWin** bridges this gap natively while providing enhanced, secure Windows equivalents for daily sysadmin work.

### Key Architecture Features
* **BusyBox Design**: All 19 utilities are compiled into a single, compact binary (`mywin.exe`). 
* **Dual-Routing Styles**:
  1. **Router Style**: Invoke using the central command: `mywin <command> [args]` (e.g. `mywin fetch`).
  2. **Symlink / Rename Style**: Rename or symlink `mywin.exe` to `<command>.exe` (e.g. `winfetch.exe`). The program automatically routes execution based on the calling binary's filename.
* **Consistently Short Aliases**: Every tool supports both its classic Windows prefix (e.g., `winfetch`, `winhash`) and its clean, short alias (e.g., `fetch`, `hash`, `pwd`, `ps`, `sniff`, `dns`) to match Unix muscle memory.

---

## 📸 Screenshots & Demos

### 1. `winfetch` (Alias: `fetch`)
Displays a flat, clean ASCII dashboard of system specifications with high-performance diagnostics.

![winfetch Dashboard](docs/images/winfetch.png)

### 2. `winmonitor` (Alias: `monitor`)
Real-time terminal resource watcher showing CPU/RAM usage and top memory-consuming processes.

![winmonitor System Resource Watcher](docs/images/winmonitor.png)

### 3. `winadvancedinfo` (Alias: `info`)
In-depth diagnostic utility gathering comprehensive hardware and service logs.

![winadvancedinfo Hardware Diagnostics](docs/images/winadvancedinfo.png)

---

## 🛠️ Utilities Reference & Examples

You can run any command using `mywin <command> [args]`. Below are examples of how they work:

### 1. Checksum Utility (`winhash` / `hash`)
Fast checksum calculator and verifier supporting MD5, SHA1, SHA256, and SHA512.
```powershell
mywin hash -f mywin.exe
```
**Output Example**:
```text
File   : mywin.exe
MD5    : 9e107d9d372bb6826bd81d3542a419d6
SHA256 : a5f9d8c83e29f3c8378943892019c8f2b2b1a37c9f82d7c9f82d7c9f82d7c9f8
```

### 2. File Cryptography (`wincrypt` / `crypt`)
AES-256 (CBC/PKCS7) or Custom CTR XOR stream-cipher file locker with HMAC-SHA256 integrity checks and secure random-byte file shredding.
```powershell
mywin crypt -e secret.txt mypassword
```
**Output Example**:
```text
Shredding original file: secret.txt...
SUCCESS: File encrypted and original shredded successfully.
Output: secret.txt.locked
```

### 3. Native DNS Benchmark (`windns` / `dns`)
A native UDP DNS packet builder/parser that resolves DNS queries and benchmarks global servers.
```powershell
mywin dns bench google.com
```
**Output Example**:
```text
Benchmarking DNS Servers for: google.com
  - Cloudflare (1.1.1.1) : 12 ms
  - Google (8.8.8.8)     : 18 ms
  - Quad9 (9.9.9.9)      : 24 ms
Benchmark complete. Recommended DNS: Cloudflare
```

### Full Command Directory

| Command Prefix | Short Alias | Description | Example Usage |
| :--- | :--- | :--- | :--- |
| `clear` | `clear` | Clears the command line screen buffer. | `mywin clear` |
| `winpwd` | `pwd` | Displays the current directory path. | `mywin pwd` |
| `wintouch` | `touch` | File/folder creator with customizable timestamps. | `mywin touch file.txt` |
| `winpaste` | `paste` | Outputs the clipboard text content directly to the console. | `mywin paste > output.txt` |
| `winports` | `ports` | Lists listening ports, active connections, and processes. | `mywin ports -k 8080` |
| `wintrash` | `trash` | Deletes files by moving them to the Recycle Bin safely. | `mywin trash secret.doc` |
| `winuptime` | `uptime` | Displays system uptime and boot timestamp. | `mywin uptime` |
| `winclipfind`| `clipfind` | Searches clipboard text for a specific pattern or regex. | `mywin clipfind "error"` |
| `winfetch`  | `fetch` | Clean ASCII dashboard of system specifications. | `mywin fetch` |
| `winwifi` | `wifi` | Reveals saved WiFi passwords and connection QR codes. | `mywin wifi -qr MyHomeWiFi` |
| `wincrypt` | `crypt` | Secure AES-256 file locker with secure file shredding. | `mywin crypt -e file.txt pwd` |
| `winnettool` | `net` | Queries public GeoIP info, tests speed, or scans ports. | `mywin net speed` |
| `winmonitor` | `monitor` | Real-time CPU, RAM load, and top 10 memory processes. | `mywin monitor` |
| `windrop` | `drop` | Fast HTTP LAN file sharing server with rate limits. | `mywin drop file.zip` |
| `winadvancedinfo`| `info` | In-depth hardware diagnostics. | `mywin info` |
| `winpsx` | `ps` | Process hierarchy tree inspector and tree killer. | `mywin ps tree` |
| `winnettoring`| `sniff` | Real-time raw IP packet sniffer (elevated). | `mywin sniff -p tcp` |
| `windns` | `dns` | Resolves DNS records and benchmarks global servers. | `mywin dns bench` |
| `winhash` | `hash` | Fast checksum calculator (MD5, SHA1, SHA256, SHA512). | `mywin hash -f file.exe` |

---

## 🛠️ Compilation & Local Deployment

### 1. Prerequisites
MyWin targets **C# 5 / .NET Framework 4.8** to guarantee compatibility out of the box with standard Windows. No modern .NET SDK or runtime is required to compile or run.

### 2. Compiling the Suite
Run the built-in batch script in your terminal:
```cmd
build.bat
```
This compiles the source code using standard Windows components into `bin\mywin.exe`.

### 3. Installing Environment (BusyBox hardlinks)
Run the setup script:
```cmd
setup.bat
```
This compiles the suite and creates hardlink shortcuts (or file copies) in the `bin/` folder for every tool, allowing you to run each tool independently (e.g. run `winfetch.exe` directly).

---

## 📦 Releases

Instead of tracking bloated executable binaries in Git, MyWin releases are packaged into clean ZIP archives:
* Create a local release archive: Run `release.bat`
* Download pre-compiled binaries: Head over to the [GitHub Releases](https://github.com/mrnathinn/first-repoo/releases) section and download `mywin-v1.0.0-beta.zip`.

---

## ⚖️ Technical Disclosures & Documentation

* **Architecture Specifications**: Read [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) to understand the router internals and Mermaid routing logic.
* **Security & Privacy Disclosures**: Check [docs/SECURITY.md](docs/SECURITY.md) for details on cryptography methods (AES, key derivation, shredding), netsh read-only calls, and raw sockets sniffing requirements.
