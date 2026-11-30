using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CorpPresenceBiggerSlots
{
    internal sealed class RigRecord
    {
        public GameGridInventory[] Grids;
        public int[] BaseWidths;
        public int[] BaseHeights;
        public int OriginalRows;
    }

    /// <summary>
    /// 两个补丁：
    /// 1) MachineUpgrade.Attach 之前，记下这台机器的格子数组与基准尺寸（此时机器还没有 identifier）；
    /// 2) MachineUpgrade.Resize 之后，按机器 id 用目标行数重算高度。
    /// 原版 Resize 每次都是“基准尺寸 + 等级 × 原行数”，所以这里从基准重算是幂等的，
    /// 读档、连续升级反复触发都不会越堆越高。
    /// </summary>
    internal static class SlotPatches
    {
        internal static ModLog Log;

        private const string LevelTag = "CORP_UPG_CAP_INT";

        private static readonly ConditionalWeakTable<GameItem, RigRecord> Records =
            new ConditionalWeakTable<GameItem, RigRecord>();

        private static readonly HashSet<string> ReportedIds = new HashSet<string>();
        private static readonly HashSet<string> ReportedFailures = new HashSet<string>();

        public static void AttachPrefix(GameItem machine, int rowsPerLevel, GameGridInventory[] grids)
        {
            try
            {
                if (machine == null || grids == null || grids.Length == 0) return;

                Records.GetValue(machine, _ =>
                {
                    var record = new RigRecord
                    {
                        Grids = grids,
                        OriginalRows = rowsPerLevel,
                        BaseWidths = new int[grids.Length],
                        BaseHeights = new int[grids.Length]
                    };
                    for (int i = 0; i < grids.Length; i++)
                    {
                        record.BaseWidths[i] = grids[i].inventoryShape.width;
                        record.BaseHeights[i] = grids[i].inventoryShape.height;
                    }
                    return record;
                });
            }
            catch (Exception error)
            {
                WarnOnce("attach", "记录机器基准尺寸失败：" + error.Message);
            }
        }

        public static void ResizePostfix(GameItem machine)
        {
            try
            {
                if (machine == null) return;
                if (!Records.TryGetValue(machine, out RigRecord record))
                {
                    // 机器在补丁安装之前就建好了（例如公司拓展在自身初始化阶段预建原型）。
                    if (LevelOf(machine) > 0 && ReportedIds.Add("miss:" + (machine.identifier ?? "?")))
                    {
                        WarnOnce("miss", $"机器 {machine.identifier} 已有扩容等级，但没有记录到基准尺寸，这台机器会保持原版大小。");
                    }
                    return;
                }

                string id = machine.identifier;
                int target = TargetRows(id);
                if (target <= 0 || target == record.OriginalRows) return;

                int level = LevelOf(machine);

                for (int i = 0; i < record.Grids.Length; i++)
                {
                    GameGridInventory grid = record.Grids[i];
                    if (grid == null) continue;
                    grid.SetShape(record.BaseWidths[i], record.BaseHeights[i] + level * target);
                    grid.Validate();
                }

                machine.contentWindow?.Validate();
                machine.Validate();

                if (level > 0 && ReportedIds.Add(id ?? "<null>"))
                {
                    Log?.Log($"机器 {id} 扩容按每级 {target} 行生效（当前 {level} 级）");
                }
            }
            catch (Exception error)
            {
                WarnOnce("resize", "按新行数调整机器栏位失败：" + error.Message);
            }
        }

        /// <summary>按机器 id 返回每级行数；无法判断时返回 -1（不改）。</summary>
        internal static int TargetRows(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;

            string key = id.StartsWith("corp_presence_", StringComparison.Ordinal)
                ? id.Substring("corp_presence_".Length)
                : id;

            if (key.EndsWith("forge_furnace", StringComparison.Ordinal)) return Settings.ForgeRows;
            if (key.EndsWith("meat_grinder", StringComparison.Ordinal)) return Settings.GrinderRows;
            if (key.EndsWith("canning_machine", StringComparison.Ordinal)) return Settings.CanningRows;
            if (key.EndsWith("seafood_sealer", StringComparison.Ordinal)) return Settings.SealerRows;
            if (key.IndexOf("perfume", StringComparison.OrdinalIgnoreCase) >= 0) return Settings.PerfumeRows;
            return Settings.OtherRows;
        }

        /// <summary>升级提示改写用：返回这台机器当前配置的每级行数，判断不了时 -1。</summary>
        internal static int RowsFor(GameItem machine)
        {
            try
            {
                return machine == null ? -1 : TargetRows(machine.identifier);
            }
            catch
            {
                return -1;
            }
        }

        internal static int LevelOf(GameItem machine)
        {
            try
            {
                return machine == null ? 0 : machine.GetTagReadonly(LevelTag).GetInt();
            }
            catch
            {
                return 0;
            }
        }

        internal static void Warn(string key, string message)
        {
            WarnOnce(key, message);
        }

        private static void WarnOnce(string key, string message)
        {
            if (!ReportedFailures.Add(key)) return;
            Log?.Warning(message);
        }
    }
}
