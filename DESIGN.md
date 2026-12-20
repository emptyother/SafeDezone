# Safe Dezone: design

Mål: når «Safe dezone» er på, skal avsoning med soneverktøyet (Fill, Marquee,
Paint) bare fjerne sonen fra ruter som ikke er opptatt av en bygning. Alt annet
skal oppføre seg som vanilla.

Alt her er utledet fra dekompilert `Game.dll` for spill **1.7.0f1**
(`cs2-modding/.decompiled/game/`, to nivåer opp, ikke i git, laget med
`ilspycmd` fra `cs2-modding/dotnet-tools.json`).
Grunnfunksjonen er verifisert i spillet 2026-12-20 (se `STATUS.md`).

## 1. Slik virker vanilla-soneverktøyet

```
Frame N, MainLoop:
  ToolSystem
    ToolUpdate   ZoneToolSystem.OnUpdate        ← leser mus, lager definisjoner
                 ToolOutputSystem               ← applyMode: Apply → ApplyTool-fasen
      ApplyTool    ApplyZonesSystem             ← kopierer Temp-celler med Selected → original
  ModificationSystem
    Modification1  GenerateZonesSystem          ← definisjoner → Temp-blokker (via ModificationBarrier1)
    Modification2…5 (CellCheckSystem m.fl.)
  …Rendering       BatchDataSystem              ← tegner celler (også Temp)
```

1. **`Game.Tools.ZoneToolSystem`** lager hver frame en entitet med
   `CreationDefinition` og `Zoning`. `Zoning` inneholder en `Quad3` og
   `ZoningFlags` (`FloodFill`/`Marquee`/`Paint` + `Zone`/`Dezone` +
   `Overwrite`). Høyreklikk gir `State.Dezoning` og
   `ZoningFlags.Dezone | Overwrite`.
2. **`Game.Tools.GenerateZonesSystem`** (Modification1) finner berørte celler
   (`FillBlocksListJob`) og lager for hver berørt blokk en **Temp-kopi**
   (`CreateBlocksJob`). Kopien har `Temp.m_Original` = ekte blokk og samme
   `Cell`-buffer. Valgte celler får ny `m_Zone` (ved dezoning `ZoneType.None`)
   og `CellFlags.Selected`. Originalen får `Hidden`, så det er Temp-blokken som
   vises.
3. **`Game.Tools.ApplyZonesSystem`** (ApplyTool) kopierer, for hver Temp-blokk,
   `m_Zone` til originalen **bare for celler med `Selected`**. Flaggene hentes
   fra originalen. Deretter slettes Temp-blokken.
4. Spesialtilfellet er **`ZoneToolSystem.Cancel()`** fra `State.Default` (første
   høyreklikk). Den kjører `SetZoneTypeJob`, som setter `m_Zone = None` på
   **alle** celler i eksisterende Temp-blokker (hover-forhåndsvisningen), og ber
   om `ApplyMode.Apply` i samme frame.

### Hvordan spillet vet at en rute har bygning

`CellFlags.Occupied` (0x20) settes av `Game.Zones.CellOccupyJobs` for alle
objekter i objektsøketreet med `BoundsMask.OccupyZone`. Masken kommer fra
`GeometryFlags.OccupyZone`, som `BuildingInitializeSystem` setter på **alle
bygninger** (unntatt flytende/svaiende plassering). Den settes også på asset
stamps, søyler og noen få andre lot-objekter (`ObjectInitializeSystem`). Dette
er spillets egen definisjon av «opptatt», og den brukes både av vanilla
FloodFill (`m_StateMask`) og av `LotSizeJobs` (ledige tomter).

Signatur- og andre bygg med `GeometryFlags.OverrideZone` setter i tillegg
`CellFlags.Overridden` og egen sone på cellen. Slike celler er også `Occupied`.

**Viktig (funnet i spillet 2026-12-20):** `Occupied` betyr ikke «dekket av et
objekt». `CellOverlapJobs.CellReduction` (med `m_Flag = Occupied`) sprer flagget
bakover i dybderetningen fra hver opptatt celle, og `ReduceDepth` setter det på
strimler som er for smale til en tomt (soner uten `ZoneFlags.SupportNarrow`).
`CellOccupyJobs.SetOccupiedWithHeight` setter det i tillegg under hevede objekter
som er for lave for sonen. I en utbygd by er derfor nesten alle sonede celler
`Occupied`, og den første versjonen, som filtrerte på flagget, blokkerte så å si
all dezoning. Filteret regner nå selv ut hvilke celler som dekkes av et objekt
(`ObjectCoverage`, se under).

**Funn:** vanilla FloodFill sprer seg bare til celler med samme
`Visible|Occupied`-status som startcellen. Starter du på en tom rute, er Fill
allerede «trygg» i vanilla. Problemet gjelder derfor særlig Marquee og Paint, og
Fill når du starter _på_ en bebygd rute.

## 2. Valgt arkitektur: filtrer Temp-blokkene (ingen Harmony, ingen eget verktøy)

To små managed systemer kjører samme filter på alle
`Temp + Block + Cell`-entiteter:

| System                       | Fase                                                                                            | Hvorfor                                                                                                                |
| ---------------------------- | ----------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------- |
| `SafeDezonePreviewSystem`    | `UpdateBefore(Modification2)`, rett etter at `ModificationBarrier1` har opprettet Temp-blokkene | Riktig forhåndsvisning, og dekker apply for Marquee (slipp) og Paint/Fill-drag, som anvender blokker fra forrige frame |
| `SafeDezoneApplyGuardSystem` | `UpdateBefore<…, ApplyZonesSystem>(ApplyTool)`                                                  | Dekker `SetZoneTypeJob` ved første høyreklikk, som overskriver forhåndsvisningen etter at preview-filteret har kjørt   |

Filteret (`SafeDezoneFilter.Apply`, regel i `CellRule.ShouldProtect`): for hver
celle der

- Temp-cellen har `Selected`,
- Temp-sonen er `None` og originalsonen ikke er `None` (cellen er i ferd med å
  miste sonen), og
- **originalblokkens** celle dekkes av et sone-okkuperende objekt
  (`ObjectCoverage.Compute`). Det gjentar geometrien i
  `CellOccupyJobs.ObjectIterator`: objekter i `Game.Objects.SearchSystem` sitt
  statiske søketre med `BoundsMask.OccupyZone | NotOverridden`, fotavtrykk fra
  `ObjectGeometryData` (rektangel, sirkel eller standing legs, eventuelt
  kollisjonsvolum), hevede deler hoppes over, og cellen (krympet 0,01 m)
  testes mot fotavtrykket. Spredningen i `CellReduction` blir ikke med,

settes Temp-cellens sone tilbake til originalens, og `Selected` fjernes.

Effekten:

- **Forhåndsvisning:** opptatte ruter beholder sonefargen og markeres ikke.
  Tomme ruter blir tømt. Altså tydelig hvilke som hoppes over.
- **Apply:** `ApplyZonesSystem` hopper over celler uten `Selected`, så de ekte
  cellene røres ikke.
- **Kostnad/undo/lyd/input:** helt vanilla, siden vi ikke rører verktøyet.
  Sonering har ingen kostnad i 1.7, og soneverktøyet har ingen undo
  (`ZoneToolSystem` har ingen undo-logikk; «undo» i `NetToolSystem` m.fl.
  gjelder kurvepunkter under tegning).
- Filteret gjør ingenting med mindre `ToolSystem.activeTool == ZoneToolSystem`
  og safe-modus er på. Veiverktøy m.fl. lager også Temp-blokker, og dem lar vi
  være.
- Filteret er idempotent. Å kjøre det flere ganger på samme blokk gjør ingen
  skade.

### Hvorfor ikke de andre veiene

- **Reparere etter apply** (system som setter tilbake sonen på opptatte celler
  etter at de er dezonet): da blir forhåndsvisningen feil, sonen er borte i
  minst én frame (bygninger kan rekke å reagere, f.eks.
  `ZoneCheck`/abandon-logikk), og vi måtte huske gammel sone selv. Mer tilstand
  og mer skjørt.
- **Eget `ToolBaseSystem`:** `ZoneToolSystem` har private
  `SnapJob`/`CreateDefinitionsJob`/`State` og Burst-jobber. Vi måtte kopiere
  ~1000 linjer (lisens og vedlikehold), registrere nytt verktøy, input-actions,
  lyder og UI-moduser. Mye mer kode som brekker ved oppdateringer.
- **Harmony** (f.eks. patch `GenerateZonesSystem.FillBlocksListJob`): jobbene er
  Burst-kompilert, så en Harmony-patch på C#-metoden ville ikke treffe den
  Burst-kompilerte koden. Spillet leverer heller ikke Harmony. Unødvendig.
- **Eget `ZoningFlags`-bit** som GenerateZonesSystem respekterer: krever å endre
  Burst-jobb. Umulig uten patching.

### Ingen source-gen, ingen Burst

Systemene bruker bare `GetEntityQuery`, `EntityQuery.ToEntityArray`,
`EntityManager.GetComponentData/GetBuffer` og `query.CompleteDependency()` på
hovedtråden. Ingen `SystemAPI`, `Entities.ForEach`, `IJobEntity`, aspekter eller
`[BurstCompile]`, og ingen nye komponenttyper. Moden kompilerer derfor uten
Entities-generatorene, og den _kjører_ uten postprosessoren (verifisert i
spillet). `ModManager.AfterLoadAssembly` kaller
`TypeManager.InitializeAdditionalTypes(assembly)`, som registrerer systemtyper
via refleksjon.

Arbeidsmengden er liten: typisk et titall Temp-blokker à maks 60 celler per
frame, og bare mens soneverktøyet er aktivt.

## 3. UI

`UI/` er en vanlig UI-modul (`SafeDezone.mjs`) etter spillets
`npx-create-csii-ui-mod`-mal.

- `moduleRegistry.extend("game-ui/game/components/tool-options/mouse-tool-options/mouse-tool-options.tsx", "MouseToolOptions", …)`
  rendrer vanilla-komponenten og legger til en `Section` med én `ToolButton` når
  `tool.activeTool$.id === tool.ZONE_TOOL`. Barnet legges til med
  `cloneElement`, uten å mutere props.
- `Section`, `ToolButton`, tool-button-temaet, description-tooltip-temaet og
  `FOCUS_DISABLED` hentes fra `moduleRegistry.registry` (interne moduler, ikke
  offisielt API). Mangler en modul, vises knappen ikke, og det logges en
  advarsel i stedet for at UI-et krasjer.
- Bindinger (`SafeDezoneUISystem`, gruppe `SafeDezone`): `enabled` (C# → UI),
  `toggle` og `setEnabled` (UI → C#). Tilstanden lagres i
  `Setting.SafeDezoneEnabled` (settes til av ved hver oppstart, og kan også
  endres i Options).
- Tekst: `useLocalization().translate()` med nøkler som C# legger inn
  (`SafeDezone.SECTION_TITLE` m.fl.), med engelsk fallback i UI-koden.

**Inspirasjon (bare lest, ikke kopiert):**

- Yenyang, _Better Bulldozer_ (Paradox Mods 75250) og _Anarchy_ (74604):
  mønsteret med å hente `Section`/`ToolButton` fra modulregisteret
  («VanillaComponentResolver») og utvide `MouseToolOptions`.
- _Line Tool_ (75816): samme utvidelsespunkt.

Implementasjonen her er skrevet fra bunnen av.

## 4. Spilltyper og -metoder moden avhenger av

| Type / medlem                                                                                                                                                                | Bruk                                  | Risiko ved oppdatering                                                                                                                                                     |
| ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Game.Zones.Cell` (`m_State`, `m_Zone`), `CellFlags.Selected/Blocked`, `ZoneType.None`/`m_Index`                                                                            | Kjernen i filteret                    | Middels. Bitverdien for `Selected` sjekkes ved oppstart (`SafeDezoneFilter.FlagsMatchGame`), og filteret slår seg av hvis den er endret                                    |
| `Game.Objects.SearchSystem.GetStaticSearchTree`, `BoundsMask.OccupyZone/NotOverridden`, `ObjectGeometryData`, `ObjectUtils.CalculateBaseCorners/GetStandingLeg*/GetCollisionGeometry`, `ZoneUtils.CalculateCorners(Block, ValidArea)` | Objektdekning (`ObjectCoverage`)      | Middels. Speiler `CellOccupyJobs.ObjectIterator`; endres den logikken i spillet, kan dekningen avvike fra vanilla                                                            |
| `Game.Zones.Block`, `Game.Tools.Temp` (`m_Original`, `m_Flags`, `TempFlags.Delete`)                                                                                          | Spørring og kobling Temp → original   | Lav                                                                                                                                                                        |
| `Game.Common.Deleted`                                                                                                                                                        | Utelates i spørringen                 | Lav                                                                                                                                                                        |
| `Game.Tools.ToolSystem.activeTool`, `ZoneToolSystem`                                                                                                                         | Bare aktiv når soneverktøyet er valgt | Lav                                                                                                                                                                        |
| `Game.Tools.ApplyZonesSystem`                                                                                                                                                | Rekkefølge (`UpdateBefore`)           | Lav–middels. Hvis apply flyttes eller endres til å ikke bruke `Selected`, må vakten flyttes                                                                                |
| Rekkefølgen `GenerateZonesSystem` (Modification1) → `ModificationBarrier1` → Modification2                                                                                   | Preview-filteret                      | Middels. Flyttes generering til en senere fase, viser forhåndsvisningen feil (men vakten hindrer fortsatt feil apply for Marquee/første klikk, ikke nødvendigvis for drag) |
| Semantikken «Apply kopierer bare `Selected`-celler»                                                                                                                          | Hele ideen                            | Middels. Dette er den viktigste antakelsen                                                                                                                                 |
| `UpdateSystem.UpdateBefore<T>` / `UpdateBefore<T,U>` / `UpdateAt<T>`                                                                                                         | Registrering                          | Lav                                                                                                                                                                        |
| `Game.UI.UISystemBase`, `ValueBinding<bool>`, `TriggerBinding`, `TriggerBinding<bool>`                                                                                       | UI-bindinger                          | Lav                                                                                                                                                                        |
| `ModSetting`, `IDictionarySource`, `AssetDatabase.global.LoadSettings`                                                                                                       | Innstillinger og lokalisering         | Lav                                                                                                                                                                        |
| UI: `mouse-tool-options.tsx` (`MouseToolOptions`, `Section`), `tool-button.tsx` (`ToolButton`), `tool-button.module.scss`, `description-tooltip.module.scss`, `focus-key.ts` | Knappen                               | **Høy.** Interne stier/eksportnavn, og det er her UI-mods typisk brekker. Feiler pent (ingen knapp, men innstillingen i Options virker fortsatt)                           |
| `cs2/bindings` `tool.activeTool$`, `tool.ZONE_TOOL`                                                                                                                          | Vise knappen bare for soneverktøyet   | Lav                                                                                                                                                                        |

## 5. Kjente begrensninger og valg

- **«Opptatt» = dekket av et objekt med `OccupyZone`**, ikke `CellFlags.Occupied`
  (se avsnitt 1). Asset stamps og noen søyler beskytter også rutene sine.
  Vurdert som ønskelig. Tomme ruter bak eller mellom tomter kan dezones.
- **Alltid AV ved oppstart** (endret 2026-12-20, var på og huskes). En bruker
  som har glemt at moden er på, skal ikke lure på hvorfor dezoning ikke virker.
  Man slår den på når man trenger den, og den gjelder ut økten.
- **Gamepad:** `GamepadToolOptions` er ikke utvidet. Med håndkontroll brukes
  innstillingen i Options.
- **Ingen hurtigtast** i v1 (kan legges til med `RegisterKeyBindings` senere).
- **nb-NO-teksten** registreres, men vanilla har trolig ikke norsk som
  spillspråk. Den brukes bare hvis en språkmod legger til `nb-NO`.
- **Mods som erstatter soneverktøyet** (eget `ToolBaseSystem` for sonering) får
  ikke effekten, fordi filteret krever `activeTool == ZoneToolSystem`.
