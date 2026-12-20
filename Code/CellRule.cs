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
        /// <summary><c>Game.Zones.CellFlags.Selected</c> (0x40).</summary>
        public const ushort SelectedFlag = 0x40;

        /// <summary><c>Game.Zones.ZoneType.None.m_Index</c>.</summary>
        public const ushort NoZone = 0;

        /// <summary>
        /// Skal denne Temp-cellen beskyttes mot dezoning?
        /// </summary>
        /// <param name="tempState">Flagg på cellen i Temp-blokken (forhåndsvisningen).</param>
        /// <param name="tempZone">Sonen Temp-cellen er i ferd med å få.</param>
        /// <param name="originalZone">Sonen cellen har i dag.</param>
        /// <param name="coveredByObject">
        /// Cellen dekkes av en bygning eller et annet sone-okkuperende objekt (se
        /// <c>ObjectCoverage</c>). Ikke det samme som <c>CellFlags.Occupied</c>: spillet
        /// sprer det flagget også til tomme celler bak og mellom tomter.
        /// </param>
        /// <returns>
        /// <c>true</c> når verktøyet har valgt cellen (<c>Selected</c>), den er i ferd med å
        /// miste sonen sin (ny sone = None, gammel sone ≠ None), og den dekkes av et objekt.
        /// </returns>
        public static bool ShouldProtect(ushort tempState, ushort tempZone, ushort originalZone, bool coveredByObject)
        {
            bool selected = (tempState & SelectedFlag) != 0;
            bool becomesUnzoned = tempZone == NoZone && originalZone != NoZone;
            return selected && becomesUnzoned && coveredByObject;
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
