# MyWin BusyBox CLI Engine Architecture

This document describes the design, routing mechanisms, compilation constraints, and directory structure of the MyWin utility suite.

---

## Architecture Overview

MyWin is designed as a single, unified multi-tool binary (`mywin.exe`) inspired by the Unix `BusyBox` design pattern. It packs 19 separate administrative and helper utilities into a single assembly.

Having a single executable makes deployment extremely easy: you only need to copy one file (`mywin.exe`) to your Windows `PATH` to gain access to the entire suite.

---

## Command Routing Engine

MyWin supports two execution styles:
1. **Router Style**: Invoke using the central binary name with the subcommand as the first parameter (e.g. `mywin fetch`).
2. **Symlink/Rename Style**: Create a renamed copy or a hardlink targeting `mywin.exe` (e.g. rename to `winfetch.exe`). When that executable is invoked, it runs that utility directly without needing the subcommand argument.

### Execution Flowchart

The routing logic in `src/main.cs` handles execution using the following flow:

```mermaid
graph TD
    A[Start] --> B[Get Executing Process Name]
    B --> C{Name is 'mywin', 'customtools', or 'cli'?}
    
    C -- Yes --> D{Arguments provided?}
    D -- No --> E[Display Help & Available Commands]
    D -- Yes --> F[Extract subcommand = args[0]]
    F --> G[Shift args array by 1]
    G --> H[Route to subcommand with shifted args]
    
    C -- No --> I[Set subcommand = Process Name]
    I --> J[Route to subcommand with original args]
    
    H & J --> K{Subcommand matched?}
    K -- Yes --> L[Invoke Tool's public static Main]
    K -- No --> M[Show 'Unknown Command' error]
    
    L & E & M --> N[End]
```

---

## Directory Structure

The repository follows a clean, organized structure:

```text
CustomTools/
 ├── bin/                    <- Compiled output binaries and hardlink aliases (ignored in Git)
 ├── docs/                   <- Technical documentation and screenshots
 │    ├── images/            <- Mock screenshots of key utilities
 │    ├── ARCHITECTURE.md    <- (This document) Architecture design specifications
 │    └── SECURITY.md        <- Cryptographic algorithms and network privacy disclosures
 ├── src/                    <- C# C# Source files (.cs)
 │    ├── main.cs             <- Unified entry point and BusyBox command router
 │    ├── about.cs            <- Centralized versioning and authorship metadata
 │    └── ... (19 tool-specific source files)
 ├── .gitignore              <- Excludes build output and temporary files
 ├── build.bat               <- Compiler command configuration
 ├── setup.bat               <- Installation script that compiles and creates links
 ├── release.bat             <- Packages the build into a release zip
 ├── LICENSE                 <- Proprietary License file
 ├── README.md               <- User-facing documentation and usage guide
 └── update-notes.txt        <- Log of version updates and release history
```

---

## Compilation & Language Constraints

MyWin targets **C# 5 / .NET Framework 4.8** to ensure absolute out-of-the-box compatibility with standard Windows installations (without needing to install modern .NET Core/SDK runtimes).

Because it uses the legacy C# 5 compiler (`csc.exe` v4.8) bundled in `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\`:
* Modern C# features (C# 6.0+) are **strictly prohibited** in the codebase.
* Prohibited syntax includes:
  - String interpolation: `$""` -> Must use `string.Format()` or string concatenation.
  - Null-conditional operators: `?.` -> Must use explicit `null` checks.
  - Expression-bodied members: `=>` -> Must use full curly braces and `return` statements.
  - Auto-property initializers: `public int Val { get; set; } = 5` -> Must initialize in constructor.
  - `using static` directives -> Must call static methods using full class qualifiers.
