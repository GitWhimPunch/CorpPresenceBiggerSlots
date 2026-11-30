using System;

namespace CorpPresenceBiggerSlots
{
    /// <summary>
    /// 模组配置：各机器“每级新增行数”。
    /// 默认值等于公司拓展原版数值，因此不改配置时行为与原版完全一致。
    ///
    /// 用不带范围的 int 条目（面板里是数字输入框）：可直接键入数字。
    /// 允许范围是 [该机器的原版值, 6]，越界值在读取时夹紧，并在应用时写回夹紧后的值。
    /// </summary>
    internal static class Settings
    {
        private const string Section = "容量升级";
        private const int MaxRows = 6;

        private static ConfigEntry<int> grinder;
        private static ConfigEntry<int> forge;
        private static ConfigEntry<int> canning;
        private static ConfigEntry<int> sealer;
        private static ConfigEntry<int> perfume;
        private static ConfigEntry<int> other;

        internal static int GrinderRows => Read(grinder, 1);
        internal static int ForgeRows => Read(forge, 2);
        internal static int CanningRows => Read(canning, 2);
        internal static int SealerRows => Read(sealer, 2);
        internal static int PerfumeRows => Read(perfume, 2);
        internal static int OtherRows => Read(other, 2);

        internal static void Define(ModManifest manifest)
        {
            ModConfig config = ModHelper.GetConfig(manifest.ID);

            grinder = Bind(config.Define("grinder_rows", 1, Section, () => "绞肉机：每级新增行数",
                tooltip: () => "直接输入数字。可填 1–6，原版 1。调小前请先清空机器里的物品。"), 1);

            forge = Bind(config.Define("forge_rows", 2, Section, () => "精锻熔炉：每级新增行数",
                tooltip: () => "直接输入数字。可填 2–6，原版 2。调小前请先清空机器里的物品。"), 2);

            canning = Bind(config.Define("canning_rows", 2, Section, () => "罐装机：每级新增行数",
                tooltip: () => "直接输入数字。可填 2–6，原版 2。管肉糜、果糊和成品三个格子。"), 2);

            sealer = Bind(config.Define("sealer_rows", 2, Section, () => "封装机：每级新增行数",
                tooltip: () => "直接输入数字。可填 2–6，原版 2。管原料格和成品格。"), 2);

            perfume = Bind(config.Define("perfume_rows", 2, Section, () => "香水机器：每级新增行数",
                tooltip: () => "直接输入数字。可填 2–6，原版 2。基底油提取器、费洛蒙提取器、香水合成机、自动采血机共用。"), 2);

            other = Bind(config.Define("other_rows", 2, Section, () => "其他机器：每级新增行数",
                tooltip: () => "直接输入数字。可填 2–6，原版 2。以上未列出的可扩容机器（如原版 rolling_machine、packaging_machine）。"), 2);
        }

        /// <summary>把越界值夹回 [min, 6]，玩家按“应用”时立即写回。</summary>
        private static ConfigEntry<int> Bind(ConfigEntry<int> entry, int min)
        {
            entry.OnChanged += value =>
            {
                int clamped = Clamp(value, min);
                if (clamped != value) entry.Set(clamped);
            };
            return entry;
        }

        private static int Read(ConfigEntry<int> entry, int min)
        {
            if (entry == null) return min;
            try
            {
                return Clamp(entry.Value, min);
            }
            catch
            {
                return min;
            }
        }

        private static int Clamp(int value, int min)
        {
            if (value < min) return min;
            return value > MaxRows ? MaxRows : value;
        }
    }
}
