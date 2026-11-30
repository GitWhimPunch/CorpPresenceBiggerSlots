using System;
using System.Text.RegularExpressions;

namespace CorpPresenceBiggerSlots
{
    /// <summary>
    /// 改写“容量升级成功”的提示文案。
    ///
    /// 公司拓展那句提示读的是它内部的原始行数（Rigs.RowsPerLevel），不会跟着本模组的配置变。
    /// 做法：先拦下这条 Notify（按文案特征识别），等 Apply 结束、确认真的升级后，
    /// 把文案里的数字换成当前配置值再发出去。中英文各一套正则，不依赖具体语言。
    /// </summary>
    internal static class UpgradeNotice
    {
        private const string ZhMarker = "可扩容的仓储格各多";
        private const string EnMarker = "more row(s) in each expandable storage grid";

        private static readonly Regex ZhRows = new Regex(@"各多\s*\d+\s*行", RegexOptions.Compiled);
        private static readonly Regex EnRows = new Regex(@"\d+ more row\(s\)", RegexOptions.Compiled);

        private static string pending;
        private static bool writing;

        /// <summary>挂到 StoreUIManager.Notify(string, string) 的前缀上；返回 false 表示吞掉这条。</summary>
        /// <remarks>用 __0/__1 按位置绑定，不依赖游戏内部的参数名。</remarks>
        public static bool NotifyPrefix(string __0, string __1)
        {
            if (writing) return true;
            string text = __0;
            if (string.IsNullOrEmpty(text)) return true;
            if (text.IndexOf(ZhMarker, StringComparison.Ordinal) < 0 &&
                text.IndexOf(EnMarker, StringComparison.Ordinal) < 0)
            {
                return true;
            }

            pending = text;
            return false;
        }

        /// <summary>挂到 MachineUpgrade.Apply 的前缀上，记下升级前的等级。</summary>
        public static void ApplyPrefix(GameItem machine, out int __state)
        {
            pending = null;
            __state = SlotPatches.LevelOf(machine);
        }

        /// <summary>挂到 MachineUpgrade.Apply 的后缀上；确认升级后重发改写过的文案。</summary>
        public static void ApplyPostfix(GameItem machine, string kind, int __state)
        {
            try
            {
                if (kind != "metal_ingot")
                {
                    pending = null;
                    return;
                }
                if (SlotPatches.LevelOf(machine) <= __state) return;

                string text = pending;
                pending = null;
                if (text == null) return;

                int rows = SlotPatches.RowsFor(machine);
                string rewritten = rows < 0 ? text : Rewrite(text, rows);
                if (rewritten == null) rewritten = text;

                writing = true;
                try
                {
                    StoreUIManager.Instance?.Notify(rewritten);
                }
                finally
                {
                    writing = false;
                }
            }
            catch (Exception error)
            {
                SlotPatches.Warn("notice", "改写升级提示失败：" + error.Message);
            }
        }

        private static string Rewrite(string text, int rows)
        {
            if (ZhRows.IsMatch(text)) return ZhRows.Replace(text, "各多 " + rows + " 行");
            if (EnRows.IsMatch(text)) return EnRows.Replace(text, rows + " more row(s)");
            return null;
        }
    }
}
