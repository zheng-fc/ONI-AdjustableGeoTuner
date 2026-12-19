namespace AdjustableGeoTuner
{
    public static class GeoTunerStrings
    {
        public static class UI
        {
            public static class UISIDESCREENS
            {
                public static class ADJUSTABLE_GEOTUNER
                {
                    public const string TITLE_KEY = "STRINGS.UI.UISIDESCREENS.ADJUSTABLE_GEOTUNER.TITLE";
                    public const string TOOLTIP_KEY = "STRINGS.UI.UISIDESCREENS.ADJUSTABLE_GEOTUNER.TOOLTIP";

                    public const string TITLE = "地质调谐等级";
                    public const string UNITS = " 级";
                    public const string TOOLTIP = "设置单台地质调谐仪提供的调谐等级（1~5 级），单台即可让目标喷孔达到满级调谐。";
                    public const string TOOLTIP_FORMAT =
                        "当前单台调谐等级：<b>{0} 级</b>（等效于 {0} 台原版地质调谐仪）\n• 单次耗材倍率：<b>{1}×</b>\n• 工作耗电功率：<b>{2:F0} W</b>\n（若同一喷孔已有其他调谐仪，总等级上限自动限制为 5 级）";
                }
            }
        }

        public static void RegisterAllStrings()
        {
            Strings.Add(UI.UISIDESCREENS.ADJUSTABLE_GEOTUNER.TITLE_KEY, UI.UISIDESCREENS.ADJUSTABLE_GEOTUNER.TITLE);
            Strings.Add(UI.UISIDESCREENS.ADJUSTABLE_GEOTUNER.TOOLTIP_KEY, UI.UISIDESCREENS.ADJUSTABLE_GEOTUNER.TOOLTIP);
        }
    }
}
