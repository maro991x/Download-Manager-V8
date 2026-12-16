# ⚡ Download Manager V8.0 — Network & Storage Telemetry Simulator

![Version](https://img.shields.io/badge/Version-8.0-007AF5?style=for-the-badge)
![Language](https://img.shields.io/badge/Language-C%23-239120?style=for-the-badge&logo=csharp&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-Windows%20(WinForms%20%2F%20GDI%2B)-0078D6?style=for-the-badge&logo=windows&logoColor=white)
![Dependencies](https://img.shields.io/badge/Dependencies-Zero%20(Single%20File)-22C55E?style=for-the-badge)

A modern, custom-drawn **C# WinForms** desktop application that simulates a high-speed multi-threaded download manager and real-time hardware/network telemetry monitor. Built from the ground up with **100% native GDI+ custom controls**, Windows DWM rounded corners, and `ITaskbarList3` taskbar integration—requiring **zero external UI libraries**.

---
> [!IMPORTANT]
> 
>  [**MAJOR UPDATE ⬇️**]
> 
> 🚀 **Version 9.2 [**FULL EDITION (70MB) **] (+103-Item Embedded Library🎮 (AAA Games/Classics/Engines/OS/Tools) + 🏆 Achievements System) is READY TO RELEASE!**
> **V9.2** Officially will be launched At 20 December , 2026 🚀**
> 
> #### 📸 Library Preview
<img width="1672" height="1011" alt="Screenshot_1" src="https://github.com/user-attachments/assets/3bb035e1-d6bb-4a17-9640-afe22f6060d0" />

### 2 . More Games
<img width="1673" height="1014" alt="Screenshot_2" src="https://github.com/user-attachments/assets/c21282f0-2bae-4f02-84d9-7eee1f13313b" />

#### 🏆 Achievements Preview
<img width="1474" height="625" alt="Screenshot_3" src="https://github.com/user-attachments/assets/57ca1697-8446-4976-8aca-95879d0466b4" />

---
## ✨ What's New in V8.0

- **🎨 8 Handcrafted Themes + Chameleon Cover-Sync:** Expanded from 4 to 8 themes, featuring the new **Chameleon Adaptive Engine** that automatically extracts the dominant color from your active cover art and synchronizes the entire UI palette in real time.
- **🌌 Ambient Cover Glow:** Dynamic radial lighting across the Hero Download Card that adapts to the artwork of the active package.
- **📦 84-Asset Multi-Engine Stream Catalog:** Realistic non-repeating shuffle-bag file stream simulation covering **Rockstar RAGE** (`.rpf`), **Unreal Engine 5** (`.pak`, `.ucas`, `.utoc`), **Frostbite**, **RE Engine**, **REDengine**, **DirectStorage**, **DLSS/FSR**, and compressed repacks (`LZMA2` / `ZSTD`).
- **🎯 Refined Calm Sidebar Navigation:** Redesigned sidebar tabs with subtle contrast, smooth rounded highlights, and crisp typography.
- **🔍 Interactive Telemetry Crosshair HUD:** Hover anywhere over the 120-second live graph to inspect historical Network Speed, Disk Write throughput, and RAM Cache buffer values at any timestamp.

---

## 🚀 Core Features

### 1. Realistic 5-Stage Download Pipeline
Simulates the full lifecycle of a modern game/package download rather than a simple linear progress bar:
1. **TLS 1.3 Handshake:** Negotiates 32 parallel socket connections with latency scaled to the selected global CDN server node.
2. **Disk Pre-Allocation:** Reserves target storage space before writing chunks.
3. **Bursty Multi-Stream Transfer:** Simulates realistic packet bursts, configurable network jitter (`Stable`, `Realistic WiFi`, `Storm Drop`, `Extreme`), optional **ISP Throttling**, and a **1.5x Turbo Boost** mode.
4. **32-Stream Chunk Merging:** Assembles all 32 stream segments at `99.9%`.
5. **CRC32 Integrity Verification:** Performs post-download block hash verification before moving the package to **Completed**.

### 2. Live Telemetry & Multi-Stream Visualizer
- **3-Line Telemetry Graph:** Tracks **Network Speed**, **Disk Write Speed**, and **RAM Cache Buffer** over a rolling 120-second window.
- **32-Thread Visualizer (`2x16` Matrix):** Displays real-time segment progress, active packet heads, and chunk merge states across 32 concurrent connections.
- **Global Server Nodes:** Switch between **Frankfurt #2 (14ms)**, **Cairo Edge #1 (6ms)**, **London Cloud #4 (28ms)**, **New York Core #1 (88ms)**, and **Tokyo Fiber #3 (142ms)**.

### 3. Full Sandbox Customization & Windows Integration
- **Custom Sandbox Tab:** Set any custom package name, size (`MB` / `GB` / `TB`), target speed (`0` to `2048+ MB/s` or instant presets from `56K Dial-up` to `Infinite Mode`), and custom cover art via file picker or **Drag & Drop**.
- **Queue & Analytics:** Manage upcoming downloads in a sequential queue and review session analytics (total data transferred, peak speed, average speed).
- **Native OS Hooks:** Live progress bar on the **Windows Taskbar** (`Normal`, `Indeterminate`, `Paused`), System Tray balloon notifications, and completion sound effects.

---

## 🎨 Included Themes (8 Presets)

| Theme | Style & Palette |
| :--- | :--- |
| **Midnight Blue** | Epic Launcher Dark — Deep navy slate with electric blue & cyan accents |
| **Emerald Stealth** | Matte Carbon & Matrix Green — Clean tactical dark mode |
| **Crimson Obsidian** | ROG Republic — Dark obsidian charcoal with crimson red highlights |
| **Cyber Violet** | Modern Neon Dark — Deep indigo base with electric violet & lavender |
| **Vice Sunset** | Leonida Twilight — Deep plum dark with neon magenta & warm sunset orange |
| **Solar Gold** | Carbon Luxury — Pitch obsidian with 24K gold & warm amber accents |
| **Arctic Ice** | Glacial Slate — Deep frost navy with crisp sky cyan & ice white |
| **Chameleon Cover-Sync** | **Adaptive Engine** — Automatically extracts & syncs UI colors from active cover art |

---

## 📸 Screenshots

### 1. Active Download & Live Telemetry (`Crimson Obsidian`)
<img width="1166" height="778" alt="Active Download Telemetry" src="https://github.com/user-attachments/assets/b621d384-0178-42e1-a5f6-6bd3311ac8d5" />

### 2. Chameleon Cover-Sync Engine (Adaptive Cover Palette)
<img width="1157" height="772" alt="Chameleon Cover Sync" src="https://github.com/user-attachments/assets/b4e03548-364b-4504-8172-0e24ab4bbc63" />

### 3. Interface Themes Gallery (8 Built-in Presets)
<img width="1157" height="770" alt="Interface Themes" src="https://github.com/user-attachments/assets/cd3b7e4b-34dd-4b24-a82c-1e22e56a8daf" />

### 4. Custom Sandbox & Package Configuration
<img width="1161" height="774" alt="Custom Sandbox" src="https://github.com/user-attachments/assets/bbd443da-d4e5-4006-81d9-5a9bac0a1d4a" />

### 5. Queue Management & Session Analytics
<img width="1158" height="773" alt="Queue and Analytics" src="https://github.com/user-attachments/assets/d0497f10-71e5-4eb5-9a60-29c81f1d4c5c" />

---

## 🛠️ How to Build & Run

Because the entire application is self-contained in a single C# source file (`DownloadSimulatorV8.cs`) using built-in .NET assemblies, you can compile it directly with the native Windows C# compiler (`csc.exe`) without needing heavy IDEs:

```cmd
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:"DownloadSimulatorV8.exe" "DownloadSimulatorV8.cs"
```

*(Optional: Add `/win32icon:"path\to\icon.ico"` to embed a custom executable icon.)*

### Requirements
- **OS:** Windows 10 / Windows 11 (x64)
- **Runtime:** .NET Framework 4.0 or higher (pre-installed on Windows)

---

## 👨‍💻 Author

Developed & designed by **Marwan**.

