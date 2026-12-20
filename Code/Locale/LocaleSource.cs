using System.Collections.Generic;
using Colossal;

namespace SafeDezone.Locale
{
    /// <summary>
    /// Felles lokaliseringskilde. Hver språkklasse fyller bare inn tekstene,
    /// mens nøklene genereres fra <see cref="Setting"/> her.
    /// </summary>
    public abstract class LocaleSource : IDictionarySource
    {
        private readonly Setting m_Setting;

        protected LocaleSource(Setting setting)
        {
            m_Setting = setting;
        }

        protected abstract string ModName { get; }
        protected abstract string TabMain { get; }
        protected abstract string GroupBehaviour { get; }
        protected abstract string GroupDebug { get; }
        protected abstract string EnabledLabel { get; }
        protected abstract string EnabledDesc { get; }
        protected abstract string VerboseLabel { get; }
        protected abstract string VerboseDesc { get; }
        protected abstract string SectionTitle { get; }
        protected abstract string TooltipTitle { get; }
        protected abstract string TooltipDescription { get; }

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { m_Setting.GetSettingsLocaleID(), ModName },
                { m_Setting.GetOptionTabLocaleID(Setting.kSection), TabMain },
                { m_Setting.GetOptionGroupLocaleID(Setting.kBehaviourGroup), GroupBehaviour },
                { m_Setting.GetOptionGroupLocaleID(Setting.kDebugGroup), GroupDebug },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.SafeDezoneEnabled)), EnabledLabel },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.SafeDezoneEnabled)), EnabledDesc },
                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.VerboseLogging)), VerboseLabel },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.VerboseLogging)), VerboseDesc },

                { LocaleKeys.SectionTitle, SectionTitle },
                { LocaleKeys.ButtonTooltipTitle, TooltipTitle },
                { LocaleKeys.ButtonTooltipDescription, TooltipDescription },
            };
        }

        public void Unload()
        {
        }
    }

    public class LocaleEN : LocaleSource
    {
        public LocaleEN(Setting setting) : base(setting) { }

        protected override string ModName => "Safe Dezone";
        protected override string TabMain => "Main";
        protected override string GroupBehaviour => "Behaviour";
        protected override string GroupDebug => "Debugging";
        protected override string EnabledLabel => "Safe dezoning";
        protected override string EnabledDesc => "When enabled, dezoning with the zoning tools (fill, marquee, paint) only removes zoning from empty cells. Cells with a building on them keep their zone. Same as the button in the zoning tool options. Always off when the game starts.";
        protected override string VerboseLabel => "Verbose logging";
        protected override string VerboseDesc => "Write the number of protected cells to Logs/SafeDezone.log. Only useful for troubleshooting.";
        protected override string SectionTitle => "Dezone";
        protected override string TooltipTitle => "Safe dezone";
        protected override string TooltipDescription => "Right-click dezoning skips cells that have a building on them, so existing buildings keep their zone. Works with Fill, Marquee and Paint.";
    }

    public class LocaleNB : LocaleSource
    {
        public LocaleNB(Setting setting) : base(setting) { }

        protected override string ModName => "Safe Dezone";
        protected override string TabMain => "Generelt";
        protected override string GroupBehaviour => "Oppførsel";
        protected override string GroupDebug => "Feilsøking";
        protected override string EnabledLabel => "Trygg avsoning";
        protected override string EnabledDesc => "Når dette er på, fjerner avsoning med soneverktøyene (fyll, rektangel, mal) bare sonen på tomme ruter. Ruter med en bygning på beholder sonen sin. Samme som knappen i verktøyalternativene for soning. Er alltid av når spillet starter.";
        protected override string VerboseLabel => "Detaljert logging";
        protected override string VerboseDesc => "Skriv antall beskyttede ruter til Logs/SafeDezone.log. Bare nyttig ved feilsøking.";
        protected override string SectionTitle => "Avsoning";
        protected override string TooltipTitle => "Trygg avsoning";
        protected override string TooltipDescription => "Avsoning med høyreklikk hopper over ruter som har en bygning på seg, så eksisterende bygninger beholder sonen sin. Virker med Fyll, Rektangel og Mal.";
    }
}
