using Colossal.IO.AssetDatabase;
using Game.Modding;
using Game.Settings;

namespace SafeDezone
{
    [FileLocation(nameof(SafeDezone))]
    [SettingsUIGroupOrder(kBehaviourGroup, kDebugGroup)]
    [SettingsUIShowGroupName(kBehaviourGroup, kDebugGroup)]
    public class Setting : ModSetting
    {
        public const string kSection = "Main";
        public const string kBehaviourGroup = "Behaviour";
        public const string kDebugGroup = "Debug";

        public Setting(IMod mod) : base(mod)
        {
        }

        /// <summary>
        /// Samme verdi som knappen i zoning-toolbaren. Huskes mellom økter.
        /// </summary>
        [SettingsUISection(kSection, kBehaviourGroup)]
        public bool SafeDezoneEnabled { get; set; } = true;

        /// <summary>Logger hvor mange celler som ble beskyttet (Logs/SafeDezone.log).</summary>
        [SettingsUISection(kSection, kDebugGroup)]
        public bool VerboseLogging { get; set; }

        public override void SetDefaults()
        {
            SafeDezoneEnabled = true;
            VerboseLogging = false;
        }
    }
}
