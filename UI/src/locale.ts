// Nøklene legges inn fra C# (Code/Locale/LocaleKeys.cs). Fallback brukes hvis C#-delen
// ikke er lastet eller språket mangler oversettelse.
export const LocaleKeys = {
  SectionTitle: ["SafeDezone.SECTION_TITLE", "Dezone"],
  TooltipTitle: ["SafeDezone.TOOLTIP_TITLE", "Safe dezone"],
  TooltipDescription: [
    "SafeDezone.TOOLTIP_DESCRIPTION",
    "Right-click dezoning skips cells that have a building on them, so existing buildings keep their zone.",
  ],
} as const;
