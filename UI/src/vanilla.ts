// Henter vanilla-komponenter fra spillets modulregister ved behov.
//
// Idé fra Yenyangs mods (Better Bulldozer m.fl., «VanillaComponentResolver»): de interne
// tool-options-komponentene er ikke en del av det offisielle cs2/ui-API-et, men kan hentes
// fra moduleRegistry med modulsti + eksportnavn. Egen implementasjon, ikke kopiert.
//
// Stiene er verifisert mot Cities2_Data/Content/Game/UI/index.js i spill 1.7.0f1.
import { ModuleRegistry } from "cs2/modding";

export const MOUSE_TOOL_OPTIONS_PATH =
  "game-ui/game/components/tool-options/mouse-tool-options/mouse-tool-options.tsx";

const modules = {
  Section: [MOUSE_TOOL_OPTIONS_PATH, "Section"],
  ToolButton: ["game-ui/game/components/tool-options/tool-button/tool-button.tsx", "ToolButton"],
  toolButtonTheme: ["game-ui/game/components/tool-options/tool-button/tool-button.module.scss", "classes"],
  descriptionTooltipTheme: [
    "game-ui/common/tooltip/description-tooltip/description-tooltip.module.scss",
    "classes",
  ],
  FOCUS_DISABLED: ["game-ui/common/focus/focus-key.ts", "FOCUS_DISABLED"],
} as const;

type Key = keyof typeof modules;

let registry: ModuleRegistry | null = null;
const cache: Partial<Record<Key, any>> = {};

export function setRegistry(moduleRegistry: ModuleRegistry) {
  registry = moduleRegistry;
}

/** Returnerer null (og logger én gang) hvis en modul har forsvunnet i en spilloppdatering. */
export function vanilla(key: Key): any {
  if (key in cache) {
    return cache[key];
  }
  const [path, exportName] = modules[key];
  const value = registry?.registry.get(path)?.[exportName] ?? null;
  if (value == null) {
    console.warn(`SafeDezone: fant ikke ${exportName} i ${path}. Knappen vises ikke.`);
  }
  cache[key] = value;
  return value;
}
