---
description: Project-wide rules and guidelines for Aravind Nearest Branch Finder (LocationGmap).
---

# Aravind Nearest Branch Finder — Antigravity Rules
- **Backend:** .NET 10 Web API (`net10.0`), Clean Architecture (`BranchFinder.Core`, `BranchFinder.Infrastructure`, `BranchFinder.Api`), thread-safe JSON file repositories (`SemaphoreSlim` + `System.Text.Json`), OpenAPI/Scalar enabled, CORS enabled for all origins (`AllowAll` for POC cross-platform integration).
- **Frontend:** Angular 22 (Standalone Components, `signal()` / `computed()`, zoneless change detection, Tailwind CSS).
- **Config:** Read Google Maps API Key from `appsettings.json` (`GoogleMaps:ApiKey`) or environment variable `GOOGLE_MAPS_API_KEY`. Include a fallback mock geocoder mode if the key is `"DEMO_KEY"` so UI testing works even before a live key is pasted.
- **Contracts:** Keep C# DTOs in `BranchFinder.Core` strictly synced with TypeScript interfaces in `frontend/src/app/core/models/`.
