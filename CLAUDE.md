# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

MDS (Measurement Display System) — a WPF desktop application for measurement/inspection, built with C# on .NET 8.0. Uses MVVM architecture with Telerik UI for WPF components.

## Solution Structure

- **MDS.sln** — Visual Studio 2022 solution with five projects
- **EPLE/** — Shared base library (`net8.0`): 공통 클래스/객체/인터페이스. **다른 프로젝트에 대한 의존성이 없어야 함**
- **MDS/** — Core class library (`net8.0`): data models (EF Core + SQLite), services, view models
- **MDS.UI/** — WPF application (`net8.0-windows`): UI layer with Telerik dependency
- **Device/MDS.Device.PMAC/** — Power PMAC motion controller library (`net8.0`): P/Invoke native DLL wrapper
- **Device/MDS.Device.ACS/** — ACS motion controller library (`net8.0`): ACS SPiiPlus SDK wrapper

### Project Dependency Direction

```
MDS.UI → MDS → EPLE ← MDS.Device.PMAC
                     ← MDS.Device.ACS
```

EPLE은 최하위 레이어로, 패키지/프로젝트 참조를 추가하면 안 됨. Device 프로젝트들은 EPLE만 참조.

## Build and Run

```bash
dotnet build MDS.sln                       # Build entire solution
dotnet run --project MDS.UI/MDS.UI.csproj  # Run the WPF application
```

Build output goes to `Bin/Debug/` (or `Bin/Release/`) at the solution root, configured via `Directory.Build.props`.

### EF Core Migrations

```bash
dotnet ef migrations add <Name> --project MDS/MDS.csproj
dotnet ef database update --project MDS/MDS.csproj
```

SQLite DB (`mds.db`) is created in the build output directory (`Bin/Debug/`).

Requires .NET 8.0 SDK. Telerik UI for WPF (v2025.4.1321) is referenced via NuGet.

## Architecture

- **EPLE.Base** — Base entity class with `Id` property (shared across projects)
- **EPLE.Device** — Motion controller interfaces: `IMotionHandler` (lifecycle), `IMotionController` (motion commands), `AxisStatus`
- **MDS.Data.Entity** — Domain entities (e.g., `Measure`) inheriting from `EPLE.Base.Entity`
- **MDS.Data** — `AppDbContext` (EF Core), `AppDbContextFactory` (design-time)
- **MDS.Service** — Business logic layer (placeholder)
- **MDS.ViewModel** — MVVM view models (placeholder)
- **MDS.UI** — WPF windows and controls, entry point is `App.xaml` / `MainWindow.xaml`
- **MDS.Device.PMAC** — `PmacMotionController` implements both interfaces; native P/Invoke via `IPmacNativeApi`; `PmacEmulator` for simulation
- **MDS.Device.ACS** — `AcsMotionController` implements both interfaces; ACS SDK via `IAcsApi` (runtime reflection load); `AcsEmulator` for simulation

## Notes

- Git commits and code comments are in Korean.
- `MDS.UI.csproj` uses `EnableDefaultItems=false` — new XAML/code files must be explicitly added to the project file.
