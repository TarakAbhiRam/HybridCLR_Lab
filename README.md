# HybridCLR Hot-Update Laboratory

A comprehensive exploration of **HybridCLR** in Unity 2022.3 LTS — demonstrating hot-update DLL loading, AssetBundle delivery, and runtime game swapping on macOS.

## 🎯 What This Project Does

This is a **host application framework** that loads mini-games as DLLs + AssetBundles at runtime from a local HTTP server. The host binary remains unchanged between releases—games are swapped simply by editing configuration fields.

**Key Feature:** The host app never needs to be rebuilt when adding new games. All game logic and assets are loaded dynamically.

## 📂 Quick Navigation

### For the Latest Demo App
- **Primary App:** See [`Assets/`](Assets/) folder — contains the main host application scenes and scripts
- **Built Binary:** Check [`Builds/`](Builds/) folder for the compiled macOS standalone app
- **Game Server:** [`Server/`](Server/) folder — Python HTTP server that delivers game DLLs and AssetBundles to the host

### Setup & Reference Documentation
- [`HYBRIDCLR_GUIDE.md`](HYBRIDCLR_GUIDE.md) — Complete setup guide, folder structure, and architecture reference
- [`docs/archive/`](docs/) — Additional guides and integration documentation

## 📚 Project Structure

### Main Application (Production)
```
Assets/              Main host app scenes, UI, core loading logic
Builds/              Compiled macOS standalone executable
Server/              Python HTTP server for game delivery
ProjectSettings/     Unity project configuration
Packages/            Unity package dependencies
```

### Research & Experimentation Folders
This repository includes extensive exploratory work testing various HybridCLR features and edge cases:

- **`Scriptable_Object/`** — ScriptableObject serialization and runtime instantiation tests
- **`Asset_Bundle/`** — AssetBundle creation, loading, and memory optimization experiments
- **`Permissions_HCLR/`** — Permission system and feature-gating implementation
- **`Tic-Tac-Toe_Hybrid/`** — Complete game example using the hot-update architecture
- **`Supplemental_Metadata/`** — Metadata handling and IL2CPP constraints testing
- **`linkxml_AOT/`** — AOT (Ahead-of-Time) compilation link.xml configuration testing
- **`Method_SIgnatures/`** — Method signature preservation and reflection compatibility
- **`Dependecy_test/`** — Dependency resolution and assembly loading tests
- **`Memory_AND_Excecution/`** — Performance profiling and memory overhead analysis
- **`Miscellaneous-FIndings/`** — Collected findings, edge cases, and workarounds

*These research folders document what works, what doesn't, and critical HybridCLR behaviors discovered during development.*

## 🚀 Getting Started

### Prerequisites
- Unity 2022.3 LTS
- HybridCLR package (`com.code-philosophy.hybridclr`)
- Python 3 (for the HTTP server)
- macOS with x86_64 architecture

### Quick Start
1. Open the main `Assets/` folder project in Unity 2022.3 LTS
2. Refer to [`HYBRIDCLR_GUIDE.md`](HYBRIDCLR_GUIDE.md) for setup steps
3. Run the Python server in `Server/` to test game delivery
4. Build the project to `Builds/` folder

## 📖 Key Documentation Files

| File | Purpose |
|------|---------|
| [`HYBRIDCLR_GUIDE.md`](HYBRIDCLR_GUIDE.md) | Complete technical reference for HybridCLR setup and architecture |
| [`Server/README.md`](Server/README.md) | HTTP server setup and manifest.json configuration |
| [`docs/archive/`](docs/archive/) | Integration guides and advanced topics |

## 🔍 Important Findings

Key discoveries from the research folders:
- Script metadata requirements for AOT compilation
- Memory overhead of HybridCLR vs traditional IL2CPP
- ScriptableObject persistence across hot-update boundaries
- Permission system implementation patterns
- Optimal AssetBundle packaging strategies

*See individual research folders for detailed documentation and test cases.*

## 🏗️ Architecture Overview

```
┌─────────────────────────────────────┐
│   macOS Host Binary (Assets/Apps)   │
│   - Boot loader                     │
│   - Game lifecycle manager          │
│   - UI shell                        │
└──────────────┬──────────────────────┘
               │ HTTP Requests
               ↓
┌─────────────────────────────────────┐
│   HTTP Server (Server/)             │
│   - Serves game DLLs                │
│   - Delivers AssetBundles           │
│   - manifest.json config            │
└─────────────────────────────────────┘

Game Loading at Runtime:
DLL + AssetBundle → Game Code + Assets → Play
```

## 📝 License & Credits

Part of the Capital Games HybridCLR Lab research initiative.

---

**Latest Build:** `demo_working` branch  
**Last Updated:** June 2026

For questions or contributions, refer to the documentation folders or the HybridCLR official repository.
