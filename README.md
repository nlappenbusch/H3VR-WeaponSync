# H3VR WeaponSync (experimentell)

> **Umgezogen:** Dieser Code ist ab Version 0.2.0 Teil von **H3MP Weapon Sync** im H3MP-Fork:
> https://github.com/nlappenbusch/H3MP/tree/feature/weapon-sync/weaponsync – Release:
> https://github.com/nlappenbusch/H3MP/releases/tag/weaponsync-v0.2.0
> Bitte nur noch dieses Release verwenden; die 0.1.0 hier ist überholt.

Add-on für **H3MP** (H3VR-Multiplayer), das den **Bedienzustand von Waffen** zwischen Spielern synchronisiert:
Revolvertrommel aus-/eingeklappt, Hahn gespannt, Sicherung, Schlittenfang, von Hand gezogener Schlitten/Verschluss,
eingerasteter Ladehebel, Feuerwahlhebel, Klappen, Hebel … – also das, was H3MP selbst (noch) nicht überträgt.

Eigenständiger BepInEx-Mod, ändert H3MP nicht. Funktioniert mit dem H3MP-Fork
[`nlappenbusch-H3MP_Rotwieners`](https://github.com/nlappenbusch/H3MP) und sollte auch mit dem originalen VIP-H3MP laufen
(nutzt nur die öffentliche Custom-Packet-API).

## Installation (r2modman)

1. In r2modman: *Settings → Import local mod* → `nlappenbusch-H3VR_WeaponSync-0.1.0.zip` wählen.
2. **Alle Spieler** brauchen den Mod (gleiche Version), sonst sieht nur der Spieler mit Mod nichts Neues.
3. Spiel über r2modman starten. Im Log (`BepInEx/LogOutput.log`) steht `H3VR WeaponSync 0.1.0 loaded`.

## Was wird synchronisiert?

| Waffe | Sichtbar (Bewegungsteile) | Logik-Zustand |
|---|---|---|
| Revolver | ✔ | Trommel offen/zu + Winkel, Hahn |
| Pistolen | ✔ | Sicherung, Schlittenfang, Slide-Lock, Schlitten von Hand, Magazinknopf |
| Closed-Bolt (AR, AK, MP5 …) | ✔ | Verschlussfang, Verschluss/Ladehebel von Hand, HK-Ladehebel eingerastet |
| alle anderen Feuerwaffen | ✔ (Hähne, Hebel, Klappen, Pumpen, Kammerstengel …) | – (kommt später) |

Details und die vollständige Liste, was H3MP schon kann und was fehlt: [docs/BESTANDSLISTE.md](docs/BESTANDSLISTE.md).

## Einstellungen

`BepInEx/config/nlappenbusch.H3VR.WeaponSync.cfg` (wird beim ersten Start angelegt):

* `General.Enabled` – alles an/aus
* `Types.MirrorMovingParts`, `Types.Revolver`, `Types.Handgun`, `Types.ClosedBolt` – je Bereich an/aus
* `Network.SendRateHz` (20), `Network.KeepaliveSeconds` (5)
* `Display.Smoothing` (25, 0 = sofort springen), `Display.Sounds`
* `Debug.DebugLog` – ausführliches Log der gesendeten/empfangenen Zustände

## Bauen

SDK-Projekt (`net35`, C# 7.3). Braucht eine H3VR-Installation, ein r2modman-Profil mit BepInEx und H3MP sowie eine
„publizierte“ `Assembly-CSharp.dll` (private Member öffentlich gemacht), wie H3MP sie zum Bauen verwendet:

```
dotnet build -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\H3VR" -p:PublicizedAsm="C:\pfad\zu\Assembly-CSharp.dll"
```

## Status

Experimentell, Version 0.1.0. Jede Waffentyp-Behandlung läuft in eigenem try/catch; Fehler werden einmal pro Art
geloggt und der Rest läuft weiter. Wenn etwas komisch aussieht: Typ in der Config abschalten und Log mit
`Debug.DebugLog = true` schicken.

Lizenz: MIT
