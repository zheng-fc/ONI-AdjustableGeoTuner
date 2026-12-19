using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace AdjustableGeoTuner
{
    public static class STRINGS
    {
        public static class UI
        {
            public static class UISIDESCREENS
            {
                public static class ADJUSTABLE_GEOTUNER
                {
                    public static LocString TITLE = "Geotuning Level";
                    public static LocString UNITS = " Lv";
                    public static LocString TOOLTIP =
                        "Set the geotuning level provided by this Geotuner (1-5). A single Geotuner can fully tune a target geyser.";
                    public static LocString TOOLTIP_FORMAT =
                        "Current Geotuning Level: <b>Lv {0}</b> (equivalent to {0} vanilla Geotuners)\n• Material Consumption Multiplier: <b>{1}×</b>\n• Active Power Draw: <b>{2:F0} W</b>\n(If other Geotuners target the same geyser, total level is automatically capped at 5)";
                }
            }
        }

        public static class ADJUSTABLEGEOTUNER
        {
            public static class OPTIONS
            {
                public static LocString CATEGORY_TUNING = "Tuning Settings";
                public static LocString CATEGORY_CONSUMPTION = "Consumption Rules";

                public static class DEFAULT_TUNING_LEVEL
                {
                    public static LocString NAME = "Default Geotuning Level";
                    public static LocString TOOLTIP =
                        "Default geotuning level for newly built Geotuners (1-5, default 5 for full tuning with a single building).\nYou can still select any Geotuner in-game and adjust its slider freely.";
                }

                public static class SCALE_MATERIAL_CONSUMPTION
                {
                    public static LocString NAME = "Scale Material Consumption with Level";
                    public static LocString TOOLTIP =
                        "Enabled (default): A Level N Geotuner consumes N× consumable materials (matching N vanilla Geotuners while saving space and construction).\nDisabled: Always consumes 1× materials regardless of tuning level.";
                }

                public static class SCALE_POWER_CONSUMPTION
                {
                    public static LocString NAME = "Scale Power Consumption with Level";
                    public static LocString TOOLTIP =
                        "Enabled (default): Active power draw is 120 W × tuning level (600 W at Level 5, matching 5 vanilla Geotuners).\nDisabled: Always draws the vanilla 120 W regardless of tuning level.";
                }
            }
        }
    }

    public static class GeoTunerStrings
    {
        public const string SLIDER_TITLE_KEY = "STRINGS.UI.UISIDESCREENS.ADJUSTABLE_GEOTUNER.TITLE";
        public const string SLIDER_TOOLTIP_KEY = "STRINGS.UI.UISIDESCREENS.ADJUSTABLE_GEOTUNER.TOOLTIP";

        private static bool registered;

        public static void RegisterAndLoadTranslations(string modDir)
        {
            if (!registered)
            {
                LocString.CreateLocStringKeys(typeof(STRINGS), "");
                registered = true;
            }

            if (string.IsNullOrEmpty(modDir))
            {
                return;
            }

            Localization.Locale locale = Localization.GetLocale();
            if (locale == null)
            {
                return;
            }

            string translationsDir = Path.Combine(modDir, "translations");
            string poPath = null;

            if (!string.IsNullOrEmpty(locale.Code))
            {
                string exactPath = Path.Combine(translationsDir, locale.Code + ".po");
                if (File.Exists(exactPath))
                {
                    poPath = exactPath;
                }
            }

            if (poPath == null &&
                (locale.Lang == Localization.Language.Chinese ||
                 (!string.IsNullOrEmpty(locale.Code) &&
                  locale.Code.StartsWith("zh", StringComparison.OrdinalIgnoreCase))))
            {
                string zhPath = Path.Combine(translationsDir, "zh.po");
                if (File.Exists(zhPath))
                {
                    poPath = zhPath;
                }
            }

            if (poPath != null)
            {
                Dictionary<string, string> loadedStrings = Localization.LoadStringsFile(poPath, false);
                if (loadedStrings != null && loadedStrings.Count > 0)
                {
                    Localization.OverloadStrings(loadedStrings);
                    foreach (KeyValuePair<string, string> pair in loadedStrings)
                    {
                        if (!string.IsNullOrEmpty(pair.Key) && pair.Value != null)
                        {
                            Strings.Add(pair.Key, pair.Value);
                        }
                    }
                    ApplyTranslationsToLocStrings(typeof(STRINGS), loadedStrings);
                    Debug.Log($"[AdjustableGeoTuner] Loaded {loadedStrings.Count} translations from {poPath}");
                }
            }
        }

        private static void ApplyTranslationsToLocStrings(Type rootType, Dictionary<string, string> loadedStrings)
        {
            FieldInfo[] fields = rootType.GetFields(BindingFlags.Public | BindingFlags.Static);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                if (field.FieldType == typeof(LocString))
                {
                    if (field.GetValue(null) is LocString current &&
                        !string.IsNullOrEmpty(current.key.String) &&
                        loadedStrings.TryGetValue(current.key.String, out string translated))
                    {
                        field.SetValue(null, new LocString(translated, current.key.String));
                    }
                }
            }

            Type[] nestedTypes = rootType.GetNestedTypes(BindingFlags.Public);
            for (int i = 0; i < nestedTypes.Length; i++)
            {
                ApplyTranslationsToLocStrings(nestedTypes[i], loadedStrings);
            }
        }
    }
}
