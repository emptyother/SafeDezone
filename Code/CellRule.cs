namespace SafeDezone
{
    /// <summary>
    /// Den rene beslutningsregelen for Safe Dezone, uten avhengigheter til spillet.
    /// Holdes med primitive typer slik at den kan enhetstestes uten Unity/Mono
    /// (se tests/). Bitverdiene speiler <c>Game.Zones.CellFlags</c> i spill 1.7.0f1
    /// og sjekkes mot spillets enum ved oppstart (se <see cref="SafeDezoneFilter"/>).
    /// </summary>
    public static class CellRule
    {
        /// <summary><c>Game.Zones.CellFlags.Occupied</c> (0x20).</summary>
        public const ushort OccupiedFlag = 0x20;

        /// <summary><c>Game.Zones.CellFlags.Selected</c> (0x40).</summary>
        public const ushort SelectedFlag = 0x40;

        /// <summary><c>Game.Zones.ZoneType.None.m_Index</c>.</summary>
        public const ushort NoZone = 0;

        /// <summary>
        /// Skal denne Temp-cellen beskyttes mot dezoning?
        /// </summary>
        /// <param name="tempState">Flagg på cellen i Temp-blokken (forhåndsvisningen).</param>
        /// <param name="tempZone">Sonen Temp-cellen er i ferd med å få.</param>
        /// <param name="originalState">Flagg på samme celle i den ekte (originale) blokken.</param>
        /// <param name="originalZone">Sonen cellen har i dag.</param>
        /// <returns>
        /// <c>true</c> når verktøyet har valgt cellen (<c>Selected</c>), den er i ferd med å
        /// miste sonen sin (ny sone = None, gammel sone ≠ None), og den ekte cellen er
        /// opptatt (<c>Occupied</c>) av en bygning eller annet sone-okkuperende objekt.
        /// </returns>
        public static bool ShouldProtect(ushort tempState, ushort tempZone, ushort originalState, ushort originalZone)
        {
            bool selected = (tempState & SelectedFlag) != 0;
            bool becomesUnzoned = tempZone == NoZone && originalZone != NoZone;
            bool occupied = (originalState & OccupiedFlag) != 0;
            return selected && becomesUnzoned && occupied;
        }

        /// <summary>
        /// Ny flaggverdi for en beskyttet Temp-celle: samme som før, men uten <c>Selected</c>,
        /// slik at <c>ApplyZonesSystem</c> hopper over den og forhåndsvisningen ikke
        /// markerer den.
        /// </summary>
        public static ushort ProtectedState(ushort tempState)
        {
            return (ushort)(tempState & ~SelectedFlag);
        }
    }
}
