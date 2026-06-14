# CafeChain

CafeChain is an ASP.NET Core MVC dashboard for managing a café network. The project uses .NET 10, server-rendered Razor views, Bootstrap, and a custom gray/white theme.

## Projects

- `CafeChain/` — main ASP.NET Core web application
- `QuanlyDachinhanh/` — static HTML/CSS/JS dashboard prototype
- `SQL CafeChain/` — SQL Server database solution files

## Run locally

1. Open the `CafeChain` folder in your terminal.
2. Restore packages: `dotnet restore CafeChain/CafeChain.csproj`
3. Build: `dotnet build CafeChain/CafeChain.csproj`
4. Run: `dotnet run --project CafeChain/CafeChain.csproj`
5. Open `https://localhost:7283` or `http://localhost:5278` in your browser.

## Debugging

- Visual Studio uses `CafeChain/Properties/launchSettings.json`.
- VS Code can use the included `.vscode/launch.json` and `.vscode/tasks.json`.

## Notes

- The app currently targets `.NET 10.0`.
- The site theme is designed around `#888` and `#FFF` with subtle animations.
