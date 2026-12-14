# KJJG Drive

**LT** · „Windows“ programa, skirta prijungti „OneDrive“ ir „Google Drive“ kaip vietinius diskus ir tvarkyti atsargines failų kopijas.

**EN** · A Windows app for mounting OneDrive and Google Drive as local drives and managing file backups.

## Bandomoji versija / Test build

Šis C# projektas atkurtas iš bandomojo 1.3.19.0 EXE failo. Dalis kintamųjų vardų ir komentarai neatkurti. Funkcijos `RunCopies` ir `RestoreDisks` perrašytos rankomis. Saugykloje nėra viso diegiklio, „rclone“ vykdomųjų failų, prisijungimo HTML puslapio ir „WinFsp“ tvarkyklės. Diskams prijungti reikia „WinFsp“ ir suderinamos „rclone“ versijos.

This C# project was recovered from the 1.3.19.0 test executable. Comments and some variable names were lost. The `RunCopies` and `RestoreDisks` methods were rewritten by hand. The full installer, rclone binaries, sign-in HTML page and WinFsp driver are not included. Mounting drives requires WinFsp and a compatible rclone build.

## Kompiliavimas / Build

Windows · .NET SDK 8+ · NuGet.org · .NET Framework 4.8

```powershell
dotnet build -c Release --source https://api.nuget.org/v3/index.json
```

Rezultatas / Output — `bin/Release/net48/KJJG-OneDrive-Diskas.exe`

## Aplanko „Mano failai“ bandymai / Folder tests

Projekto šaknyje paleiskite šias komandas po kompiliavimo. Bandymai sukuria laikiną aplanką.

Run these commands from the project root after building. The tests create a temporary folder.

```powershell
Copy-Item FolderTests.cs.txt obj\FolderTests.cs
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /out:obj\FolderTests.exe obj\FolderTests.cs
& ./obj/FolderTests.exe
```

Prisijungimas, diskų prijungimas po perkrovimo, kopijavimas ir pašalinimas dar neišbandyti. Naudokite bandomuosius failus.

Sign-in, remounting after restart, backups and uninstallation still need testing. Use sample files.

## Licencija / License

[MIT](LICENSE) · [Microsoft Fluent UI System Icons](Fluent-UI-System-Icons-LICENSE.txt)


## Code signing policy

**LT** · Šiuo metu skelbiame tik nepasirašytą bandomąjį klientą kūrėjams. Jis nėra skirtas darbui su tikrais failais. [Privatumo politika](PRIVACY.md).

**EN** · The developer preview is unsigned. The project is seeking SignPath approval. No certificate has been issued for this project. The proposed signing arrangement is free code signing by [SignPath.io](https://signpath.io/) with a certificate from the [SignPath Foundation](https://signpath.org/).

- Source maintainer, reviewer and proposed signing approver: [daucanskas-spec](https://github.com/daucanskas-spec).
- External contributions require maintainer review. Each signing request requires manual approval after a successful Windows build and tests.
- Signing scope: the KJJG Drive client built from this repository. Third-party binaries are excluded.
- [Privacy policy](PRIVACY.md) · [Windows build and tests](https://github.com/daucanskas-spec/KJJG-Drive/actions/workflows/build.yml)
