using System.Collections.Generic;
using Newtonsoft.Json;
using PeterHan.PLib.Options;
using UnityEngine;

namespace AdjustableGeoTuner
{
    [JsonObject(MemberSerialization.OptIn)]
    [ConfigFile(IndentOutput: true, SharedConfigLocation: true)]
    [ModInfo("https://github.com/zheng-fc/ONI-AdjustableGeoTuner")]
    public sealed class GeoTunerOptions : SingletonOptions<GeoTunerOptions>, IOptions
    {
        private static GeoTunerOptions current;

        public static GeoTunerOptions Current => current ?? Instance;

        [Option(
            "AdjustableGeoTuner.STRINGS.ADJUSTABLEGEOTUNER.OPTIONS.DEFAULT_TUNING_LEVEL.NAME",
            "AdjustableGeoTuner.STRINGS.ADJUSTABLEGEOTUNER.OPTIONS.DEFAULT_TUNING_LEVEL.TOOLTIP",
            "AdjustableGeoTuner.STRINGS.ADJUSTABLEGEOTUNER.OPTIONS.CATEGORY_TUNING")]
        [Limit(1, GeoTunerConfig.MAX_GEOTUNED)]
        [JsonProperty]
        public int DefaultTuningLevel { get; set; } = GeoTunerConfig.MAX_GEOTUNED;

        [Option(
            "AdjustableGeoTuner.STRINGS.ADJUSTABLEGEOTUNER.OPTIONS.SCALE_MATERIAL_CONSUMPTION.NAME",
            "AdjustableGeoTuner.STRINGS.ADJUSTABLEGEOTUNER.OPTIONS.SCALE_MATERIAL_CONSUMPTION.TOOLTIP",
            "AdjustableGeoTuner.STRINGS.ADJUSTABLEGEOTUNER.OPTIONS.CATEGORY_CONSUMPTION")]
        [JsonProperty]
        public bool ScaleMaterialConsumption { get; set; } = true;

        [Option(
            "AdjustableGeoTuner.STRINGS.ADJUSTABLEGEOTUNER.OPTIONS.SCALE_POWER_CONSUMPTION.NAME",
            "AdjustableGeoTuner.STRINGS.ADJUSTABLEGEOTUNER.OPTIONS.SCALE_POWER_CONSUMPTION.TOOLTIP",
            "AdjustableGeoTuner.STRINGS.ADJUSTABLEGEOTUNER.OPTIONS.CATEGORY_CONSUMPTION")]
        [JsonProperty]
        public bool ScalePowerConsumption { get; set; } = true;

        public int GetClampedDefaultLevel() => Mathf.Clamp(DefaultTuningLevel, 1, GeoTunerConfig.MAX_GEOTUNED);

        public IEnumerable<IOptionsEntry> CreateOptions()
        {
            return null;
        }

        public void OnOptionsChanged()
        {
            current = this;
            AdjustableGeoTuner.RefreshAllActiveTuners();
        }
    }
}
