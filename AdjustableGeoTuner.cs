using System.Collections.Generic;
using System.Reflection;
using KSerialization;
using UnityEngine;

namespace AdjustableGeoTuner
{
    /// <summary>
    /// 挂载在地质调谐仪上的可调等级组件：
    /// - 实现 ISingleSliderControl，在右侧面板提供 1~5 级调谐等级滑块与输入框；
    /// - 动态同步喷孔的 GeyserModification（安全替换值类型 struct）、耗材容量、耗电量与 UI 计数。
    /// </summary>
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class AdjustableGeoTuner : KMonoBehaviour, ISingleSliderControl
    {
        public const float BaseGeoTunerWatts = 120f;

        private static readonly HashSet<AdjustableGeoTuner> ActiveInstances =
            new HashSet<AdjustableGeoTuner>();

        private static readonly MethodInfo GeyserRefreshStatusMethod =
            typeof(Geyser).GetMethod("RefreshGeotunerStatusItem", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static readonly MethodInfo SideScreenRefreshOptionsMethod =
            typeof(GeoTunerSideScreen).GetMethod("RefreshOptions", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static void OnCopySettingsCallback(object target, object data)
        {
            if (target is AdjustableGeoTuner tuner)
            {
                tuner.OnCopySettings(data as GameObject);
            }
        }

        [Serialize]
        private int tuningLevel = -1;

        [MyCmpGet]
        private EnergyConsumer energyConsumer = null;

        private GeoTuner.Instance cachedSmi;

        public GeoTuner.Instance Smi
        {
            get
            {
                if (cachedSmi == null && gameObject != null)
                {
                    cachedSmi = gameObject.GetSMI<GeoTuner.Instance>();
                }
                return cachedSmi;
            }
        }

        public int TuningLevel
        {
            get
            {
                if (tuningLevel < 1)
                {
                    int defaultLevel = GeoTunerOptions.Current != null
                        ? GeoTunerOptions.Current.GetClampedDefaultLevel()
                        : GeoTunerConfig.MAX_GEOTUNED;
                    return Mathf.Clamp(defaultLevel, 1, GeoTunerConfig.MAX_GEOTUNED);
                }
                return Mathf.Clamp(tuningLevel, 1, GeoTunerConfig.MAX_GEOTUNED);
            }
            set
            {
                int maxAllowed = GetMaxAllowedLevelForCurrentTarget();
                int clamped = Mathf.Clamp(value, 1, maxAllowed);
                if (tuningLevel != clamped)
                {
                    tuningLevel = clamped;
                    ApplyAllChanges();
                }
            }
        }

        // ====== ISingleSliderControl 实现 ======

        public string SliderTitleKey => GeoTunerStrings.UI.UISIDESCREENS.ADJUSTABLE_GEOTUNER.TITLE_KEY;

        public string SliderUnits => GeoTunerStrings.UI.UISIDESCREENS.ADJUSTABLE_GEOTUNER.UNITS;

        public int SliderDecimalPlaces(int index) => 0;

        public float GetSliderMin(int index) => 1f;

        public float GetSliderMax(int index) => GeoTunerConfig.MAX_GEOTUNED;

        public float GetSliderValue(int index) => TuningLevel;

        public void SetSliderValue(float value, int index)
        {
            int requested = Mathf.RoundToInt(value);
            TuningLevel = requested;
            RefreshOpenSideScreens(snapSlider: TuningLevel != requested);
        }

        public string GetSliderTooltipKey(int index) => GeoTunerStrings.UI.UISIDESCREENS.ADJUSTABLE_GEOTUNER.TOOLTIP_KEY;

        public string GetSliderTooltip(int index)
        {
            int level = TuningLevel;
            bool scaleMat = GeoTunerOptions.Current == null || GeoTunerOptions.Current.ScaleMaterialConsumption;
            bool scalePwr = GeoTunerOptions.Current == null || GeoTunerOptions.Current.ScalePowerConsumption;

            int matMult = scaleMat ? level : 1;
            float watts = BaseGeoTunerWatts * (scalePwr ? level : 1);

            return string.Format(
                GeoTunerStrings.UI.UISIDESCREENS.ADJUSTABLE_GEOTUNER.TOOLTIP_FORMAT,
                level,
                matMult,
                watts);
        }

        // ====== 生命周期 ======

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            Subscribe((int)GameHashes.CopySettings, OnCopySettingsCallback, this);
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            ActiveInstances.Add(this);

            GeoTuner.Instance smi = Smi;
            if (tuningLevel < 1)
            {
                Geyser existingTarget = smi != null ? (smi.GetFutureGeyser() ?? smi.GetAssignedGeyser()) : null;
                if (existingTarget != null && GetOtherTunersTotalLevel(existingTarget, smi, includeFuture: true) > 0)
                {
                    // 兼容旧存档已有多台原版调谐仪指向同一喷孔的情况，保持每台 1 级避免超限
                    tuningLevel = 1;
                }
                else
                {
                    int defLevel = GeoTunerOptions.Current != null
                        ? GeoTunerOptions.Current.GetClampedDefaultLevel()
                        : GeoTunerConfig.MAX_GEOTUNED;
                    tuningLevel = Mathf.Clamp(defLevel, 1, GetMaxAllowedLevelForCurrentTarget());
                }
            }
            else
            {
                tuningLevel = Mathf.Clamp(tuningLevel, 1, GetMaxAllowedLevelForCurrentTarget());
            }

            ApplyAllChanges();
        }

        protected override void OnCleanUp()
        {
            ActiveInstances.Remove(this);
            base.OnCleanUp();
        }

        // ====== 全局与单台同步逻辑 ======

        public static void RefreshAllActiveTuners()
        {
            foreach (AdjustableGeoTuner tuner in ActiveInstances)
            {
                if (tuner != null && tuner.gameObject != null)
                {
                    tuner.ApplyAllChanges();
                }
            }
        }

        public static int GetTunerLevel(GeoTuner.Instance smi)
        {
            if (smi == null || smi.gameObject == null)
            {
                return 1;
            }

            AdjustableGeoTuner adj = smi.gameObject.GetComponent<AdjustableGeoTuner>();
            return adj != null ? adj.TuningLevel : 1;
        }

        /// <summary>
        /// 计算同一星体上除 excludeSmi 以外，指向指定喷孔的所有调谐仪等级总和。
        /// </summary>
        public static int GetOtherTunersTotalLevel(Geyser geyser, GeoTuner.Instance excludeSmi, bool includeFuture)
        {
            if (geyser == null)
            {
                return 0;
            }

            int worldId = geyser.GetMyWorldId();
            List<GeoTuner.Instance> tuners = Components.GeoTuners.GetItems(worldId);
            if (tuners == null)
            {
                return 0;
            }

            int sum = 0;
            for (int i = 0; i < tuners.Count; i++)
            {
                GeoTuner.Instance item = tuners[i];
                if (item == null || item == excludeSmi)
                {
                    continue;
                }

                bool matches = includeFuture
                    ? (item.GetFutureGeyser() == geyser || item.GetAssignedGeyser() == geyser)
                    : (item.GetAssignedGeyser() == geyser);

                if (matches)
                {
                    sum += GetTunerLevel(item);
                }
            }

            return sum;
        }

        public int GetMaxAllowedLevelForCurrentTarget()
        {
            GeoTuner.Instance smi = Smi;
            if (smi == null)
            {
                return GeoTunerConfig.MAX_GEOTUNED;
            }

            Geyser target = smi.GetFutureGeyser() ?? smi.GetAssignedGeyser();
            if (target == null)
            {
                return GeoTunerConfig.MAX_GEOTUNED;
            }

            int others = GetOtherTunersTotalLevel(target, smi, includeFuture: true);
            return Mathf.Clamp(GeoTunerConfig.MAX_GEOTUNED - others, 1, GeoTunerConfig.MAX_GEOTUNED);
        }

        public void ClampToTargetGeyser(Geyser targetGeyser)
        {
            if (targetGeyser == null)
            {
                return;
            }

            int others = GetOtherTunersTotalLevel(targetGeyser, Smi, includeFuture: true);
            int maxAllowed = Mathf.Clamp(GeoTunerConfig.MAX_GEOTUNED - others, 1, GeoTunerConfig.MAX_GEOTUNED);
            if (TuningLevel > maxAllowed)
            {
                tuningLevel = maxAllowed;
                ApplyAllChanges();
            }
        }

        public void ApplyAllChanges()
        {
            SyncPowerConsumption();

            GeoTuner.Instance smi = Smi;
            if (smi != null)
            {
                SyncGeyserModification(smi);
                SyncStorageRequirements(smi);
            }
        }

        public void SyncPowerConsumption()
        {
            if (energyConsumer == null)
            {
                energyConsumer = GetComponent<EnergyConsumer>();
            }

            if (energyConsumer != null)
            {
                bool scalePwr = GeoTunerOptions.Current == null || GeoTunerOptions.Current.ScalePowerConsumption;
                int mult = scalePwr ? TuningLevel : 1;
                energyConsumer.BaseWattageRating = BaseGeoTunerWatts * mult;
            }
        }

        /// <summary>
        /// 安全替换并按等级放大 GeyserModification（注意 GeyserModification 是值类型 struct，
        /// 若当前已生效，必须先用旧 struct 从 Geyser.modifications 移除，再写入新 struct 并重新添加）。
        /// </summary>
        public void SyncGeyserModification(GeoTuner.Instance smi)
        {
            if (smi == null)
            {
                return;
            }

            Geyser assigned = smi.GetAssignedGeyser();
            if (assigned == null)
            {
                return;
            }

            GeoTunerConfig.GeotunedGeyserSettings settings = smi.def.GetSettingsForGeyser(assigned);
            int level = TuningLevel;

            bool wasActive = false;
            if (assigned.modifications != null)
            {
                for (int i = assigned.modifications.Count - 1; i >= 0; i--)
                {
                    if (assigned.modifications[i].originID == smi.originID)
                    {
                        Geyser.GeyserModification oldMod = assigned.modifications[i];
                        assigned.RemoveModification(oldMod);
                        wasActive = true;
                    }
                }
            }

            Geyser.GeyserModification scaled = settings.template;
            scaled.originID = smi.originID;
            scaled.massPerCycleModifier *= level;
            scaled.temperatureModifier *= level;
            scaled.iterationDurationModifier *= level;
            scaled.iterationPercentageModifier *= level;
            scaled.yearDurationModifier *= level;
            scaled.yearPercentageModifier *= level;
            scaled.maxPressureModifier *= level;

            smi.currentGeyserModification = scaled;

            if (wasActive)
            {
                assigned.AddModification(scaled);
            }

            GeyserRefreshStatusMethod?.Invoke(assigned, null);
            assigned.RefreshGeotunerFeedback();
        }

        /// <summary>
        /// 按调谐等级与配置同步耗材存储容量及配送请求（MinimumMass 保持单级基数，确保搬运上限较低的复制人可分多次送达）。
        /// </summary>
        public void SyncStorageRequirements(GeoTuner.Instance smi)
        {
            if (smi == null)
            {
                return;
            }

            Geyser assigned = smi.GetAssignedGeyser();
            if (assigned == null)
            {
                return;
            }

            GeoTunerConfig.GeotunedGeyserSettings settings = smi.def.GetSettingsForGeyser(assigned);
            bool scaleMat = GeoTunerOptions.Current == null || GeoTunerOptions.Current.ScaleMaterialConsumption;
            int mult = scaleMat ? TuningLevel : 1;

            float baseQty = settings.quantity;
            float targetQty = baseQty * mult;

            if (smi.storage != null)
            {
                smi.storage.capacityKg = targetQty;
                float excess = smi.storage.MassStored() - targetQty;
                if (excess > 0.001f)
                {
                    smi.storage.DropSome(settings.material, excess);
                }
            }

            if (smi.manualDelivery != null)
            {
                smi.manualDelivery.capacity = targetQty;
                smi.manualDelivery.refillMass = targetQty;
                smi.manualDelivery.MinimumMass = Mathf.Min(baseQty, targetQty);
            }
        }

        private void OnCopySettings(GameObject sourceGo)
        {
            if (sourceGo == null)
            {
                return;
            }

            AdjustableGeoTuner source = sourceGo.GetComponent<AdjustableGeoTuner>();
            if (source != null)
            {
                TuningLevel = source.TuningLevel;
                RefreshOpenSideScreens();
            }
        }

        private void RefreshOpenSideScreens(bool snapSlider = false)
        {
            if (DetailsScreen.Instance != null &&
                SelectTool.Instance != null &&
                SelectTool.Instance.selected != null &&
                SelectTool.Instance.selected.gameObject == gameObject)
            {
                GeoTunerSideScreen[] screens = DetailsScreen.Instance.GetComponentsInChildren<GeoTunerSideScreen>(true);
                if (screens != null)
                {
                    for (int i = 0; i < screens.Length; i++)
                    {
                        if (screens[i] != null && screens[i].gameObject.activeInHierarchy)
                        {
                            SideScreenRefreshOptionsMethod?.Invoke(screens[i], new object[] { null });
                        }
                    }
                }

                if (snapSlider)
                {
                    SingleSliderSideScreen[] sliders = DetailsScreen.Instance.GetComponentsInChildren<SingleSliderSideScreen>(true);
                    if (sliders != null)
                    {
                        for (int i = 0; i < sliders.Length; i++)
                        {
                            if (sliders[i] != null && sliders[i].gameObject.activeInHierarchy)
                            {
                                sliders[i].SetTarget(gameObject);
                            }
                        }
                    }
                }
            }
        }
    }
}
