using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Modding;
using Game.SceneFlow;
using Game.Tools;
using SafeDezone.Locale;
using SafeDezone.Systems;

namespace SafeDezone
{
    public class Mod : IMod
    {
        public static readonly ILog log = LogManager.GetLogger(nameof(SafeDezone)).SetShowsErrorsInUI(false);

        public static Setting Setting { get; private set; }

        public static bool VerboseLogging => Setting?.VerboseLogging ?? false;

        public void OnLoad(UpdateSystem updateSystem)
        {
            log.Info($"{nameof(OnLoad)} {typeof(Mod).Assembly.GetName().Version}");

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                log.Info($"Current mod asset at {asset.path}");
            }

            Setting = new Setting(this);
            Setting.RegisterInOptionsUI();

            var localization = GameManager.instance.localizationManager;
            localization.AddSource("en-US", new LocaleEN(Setting));
            localization.AddSource("nb-NO", new LocaleNB(Setting));

            AssetDatabase.global.LoadSettings(nameof(SafeDezone), Setting, new Setting(this));

            // Alltid av ved oppstart, uansett hva som ble lagret i forrige økt. En bruker
            // som har glemt at moden er på, skal ikke lure på hvorfor dezoning ikke virker.
            Setting.SafeDezoneEnabled = false;

            // 1) Forhåndsvisning: i starten av Modification2, rett etter at
            //    ModificationBarrier1 har opprettet Temp-blokkene fra GenerateZonesSystem.
            updateSystem.UpdateBefore<SafeDezonePreviewSystem>(SystemUpdatePhase.Modification2);

            // 2) Vakt rett før ApplyZonesSystem, for SetZoneTypeJob-tilfellet i
            //    ZoneToolSystem.Cancel() (første høyreklikk).
            updateSystem.UpdateBefore<SafeDezoneApplyGuardSystem, ApplyZonesSystem>(SystemUpdatePhase.ApplyTool);

            // 3) UI-bindinger for knappen i zoning-toolbaren.
            updateSystem.UpdateAt<SafeDezoneUISystem>(SystemUpdatePhase.UIUpdate);

            log.Info($"Safe dezoning er {(SafeDezoneState.Enabled ? "på" : "av")}");
        }

        public void OnDispose()
        {
            log.Info(nameof(OnDispose));
            if (Setting != null)
            {
                Setting.UnregisterInOptionsUI();
                Setting = null;
            }
        }
    }
}
