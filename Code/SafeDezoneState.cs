using System;

namespace SafeDezone
{
    /// <summary>
    /// Gjeldende av/på-tilstand. Lagres i <see cref="Setting.SafeDezoneEnabled"/> slik at
    /// valget huskes mellom økter, og deles mellom UI-knappen og innstillingsmenyen.
    /// </summary>
    public static class SafeDezoneState
    {
        public static event Action<bool> Changed;

        public static bool Enabled => Mod.Setting?.SafeDezoneEnabled ?? true;

        public static void Set(bool value)
        {
            Setting setting = Mod.Setting;
            if (setting == null || setting.SafeDezoneEnabled == value)
            {
                return;
            }

            setting.SafeDezoneEnabled = value;
            setting.ApplyAndSave();
            Changed?.Invoke(value);
        }

        public static void Toggle() => Set(!Enabled);
    }
}
