# Amnesia User Helper

**Split tunneling for Amnezia VPN on Windows.**

[Download AUH.exe for Windows x64](https://fagomson.info/en/projects/amnesia-user-helper/#download) · [User guide](https://fagomson.info/en/guide/) · [Русский](./README.md)

AUH lets you choose which applications use the VPN. It saves your selections in a backup you can import into Amnezia VPN. `AUH.exe` runs without installation.

## Quick start

1. Export a backup from Amnezia VPN and open it in AUH. A backup with an empty exclusion list works too.
2. Scan for applications and select the ones that should use the VPN. Use **Reverse marks** to reverse the current selection.
3. Save a new `.backup` file and import it into Amnezia VPN. Amnezia VPN applies the rules after import.

The guide includes an [Edge and Discord example](https://fagomson.info/en/examples/) and other common setups. Project walkthroughs are available on the [Fagomson YouTube channel](https://www.youtube.com/@fagomson).

## Build from source

Build on Windows with the .NET 8 SDK. Run this command from the repository root.

```powershell
dotnet publish .\AmneziaBackupBuilderWpf\AmneziaBackupBuilderWpf\AmneziaBackupBuilderWpf.csproj -c Release -p:PublishProfile=WinX64SingleFile -o .\artifacts\win-x64
```

The executable is written to `artifacts\win-x64\AUH.exe`.

Run the backup smoke checks with `dotnet run --project .\tests\AUH.BackupSmoke\AUH.BackupSmoke.csproj -c Release`.

## Support the project

If you find AUH useful, you can contribute through the [support page on Fagomson.info](https://fagomson.info/en/support/).

## License

Amnesia User Helper is an independent project by Fagomson. The source code is available under the [GNU GPL, version 3 or later](./LICENSE).
