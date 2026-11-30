using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace CorpPresenceBiggerSlots
{
    /// <summary>
    /// 公司拓展（CorpPresence）补丁：放大会拖金属锭容量升级带来的输入/输出栏位。
    ///
    /// 目标类型是 internal 的，所以不能 typeof，改为 ModReflect 运行时查找 + 手动打补丁。
    /// 注意时机：加载器是在 Init/OnEnable 之后才把 LoadedMod 放进 ModLoader.Mods 的，
    /// 而 ModReflect 靠调用栈反查“哪个模组在调用”，所以 OnEnable 期间查不到前置模组的类型。
    /// 因此真正的安装推迟到 OnModAssetsLoaded（此时全部模组都已注册）。
    /// </summary>
    public class ModEntry : IMod
    {
        private const string TargetTypeName = "CorpPresence.MachineUpgrade";

        private ModManifest manifest;
        private ModLog log;
        private Harmony harmony;
        private bool installed;

        public void Init(ModManifest manifest)
        {
            this.manifest = manifest;
            log = new ModLog(manifest);

            try
            {
                Settings.Define(manifest);
            }
            catch (Exception error)
            {
                log.Warning("注册模组配置失败，将使用原版数值：" + error.Message);
            }
        }

        public void OnEnable()
        {
            SlotPatches.Log = log;

            ModHook.OnModAssetsLoaded += OnModAssetsLoaded;
            ModHook.OnGameLoadedInit += OnGameLoadedInit;

            // OnEnable 阶段通常还装不上（见类注释），静默试一次即可。
            TryInstall();
        }

        public void OnDisable()
        {
            ModHook.OnModAssetsLoaded -= OnModAssetsLoaded;
            ModHook.OnGameLoadedInit -= OnGameLoadedInit;

            try
            {
                harmony?.UnpatchAll(harmony.Id);
            }
            catch (Exception error)
            {
                log?.Warning("撤销补丁失败：" + error.Message);
            }
            harmony = null;
            installed = false;
        }

        private void OnModAssetsLoaded(LoadedMod mod)
        {
            if (mod?.Manifest == null || mod.Manifest.ID != manifest.ID) return;
            if (TryInstall()) return;
            log.Warning("扩容补丁未能安装：" + DescribeFailure());
        }

        private void OnGameLoadedInit()
        {
            if (TryInstall()) return;
            log.Warning("读档时仍未能安装扩容补丁：" + DescribeFailure());
        }

        private bool TryInstall()
        {
            if (installed) return true;

            Type upgrade = FindUpgradeType();
            if (upgrade == null) return false;

            var instance = new Harmony("mod." + manifest.ID);

            if (!InstallAttachResize(instance, upgrade))
            {
                try { instance.UnpatchAll(instance.Id); } catch { }
                log.Warning("扩容核心补丁未装上，已撤销。");
                return false;
            }

            bool notice = InstallNotice(instance, upgrade);
            if (!notice)
            {
                // 提示改写是可选功能，失败时退回只装核心补丁，避免重复提示。
                try { instance.UnpatchAll(instance.Id); } catch { }
                if (!InstallAttachResize(instance, upgrade))
                {
                    try { instance.UnpatchAll(instance.Id); } catch { }
                    return false;
                }
            }

            harmony = instance;
            installed = true;
            log.Log("扩容补丁已安装：" + DescribeRows() + (notice ? "；升级提示文案已同步。" : "；升级提示文案保持公司拓展原文。"));
            return true;
        }

        private bool InstallAttachResize(Harmony instance, Type upgrade)
        {
            int ok = 0;
            ok += Patch(instance, upgrade, "Attach",
                new HarmonyMethod(typeof(SlotPatches), nameof(SlotPatches.AttachPrefix)), null) ? 1 : 0;
            ok += Patch(instance, upgrade, "Resize",
                null, new HarmonyMethod(typeof(SlotPatches), nameof(SlotPatches.ResizePostfix))) ? 1 : 0;
            return ok == 2;
        }

        private bool InstallNotice(Harmony instance, Type upgrade)
        {
            try
            {
                var apply = ModReflect.Target(upgrade, "Apply");
                var notify = ModReflect.Target(typeof(StoreUIManager), "Notify");
                if (apply == null || notify == null)
                {
                    log.Warning("找不到 Apply 或 StoreUIManager.Notify，升级提示保持原版。");
                    return false;
                }

                instance.Patch(apply,
                    new HarmonyMethod(typeof(UpgradeNotice), nameof(UpgradeNotice.ApplyPrefix)),
                    new HarmonyMethod(typeof(UpgradeNotice), nameof(UpgradeNotice.ApplyPostfix)));
                instance.Patch(notify, new HarmonyMethod(typeof(UpgradeNotice), nameof(UpgradeNotice.NotifyPrefix)));
                return true;
            }
            catch (Exception error)
            {
                log.Warning("安装升级提示改写失败，提示文案保持原版：" + error.Message);
                return false;
            }
        }

        private string DescribeRows()
        {
            return "绞肉机 " + Settings.GrinderRows
                + "，精锻熔炉 " + Settings.ForgeRows
                + "，罐装机 " + Settings.CanningRows
                + "，封装机 " + Settings.SealerRows
                + "，香水机器 " + Settings.PerfumeRows
                + "，其他 " + Settings.OtherRows
                + "（每级行数）";
        }

        private Type FindUpgradeType()
        {
            foreach (string name in new[] { TargetTypeName, "MachineUpgrade" })
            {
                try
                {
                    var type = ModReflect.FindType(name);
                    if (type != null) return type;
                }
                catch
                {
                    // 换下一个候选名。
                }
            }
            return null;
        }

        private string DescribeFailure()
        {
            var parts = new List<string>();

            try
            {
                var prerequisites = manifest.Prerequisites;
                parts.Add("前置=[" + (prerequisites == null ? "<null>" : string.Join(",", prerequisites)) + "]");
            }
            catch (Exception error)
            {
                parts.Add("读前置失败:" + error.Message);
            }

            try
            {
                var full = ModReflect.FindType(TargetTypeName);
                var shortName = ModReflect.FindType("MachineUpgrade");
                parts.Add("FindType(全名)=" + (full == null ? "null" : full.FullName));
                parts.Add("FindType(短名)=" + (shortName == null ? "null" : shortName.FullName));
            }
            catch (Exception error)
            {
                parts.Add("FindType 异常: " + error.Message);
            }

            try
            {
                parts.Add("已加载模组=" + string.Join(",", ModLoader.Mods.Select(m => m.Manifest.ID)));
            }
            catch (Exception error)
            {
                parts.Add("读模组列表失败:" + error.Message);
            }

            return string.Join(" | ", parts);
        }

        private bool Patch(Harmony instance, Type type, string methodName, HarmonyMethod prefix, HarmonyMethod postfix)
        {
            try
            {
                var target = ModReflect.Target(type, methodName);
                if (target == null)
                {
                    log.Warning("找不到 MachineUpgrade." + methodName + "，对应补丁未安装。");
                    return false;
                }
                instance.Patch(target, prefix, postfix);
                return true;
            }
            catch (Exception error)
            {
                log.Warning("给 MachineUpgrade." + methodName + " 打补丁失败：" + error.Message);
                return false;
            }
        }
    }
}
