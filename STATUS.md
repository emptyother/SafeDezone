# Safe Dezone: status

Per 2026-12-20, spill 1.7.0f1.

## Verifisert i spillet

- Moden lastes som ren managed mod **uten postprosessoren** (ingen Burst eller
  source-gen). `dotnet build -c Release -p:SkipDeploy=false` holder.
- Knappen vises i verktøyalternativene for sonering og kan slås av og på.
- Logging til `Logs/SafeDezone.log` (med _Verbose logging_ i Options).
- Dezoning over et blandet område: bebygde tomter beholder sonen, og tomme ruter
  blir tømt. Tom sone dezones som i vanilla.
- Feil i v1, rettet: `CellFlags.Occupied` ble brukt som regel, men spillet sprer
  det flagget også til tomme celler, så nesten all dezoning ble blokkert. Nå
  brukes objektdekning (`ObjectCoverage`, se `DESIGN.md` §1–2).

## Bygger og er verifisert lokalt

| Hva                            | Kommando                                                             | Resultat   |
| ------------------------------ | -------------------------------------------------------------------- | ---------- |
| C#-mod + UI, deploy til `Mods` | `dotnet build -c Release -p:SkipDeploy=false`                        | ✅         |
| Bygg uten å røre `Mods`        | `dotnet build -c Release -p:SkipDeploy=true`                         | ✅         |
| Enhetstester (`CellRule`)      | `dotnet test tests/SafeDezone.Tests`                                 | ✅ 9/9     |
| Bare UI med hot reload         | `cd UI && SAFEDEZONE_UI_OUT="$USERDATA/Mods/SafeDezone" npm run dev` | Ikke kjørt |

## Gjenstår å teste i spillet

Test først med knappen av (vanilla), så på.

- **Av ved oppstart:** knappen er av etter omstart, selv om den var på da spillet
  ble avsluttet.
- **Fill:** høyreklikk på en bebygd rute skal ikke dezone noe. Høyreklikk på en
  tom rute skal oppføre seg som vanilla.
- **Paint fra en bebygd rute** (`SetZoneTypeJob`-tilfellet ved første
  høyreklikk): den ruta skal ikke dezones.
- **Spesielle bygninger:** under konstruksjon, forlatt, kollapset/ødelagt,
  signaturbygg (`Overridden`), tjenestebygg på sonede ruter, asset stamps og bygg
  med søyler. Forventet: alle med tomt beskyttes. Ødelagte bygg er mest usikre.
- **Uendret vanilla:** venstreklikk-sonering, vei-verktøyet (lager også
  Temp-blokker), og bulldoser etterfulgt av dezoning (ruta skal nå dezones).
- **Lagre og laste:** moden lagrer ingenting i savegame. Deaktivert mod
  (`.SafeDezone`) skal gi samme by uten feil.
- **Ytelse:** stort rektangel over en hel bydel, uten merkbar hakking.
- **Sammen med andre verktøymods** (Anarchy, Better Bulldozer, Line Tool, Move
  It): alle knapper vises, og ingen feil i UI-konsollen (`--uiDeveloperMode`,
  Chrome devtools mot `http://localhost:9444`).
- **Map editor:** knappen vises og filteret virker.

## Publisering (Paradox Mods)

Ikke gjort. Ingen ModId ennå.

1. Ta 2–3 skjermbilder (før/etter, og knappen med tooltip), legg dem i
   `Properties/` og legg til `<Screenshot Value="Properties/…png" />` i
   `PublishConfiguration.xml`.
2. Les gjennom `LongDescription`, og nevn at bryteren alltid starter av.
3. Publisheren (`ModPublisher.exe`) må kjøres under Proton via en wrapper, som
   satt opp i Linux-guiden (`cs2-modding/RESEARCH.md` §3). Vær logget inn med
   PDX-konto i spillet.
4. Første gang: `dotnet publish -c Release -p:PublishProfile=PublishNewMod`.
   Legg ModId-en inn i `<ModId Value="…" />` og commit.
5. Nye versjoner: øk `ModVersion`, `<Version>` i csproj og `version` i
   `UI/mod.json`, oppdater `ChangeLog`, og kjør `PublishNewVersion`.

## Etter spilloppdateringer

- Se etter `CellFlags-verdiene har endret seg` i loggen. Da har filteret slått
  seg av med vilje.
- Mangler knappen: sjekk UI-konsollen for `SafeDezone: fant ikke …`, og at
  modulstiene i `UI/src/vanilla.ts` finnes i
  `$GAME/Cities2_Data/Content/Game/UI/index.js`.
- Dekompiler `ZoneToolSystem`, `GenerateZonesSystem`, `ApplyZonesSystem` og
  `CellOccupyJobs` på nytt, og sammenlign med `DESIGN.md` §1–2.

## Ikke laget (bevisst utsatt)

- Gamepad-knapp (`GamepadToolOptions`). Med håndkontroll brukes Options.
- Hurtigtast for av/på.
- Teller for «N ruter beskyttet» i UI (Temp-blokker lever over flere frames,
  så tallet ville blinket).
