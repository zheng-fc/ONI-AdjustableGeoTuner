using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;
using TMPro;
using UnityEngine;

namespace AdjustableGeoTuner
{
    public sealed class Mod : UserMod2
    {
        internal static string ModDirectory { get; private set; }

        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);

            ModDirectory = !string.IsNullOrEmpty(path)
                ? path
                : Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

            PUtil.InitLibrary(false);
            new POptions().RegisterOptions(this, typeof(GeoTunerOptions));

            GeoTunerStrings.RegisterAndLoadTranslations(ModDirectory);
        }
    }

    [HarmonyPatch(typeof(Localization), nameof(Localization.Initialize))]
    internal static class Patch_Localization_Initialize
    {
        private static void Postfix()
        {
            GeoTunerStrings.RegisterAndLoadTranslations(Mod.ModDirectory);
        }
    }

    /// <summary>
    /// 1. 为地质调谐仪挂载可调调谐等级组件 AdjustableGeoTuner。
    /// </summary>
    [HarmonyPatch(typeof(GeoTunerConfig), nameof(GeoTunerConfig.ConfigureBuildingTemplate))]
    internal static class Patch_GeoTunerConfig_ConfigureBuildingTemplate
    {
        private static void Postfix(GameObject go)
        {
            if (go != null)
            {
                go.AddOrGet<AdjustableGeoTuner>();
            }
        }
    }

    /// <summary>
    /// 2. 当调谐仪切换目标喷孔并刷新 GeyserModification 时，按当前调谐等级放大增益与耗材需求。
    /// </summary>
    [HarmonyPatch(typeof(GeoTuner.Instance), "RefreshModification")]
    internal static class Patch_GeoTuner_Instance_RefreshModification
    {
        private static void Postfix(GeoTuner.Instance __instance)
        {
            if (__instance == null || __instance.gameObject == null)
            {
                return;
            }

            AdjustableGeoTuner adj = __instance.gameObject.GetComponent<AdjustableGeoTuner>();
            if (adj != null)
            {
                adj.SyncGeyserModification(__instance);
                adj.SyncStorageRequirements(__instance);
            }
        }
    }

    /// <summary>
    /// 3. 拦截状态机的 RefreshStorageRequirements，保持耗材容量与当前调谐等级同步。
    /// </summary>
    [HarmonyPatch(typeof(GeoTuner), "RefreshStorageRequirements")]
    internal static class Patch_GeoTuner_RefreshStorageRequirements
    {
        private static void Postfix(GeoTuner.Instance smi)
        {
            if (smi == null || smi.gameObject == null)
            {
                return;
            }

            AdjustableGeoTuner adj = smi.gameObject.GetComponent<AdjustableGeoTuner>();
            adj?.SyncStorageRequirements(smi);
        }
    }

    /// <summary>
    /// 4. 选择目标喷孔时检查剩余可调谐等级：
    ///    - 若其他调谐仪已占满 5 级，则禁止继续指向该喷孔；
    ///    - 若其他调谐仪已占用部分等级（如 3 级），则自动将本机等级裁剪为剩余上限（2 级），确保总和不超过 5 级。
    /// </summary>
    [HarmonyPatch(typeof(GeoTuner.Instance), nameof(GeoTuner.Instance.AssignFutureGeyser))]
    internal static class Patch_GeoTuner_Instance_AssignFutureGeyser
    {
        private static bool Prefix(GeoTuner.Instance __instance, Geyser newFutureGeyser)
        {
            if (__instance == null || newFutureGeyser == null)
            {
                return true;
            }

            if (newFutureGeyser == __instance.GetFutureGeyser() || newFutureGeyser == __instance.GetAssignedGeyser())
            {
                return true;
            }

            int otherLevels = AdjustableGeoTuner.GetOtherTunersTotalLevel(newFutureGeyser, __instance, includeFuture: true);
            if (otherLevels >= GeoTunerConfig.MAX_GEOTUNED)
            {
                return false;
            }

            return true;
        }

        private static void Postfix(GeoTuner.Instance __instance, Geyser newFutureGeyser)
        {
            if (__instance == null || newFutureGeyser == null || __instance.gameObject == null)
            {
                return;
            }

            AdjustableGeoTuner adj = __instance.gameObject.GetComponent<AdjustableGeoTuner>();
            adj?.ClampToTargetGeyser(newFutureGeyser);
        }
    }

    /// <summary>
    /// 5. 让喷孔自身的调谐计数方法按“调谐等级总和”统计，而非按建筑台数统计，
    ///    使喷孔状态栏正确显示“(5/5)”及满级指示灯，并阻止超出上限。
    /// </summary>
    [HarmonyPatch(typeof(Geyser), nameof(Geyser.GetAmountOfGeotunersPointingThisGeyser))]
    internal static class Patch_Geyser_GetAmountOfGeotunersPointingThisGeyser
    {
        private static void Postfix(Geyser __instance, ref int __result)
        {
            if (__instance == null)
            {
                return;
            }

            __result = AdjustableGeoTuner.GetOtherTunersTotalLevel(__instance, excludeSmi: null, includeFuture: false);
        }
    }

    [HarmonyPatch(typeof(Geyser), nameof(Geyser.GetAmountOfGeotunersPointingOrWillPointAtThisGeyser))]
    internal static class Patch_Geyser_GetAmountOfGeotunersPointingOrWillPointAtThisGeyser
    {
        private static void Postfix(Geyser __instance, ref int __result)
        {
            if (__instance == null)
            {
                return;
            }

            __result = AdjustableGeoTuner.GetOtherTunersTotalLevel(__instance, excludeSmi: null, includeFuture: true);
        }
    }

    [HarmonyPatch(typeof(Geyser), nameof(Geyser.GetAmountOfGeotunersAffectingThisGeyser))]
    internal static class Patch_Geyser_GetAmountOfGeotunersAffectingThisGeyser
    {
        private static void Postfix(Geyser __instance, ref int __result)
        {
            if (__instance == null || __instance.modifications == null || __instance.modifications.Count == 0)
            {
                return;
            }

            int worldId = __instance.GetMyWorldId();
            List<GeoTuner.Instance> tuners = Components.GeoTuners.GetItems(worldId);
            if (tuners == null || tuners.Count == 0)
            {
                return;
            }

            int activeLevels = 0;
            for (int i = 0; i < __instance.modifications.Count; i++)
            {
                string originId = __instance.modifications[i].originID;
                if (string.IsNullOrEmpty(originId) || !originId.Contains("GeoTuner"))
                {
                    continue;
                }

                GeoTuner.Instance matched = null;
                for (int j = 0; j < tuners.Count; j++)
                {
                    if (tuners[j] != null && tuners[j].originID == originId)
                    {
                        matched = tuners[j];
                        break;
                    }
                }

                activeLevels += matched != null ? AdjustableGeoTuner.GetTunerLevel(matched) : 1;
            }

            __result = activeLevels;
        }
    }

    /// <summary>
    /// 6. 同步地质调谐仪侧边栏（GeoTunerSideScreen）每行喷孔右侧的数字角标为“总调谐等级”，而非机器台数。
    /// </summary>
    [HarmonyPatch(typeof(GeoTunerSideScreen), "SetRow")]
    internal static class Patch_GeoTunerSideScreen_SetRow
    {
        private static void Postfix(
            GeoTunerSideScreen __instance,
            Geyser geyser,
            Dictionary<Geyser, GameObject> ___rows,
            GeoTuner.Instance ___targetGeotuner)
        {
            if (__instance == null || geyser == null || ___rows == null || ___targetGeotuner == null)
            {
                return;
            }

            if (!___rows.TryGetValue(geyser, out GameObject rowGo) || rowGo == null)
            {
                return;
            }

            int worldId = ___targetGeotuner.GetMyWorldId();
            List<GeoTuner.Instance> tuners = Components.GeoTuners.GetItems(worldId);
            int futureLevelSum = 0;
            if (tuners != null)
            {
                for (int i = 0; i < tuners.Count; i++)
                {
                    GeoTuner.Instance item = tuners[i];
                    if (item != null && item.GetFutureGeyser() == geyser)
                    {
                        futureLevelSum += AdjustableGeoTuner.GetTunerLevel(item);
                    }
                }
            }

            HierarchyReferences refs = rowGo.GetComponent<HierarchyReferences>();
            if (refs != null)
            {
                TMP_Text amountText = refs.GetReference<TMP_Text>("amount");
                if (amountText != null)
                {
                    amountText.SetText(futureLevelSum.ToString());
                    if (amountText.transform.parent != null)
                    {
                        amountText.transform.parent.gameObject.SetActive(futureLevelSum > 0);
                    }
                }
            }
        }
    }
}
