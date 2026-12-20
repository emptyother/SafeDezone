# Safe Dezone: sjekkliste for Tom

I rekkefølge. Kryss av underveis. Stier som i `CLAUDE.md`:

```bash
export GAME="/mnt/games/SteamLibrary/steamapps/common/Cities Skylines II"
export USERDATA="/mnt/games/SteamLibrary/steamapps/compatdata/949230/pfx/drive_c/users/steamuser/AppData/LocalLow/Colossal Order/Cities Skylines II"
cd ~/Projects/cs2-modding/SafeDezone
```

## 0. Rask røyktest uten toolchain (valgfritt, ~10 min)

Moden bruker ikke Burst eller source-gen, så den _kan_ virke uten
postprosessoren. Det er verdt ett forsøk før det store oppsettet.

- [ ] `dotnet build -c Release -p:SkipModPostProcess=true -p:SkipDeploy=false`.
      Deployer til `$USERDATA/Mods/SafeDezone`.
- [ ] Start spillet. Sjekk `$USERDATA/Logs/SafeDezone.log` for `OnLoad 1.0.0.0`
      og `Safe dezoning er på`, og `$USERDATA/Logs/Modding.log` / `Player.log`
      for feil.
- [ ] Virker det: hopp til testplanen (§4) og ta toolchain-oppsettet senere.
      Virker det ikke (typisk `TypeLoadException` eller at systemene ikke
      kjører): gå videre til §1.
- [ ] Når du er ferdig: `rm -r "$USERDATA/Mods/SafeDezone"` eller gi mappa nytt
      navn til `.SafeDezone` (deaktiverer den).

## 1. Installer Linux-toolchain (én gang, ~15 GB)

Følg <https://cs2.paradoxwikis.com/Modding_Toolchain_on_Linux> (verifisert med
1.6.0f1). Bruk gjerne HallOfFame-skriptet, som gjør steg 1–6 og kan kjøres på
nytt etter spilloppdateringer:
<https://github.com/toverux/HallOfFame/blob/main/scripts/setup-linux-toolchain.sh>.
Les skriptet før du kjører det.

- [ ] **Unity Hub** (Flatpak) + **Unity 2022.3.62f2** Linux-editor. Versjonen er
      bekreftet fra `UnityModsProject.zip` for 1.7.0f1 (Entities 1.3.10, Burst
      1.8.23). Lisens via Hub (Personal holder).
- [ ] Pakk ut
      `$GAME/Cities2_Data/Content/Game/.ModdingToolchain/UnityModsProject.zip`
      til f.eks. `~/CS2/UnityModsProject` og **åpne prosjektet én gang** i
      Linux-editoren, slik at
      `Library/PackageCache/com.unity.entities@1.3.10/…/SourceGenerators` blir
      laget.
- [ ] **Proton-prefiks for postprosessoren:** samme Proton-versjon som spillet.
      I prefikset trengs **Windows-Unity-editoren 2022.3.62f2** (stille
      installasjon, ingen lisens) og **.NET 6-runtime** (Windows-zip).
      `protontricks`, `dotnet48` og `corefonts` trengs ikke.
- [ ] **Wrapper-skript** for `ModPostProcessor.exe` og `ModPublisher.exe` som
      kjører dem under Proton og oversetter stier til `Z:`. Følger med
      guiden/skriptet.
- [ ] **Miljøvariabler** i `~/.config/environment.d/60-cs2-modding.conf`, **logg
      ut og inn igjen** etterpå:
  - `CSII_TOOLPATH`, `CSII_MANAGEDPATH`, `CSII_USERDATAPATH`,
    `CSII_LOCALMODSPATH`
  - `CSII_UNITYMODPROJECTPATH` (f.eks. `~/CS2/UnityModsProject`)
  - `CSII_MODPOSTPROCESSORPATH`, `CSII_MODPUBLISHERPATH` (peker på
    **wrapperne**)
  - `CSII_ENTITIESVERSION=1.3.10`

  `SafeDezone.csproj` leser disse som vanlige MSBuild-properties, så du trenger
  ikke endre noe i prosjektet. Alternativt kan du gi dem med `-p:CSII_…=…` per
  bygg.

- [ ] Sjekk: `env | grep CSII_` i en ny terminal.

## 2. Bygg, postprosess og deploy

- [ ] `dotnet build -c Release`
  - Med Unity-prosjektet og postprosessoren funnet blir
    `SkipModPostProcess=false` og `SkipDeploy=false` automatisk.
  - Forventet logg: `Run post processor: …`, `Built SafeDezone` (UI) og
    `Copy output to deploy directory …/Mods/SafeDezone`.
- [ ] Feilsøking:
  - `Unity-modprosjektet/Entities-generatorene ble ikke funnet`: sjekk
    `CSII_UNITYMODPROJECTPATH` og at prosjektet er åpnet én gang.
  - `Postprosessoren ble ikke funnet`: sjekk `CSII_MODPOSTPROCESSORPATH` og at
    wrapperen er kjørbar (`chmod +x`).
  - `CS0518 ReadOnlySpan`: skal ikke skje med denne koden. Se `RESEARCH.md` §3
    (`UseGameMscorlibOnUnix`).
  - Andre feil: tabellen i guidens seksjon 16.
- [ ] Nyttige brytere: `-p:SkipDeploy=true` (bygg uten å røre `Mods/`),
      `-p:BuildUI=false` (hopp over npm), `-p:SkipModPostProcess=true`.
- [ ] Enhetstester: `dotnet test tests/SafeDezone.Tests`.
- [ ] Bare UI med hot reload:
      `cd UI && SAFEDEZONE_UI_OUT="$USERDATA/Mods/SafeDezone" npm run dev`, og
      start spillet med `--uiDeveloperMode`.

## 3. Klargjør spillet for testing

- [ ] Steam-startvalg: `%command% --developerMode --uiDeveloperMode` (fjern
      etterpå).
- [ ] Sett **Options → Safe Dezone → Verbose logging** på, så loggen viser
      `Preview: beskyttet N opptatte celler` / `ApplyGuard: …`.
- [ ] UI-konsoll: Chrome devtools mot `http://localhost:9444`. Se etter
      `SafeDezone: UI-modul registrert.` og eventuelle
      `SafeDezone: fant ikke …`.
- [ ] Bruk en **kopi** av et lagret spill, eller en ny by med noen kvartaler.

## 4. Testplan i spillet

For hver test: gjør den først med knappen **av** (vanilla, for å se
forskjellen), så med knappen **på**.

**A. Grunnleggende**

- [ ] A1. Velg et soneverktøy. Seksjonen «Dezone» med ikonet vises etter
      modusknappene, og knappen er uthevet (på). Tooltip med tittel og
      beskrivelse vises.
- [ ] A2. Velg vei-, bulldoser- eller objektverktøy. Seksjonen vises **ikke**.
- [ ] A3. Klikk knappen av/på. Options → Safe Dezone følger med, og omvendt.
- [ ] A4. Start spillet på nytt. Tilstanden er husket.

**B. Marquee/rektangel over blandet område** (bygde + tomme sonerte ruter)

- [ ] B1. Høyre-dra et rektangel. Under dra skal bebygde ruter **beholde
      fargen** i forhåndsvisningen, og tomme ruter blir tømt.
- [ ] B2. Slipp. Bare tomme ruter er avsonet, og bygningene står fortsatt på
      sonede ruter (sjekk med sone-infoview).
- [ ] B3. Ett enkelt høyreklikk uten dra (én rute) på en bebygd rute: ingenting
      skjer. På en tom rute: ruta avsones.

**C. Paint**

- [ ] C1. Høyre-dra med Paint over en rekke med bygninger og tomme ruter. Bare
      de tomme avsones.
- [ ] C2. Start dra-et _på_ en bebygd rute (dette er
      `SetZoneTypeJob`-tilfellet). Den ruta skal ikke avsones.

**D. Fill**

- [ ] D1. Høyreklikk på en tom rute i et område med bygninger. Forventet: samme
      som vanilla, nemlig bare sammenhengende tomme ruter. (Vanilla Fill hopper
      allerede over bebygde ruter når du starter på en tom.)
- [ ] D2. Høyreklikk på en **bebygd** rute. Vanilla avsoner alle sammenhengende
      bebygde ruter av samme sone. Med Safe på skal **ingenting** skje.
- [ ] D3. Høyre-dra Fill over flere områder.

**E. Spesielle bygninger**

- [ ] E1. **Under konstruksjon:** son en tom tomt, vent til byggeplassen dukker
      opp, og avson over den. Den skal beskyttes.
- [ ] E2. **Forlatt bygning** (abandoned): beskyttes.
- [ ] E3. **Kollapset/ødelagt** (etter katastrofe, eller via developer mode):
      noter hva som skjer. Usikkert. Ok uansett så lenge det ikke krasjer.
- [ ] E4. **Signaturbygg** (plasseres fra signaturmenyen på sonede ruter):
      rutene beskyttes, og de har gjerne overstyrt sone (`Overridden`).
- [ ] E5. **Tjenestebygg/spesialbygg** plassert over sonede ruter, **asset
      stamps**, og bygg med **søyler**: noter om rutene beskyttes (forventet ja
      for alle med lot).
- [ ] E6. Rute som er _helt tom_ men ligger inntil en bygning: avsones.

**F. Sonering og andre verktøy er uendret**

- [ ] F1. Venstreklikk-sonering (alle modi) med Safe på: identisk med vanilla,
      også overskriving av bebygde ruter.
- [ ] F2. Bygg/oppgrader/flytt en vei med sonede ruter langs (vei-verktøyet
      lager også Temp-blokker). Sonene oppfører seg som vanilla.
- [ ] F3. Bulldoser en bygning, og avson så ruta. Den avsones (ikke lenger
      opptatt).

**G. Undo, kostnad, lagre/laste**

- [ ] G1. **Undo:** vanilla har ingen undo for sonering. Sjekk at Ctrl+Z / angre
      ikke gjør noe uventet med Safe på.
- [ ] G2. **Kostnad:** sonering og avsoning er gratis i vanilla. Pengene skal
      være uendret.
- [ ] G3. **Lagre og laste:** avson med Safe, lagre, last på nytt. Sonene er som
      før lagring.
- [ ] G4. Deaktiver moden (`.SafeDezone`) og last samme lagring. Ingen feil
      (moden lagrer ingenting i savegame).

**H. Robusthet**

- [ ] H1. Stort rektangel over en hel bydel: ingen merkbar hakking. Se FPS med
      og uten Safe.
- [ ] H2. Sammen med Anarchy, Better Bulldozer, Line Tool og Move It (de utvider
      også tool options): begges knapper vises, og ingen feil i UI-konsollen.
- [ ] H3. Map editor: soneverktøyet virker, og knappen vises.
- [ ] H4. Med håndkontroll vises ikke knappen (kjent begrensning).
      Options-bryteren virker.

Skriv funn inn i `STATUS.md` (flytt antakelser til «verifisert» eller «feil»).

## 5. Publisering (Paradox Mods)

- [ ] Ta 2–3 skjermbilder (før/etter Marquee over blandet område, og knappen med
      tooltip). Legg dem i `Properties/` og legg til
      `<Screenshot Value="Properties/…png" />` i `PublishConfiguration.xml`.
- [ ] Les gjennom `LongDescription`. Juster påstanden om forlatte og
      signaturbygg etter testene i E. Vurder `ForumLink`/`ExternalLink`
      (GitHub).
- [ ] Vær logget inn med PDX-konto i spillet (publisheren bruker kontodataene i
      `$USERDATA`).
- [ ] Første gang: `dotnet publish -c Release -p:PublishProfile=PublishNewMod`.
      Noter **ModId** fra utskriften og legg den i `<ModId Value="…" />`.
      Commit.
- [ ] Senere versjoner: øk `ModVersion` + `<Version>` i csproj og `version` i
      `UI/mod.json`, oppdater `ChangeLog`, og kjør
      `dotnet publish -c Release -p:PublishProfile=PublishNewVersion`.
- [ ] Bare tekst/bilde: `-p:PublishProfile=UpdatePublishedConfiguration`.
- [ ] Sjekk siden på Paradox Mods. Abonner fra en annen maskin/konto om mulig,
      og test at den lastes fra `.cache/mods/pdx_mods`.

## 6. Etter spilloppdateringer

- [ ] Kjør toolchain-oppsettet på nytt (guidens seksjon 15), og deretter
      `dotnet build -c Release`.
- [ ] Se i `Logs/SafeDezone.log` etter `CellFlags-verdiene har endret seg`. Da
      har moden slått seg av med vilje.
- [ ] Mangler knappen: sjekk UI-konsollen for `SafeDezone: fant ikke …` og at
      modulstiene i `UI/src/vanilla.ts` fortsatt finnes i
      `$GAME/Cities2_Data/Content/Game/UI/index.js`.
- [ ] Dekompiler `ZoneToolSystem`, `GenerateZonesSystem` og `ApplyZonesSystem`
      på nytt og sammenlign med `DESIGN.md` §1.
