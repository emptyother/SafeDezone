# Safe Dezone: status

Per 2026-12-19, spill 1.7.0f1, utviklet uten tilgang til spillet (ikke startet,
ikke deployet).

## Bygger og er verifisert lokalt

| Hva                                                                 | Kommando                                                 | Resultat                                                                                                                                                                 |
| ------------------------------------------------------------------- | -------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| C#-mod (`net48`, C# 9) mot spillets DLL-er i `Cities2_Data/Managed` | `dotnet build -c Release`                                | ✅ 0 feil, 0 advarsler. DLL refererer bare `Game`, `Colossal.*`, `Unity.Entities`, `Unity.Collections`, `Unity.Mathematics`, `UnityEngine.CoreModule` + net48 `mscorlib` |
| Uten Unity-modprosjekt/Entities-generatorer                         | (automatisk)                                             | ✅ Analyzer-listen fra `Mod.props` fjernes når PackageCache mangler. Koden bruker ikke source-gen                                                                        |
| Postprosess av/på                                                   | `-p:SkipModPostProcess=true/false`                       | ✅ Av er standard nå. På gir tydelig feil om Unity-prosjekt/postprosessor mangler                                                                                        |
| Deploy av/på                                                        | `-p:SkipDeploy=false -p:CSII_LOCALMODSPATH=/tmp/x`       | ✅ Testet mot `/tmp`, **ikke** mot `$USERDATA/Mods`. Gir `SafeDezone/{SafeDezone.dll, SafeDezone.mjs, images/SafeDezone.svg, …}`                                         |
| UI-modul (React/TS, webpack)                                        | `cd UI && npm run build` (kjøres også av `dotnet build`) | ✅ `SafeDezone.mjs` (3 kB), `hasCSS=false`. `tsc --noEmit` er rent                                                                                                       |
| Enhetstester for beslutningsregelen (`CellRule`)                    | `dotnet test SafeDezone/tests/SafeDezone.Tests`          | ✅ 9/9                                                                                                                                                                   |
| UI-modulstiene finnes i 1.7-bundlen                                 | grep i `Content/Game/UI/index.js`                        | ✅ `mouse-tool-options.tsx` (`MouseToolOptions`, `Section`), `tool-button.tsx`, `tool-button.module.scss`, `description-tooltip.module.scss`, `focus-key.ts`             |
| Grafikk                                                             | `Art/make-thumbnail.py` + inkscape                       | ✅ `Properties/Thumbnail.png` 1024×1024 (184 kB), toolbar-ikon `UI/src/images/SafeDezone.svg` (32×32)                                                                    |

## Skrevet, men ikke kjørt noe sted

- Alt som skjer **i spillet**: at moden lastes, at systemene registreres og
  kjører i riktig rekkefølge, at forhåndsvisning og apply blir riktig, at
  knappen vises og ser riktig ut, og lokalisering og innstillinger.
- `RunModPostProcessor` (vanilla-kommandoen fra `Mod.targets`, uendret) og
  publisering (`dotnet publish -p:PublishProfile=…`). Ingen av dem er kjørt,
  siden toolchainen ikke er satt opp.
- `npm run dev`-flyt (hot reload) med `SAFEDEZONE_UI_OUT`.

## Antakelser jeg ikke fikk bekreftet

Sortert etter hvor mye de betyr:

1. **Apply kopierer bare celler med `CellFlags.Selected`, og forhåndsvisningen
   viser Temp-blokkens `m_Zone`.** Lest direkte i
   `ApplyZonesSystem.HandleTempEntitiesJob.Update` og `BatchDataSystem`. Hele
   løsningen hviler på dette. Høy tiltro, men utestet.
2. **Rekkefølgen innen en frame:** ToolUpdate (verktøy → `ToolOutputSystem` →
   ApplyTool) kjører før `ModificationSystem` (Modification1…5), og
   `UpdateBefore(Modification2)` havner etter avspillingen av
   `ModificationBarrier1`. Utledet fra `SystemOrder.cs`, `ToolSystem.OnUpdate`,
   `ToolOutputSystem` og `UpdateSystem.Register/Refresh`.
3. **Ingen andre systemer mellom Modification2 og Rendering overskriver
   Temp-cellenes `m_Zone`/`Selected`.** `CellCheckSystem` (Modification5) kan
   sette override-sone på opptatte celler, men det gjør dem bare mer beskyttet.
4. **Rene managed `GameSystemBase`/`UISystemBase` i en mod fungerer uten
   postprosessoren.** `TypeManager.InitializeAdditionalTypes(assembly)` kalles
   for mod-assemblies. Hvis spillet likevel krever postprosesserte assemblies
   (f.eks. for system-registrering eller `[Preserve]`/IL2CPP-lignende
   stripping), må Tom kjøre postprosessoren først. Planen gjør det uansett.
5. **Objektdekningen (`ObjectCoverage`) treffer bygninger under bygging,
   forlatte, kollapsede/ødelagte, signatur- og tjenestebygg.** Kildekoden tilsier
   det for alle bygninger med `GeometryFlags.OccupyZone`, men det er ikke sjekket
   per tilstand. (`CellFlags.Occupied` alene var feil regel: spillet sprer det til
   tomme celler, og v1 blokkerte derfor nesten all dezoning. Sett i spillet
   2026-12-20.) Spesielt usikkert: ødelagte bygninger og bygg som er `Overridden`
   av et annet objekt (`BoundsMask.NotOverridden` kreves).
6. **`query.CompleteDependency()` hver frame er billig nok.** Den kan gi en
   liten synkronisering mot jobber som skriver `Cell`. Forventet ubetydelig.
7. **`moduleRegistry.extend` med `cloneElement` på `MouseToolOptions`.** Andre
   mods muterer `props.children` direkte. `cloneElement` bør gi samme resultat,
   men det er ikke sett i Gameface.
8. **`publicPath: coui://ui-mods/`** løser ikonet til
   `Mods/SafeDezone/images/SafeDezone.svg`. Det er malens standard og antas å
   virke.
9. **`nb-NO`** finnes trolig ikke som spillspråk i vanilla. Kilden er ufarlig om
   den ikke brukes.
10. **Thumbnail-krav** hos Paradox Mods er udokumentert. 1024×1024 PNG er valgt
    fordi det er vanligst blant de 52 installerte modene.
11. **Linux-postprosess:** `Mod.targets` kjører
    `"$(ModPostProcessorFullPath)" PostProcess …` direkte. På Linux må
    `CSII_MODPOSTPROCESSORPATH` peke på en kjørbar Proton-wrapper (slik
    Linux-guiden/HallOfFame-skriptet setter opp). Ikke verifisert hvordan
    wrapperen heter eller tar argumenter.

## Ikke laget (bevisst utsatt)

- Gamepad-knapp (`GamepadToolOptions`).
- Hurtigtast for av/på.
- Teller for «N ruter beskyttet» i UI. Fjernet fordi Temp-blokker lever over
  flere frames og filteret er idempotent, så tallet ville blinket mellom N og 0.
- Skjermbilder til Paradox Mods (krever spillet).
