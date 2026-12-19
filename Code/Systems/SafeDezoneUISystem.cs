using Colossal.UI.Binding;
using Game.UI;
using UnityEngine.Scripting;

namespace SafeDezone.Systems
{
    /// <summary>
    /// Bindinger mellom C# og UI-modulen (UI/src). Gruppenavnet må stemme med
    /// <c>BINDING_GROUP</c> i UI/src/bindings.ts.
    ///
    ///   SafeDezone.enabled         (C# → UI)  bool, om safe-modus er på
    ///   SafeDezone.toggle          (UI → C#)  slå av/på
    ///   SafeDezone.setEnabled      (UI → C#)  sett eksplisitt
    /// </summary>
    public class SafeDezoneUISystem : UISystemBase
    {
        public const string kGroup = "SafeDezone";

        private ValueBinding<bool> m_Enabled;

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            AddBinding(m_Enabled = new ValueBinding<bool>(kGroup, "enabled", SafeDezoneState.Enabled));
            AddBinding(new TriggerBinding(kGroup, "toggle", SafeDezoneState.Toggle));
            AddBinding(new TriggerBinding<bool>(kGroup, "setEnabled", SafeDezoneState.Set));
        }

        [Preserve]
        protected override void OnUpdate()
        {
            base.OnUpdate();

            // Fanger også opp endringer gjort i innstillingsmenyen.
            // ValueBinding.Update sender bare når verdien faktisk endres.
            m_Enabled.Update(SafeDezoneState.Enabled);
        }

        [Preserve]
        public SafeDezoneUISystem()
        {
        }
    }
}
