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
            "新建调谐仪默认调谐等级",
            "新建造的地质调谐仪默认使用的调谐等级（1~5 级，默认 5 级，即单台直接满调谐）。\n建造后仍可在游戏内选中调谐仪自由拖动滑块调整。",
            "调谐设置")]
        [Limit(1, GeoTunerConfig.MAX_GEOTUNED)]
        [JsonProperty]
        public int DefaultTuningLevel { get; set; } = GeoTunerConfig.MAX_GEOTUNED;

        [Option(
            "按调谐等级等比消耗耗材",
            "开启（默认）：单台 N 级调谐消耗 N 倍实验材料（与建造 N 台原版调谐仪总耗材一致，仅省去重复建造与占地）。\n关闭：无论设定几级调谐，均只消耗 1 台份实验材料。",
            "消耗规则")]
        [JsonProperty]
        public bool ScaleMaterialConsumption { get; set; } = true;

        [Option(
            "按调谐等级等比消耗电力",
            "开启（默认）：工作耗电量为 120 W × 调谐等级（5 级为 600 W，与 5 台原版总耗电一致）。\n关闭：无论设定几级调谐，耗电量固定为原版 120 W。",
            "消耗规则")]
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
