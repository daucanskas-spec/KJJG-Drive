# KJJG Drive · Privatumas / Privacy

2026-12-14 · 1.3.19.0

## Lietuviškai

„KJJG Drive“ jungiasi prie jūsų pasirinktų „Microsoft OneDrive“ arba „Google Drive“ paskyrų per „rclone“. Prisijungimą tvirtinate pas paslaugos teikėją. „OneDrive“ prašoma teisės skaityti ir rašyti failus bei prisijungti neprisijungus vartotojui, o „Google Drive“ prašoma visos disko prieigos. „OneDrive“ šiukšlinei programa gali naudoti „Microsoft Graph“.

Prijungus diską, programa ir „rclone“ keičiasi failų vardais, turiniu, aplankų struktūra bei vietos duomenimis su pasirinktu teikėju. Įjungus atkūrimą prisijungimo metu ar periodines kopijas, perdavimas gali vykti fone. Sukūrus viešą nuorodą, failas gali tapti prieinamas kitiems nuorodą turintiems asmenims. Nuorodos prieigą valdykite teikėjo svetainėje.

Vietiniame „Windows“ profilyje saugomos nuostatos, kopijavimo taisyklės, paskyrų duomenys ir failų podėlis. Kataloge `%LOCALAPPDATA%\KJJG-OneDrive-Drive` esančiuose `onedrive.conf` failuose gali būti prieigos ir atnaujinimo žetonų. Neskelbkite šių failų ir jų turinio. „rclone“ podėliui nustatyti 5 GB ir 24 valandų orientyrai negarantuoja ištrynimo konkrečiu laiku.

Norėdami sustabdyti perdavimą, išjunkite kopijas, palaukite įkėlimo pabaigos ir atjunkite diską. Atšaukite suteiktą prieigą pas teikėją. Programos pašalinimas savaime negarantuoja vietinių duomenų ištrynimo ar prieigos atšaukimo. Prieš šalindami podėlį patikrinkite, ar visi failai įkelti.

## English

KJJG Drive connects to the Microsoft OneDrive or Google Drive accounts you select through rclone. You authorize access with the provider. The app requests read/write file access and offline access for OneDrive and full Drive access for Google Drive. It may use Microsoft Graph to locate the OneDrive recycle bin.

While mounted, the app and rclone exchange names, file contents, folder structure and storage usage with the selected provider. Automatic remounting and scheduled backups can transfer data in the background. Creating a public link may make a file accessible to anyone with that link. Manage sharing permissions with your provider.

Settings, backup rules, account data and cached files are stored in your Windows profile. The `onedrive.conf` files under `%LOCALAPPDATA%\KJJG-OneDrive-Drive` may contain access and refresh tokens. Never publish them or their contents. The 5 GB and 24-hour cache settings are targets and do not guarantee deletion at a specific time.

To stop transfers, disable backups, wait for uploads to finish and unmount the drive. Revoke authorization with the provider. Uninstalling alone may leave local data or provider authorization in place. Verify that uploads are complete before clearing cached files.

## Paslaugų teikėjai / Providers

[Microsoft](https://privacy.microsoft.com/privacystatement) · [Google](https://policies.google.com/privacy) · [rclone](https://rclone.org/)

[GitHub Issues](https://github.com/daucanskas-spec/KJJG-Drive/issues) · Tik bendri klausimai, be asmens duomenų ar žetonų. General questions only. Do not post personal data or tokens.
