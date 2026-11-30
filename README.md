# 公司增强：生产机器扩容（corp_presence_bigger_slots）

给 [CorpPresence（公司增强）](https://github.com/aamobe/CorpPresence) 的“拖金属锭扩容”升级换一套更大的栏位增量，**不改**等级上限（仍是 2 级）、**不改**金属锭消耗（仍是 3 + 6 块）。

栏位增量由游戏原生模组配置控制，**默认值等于公司增强原版数值**——不改配置时行为与原版完全一致，可以当作“只提供选项、不改变平衡”的补丁。

需要公司增强已安装并启用（创意工坊物品 `3828913695`，测试版本 1.3.4）。本补丁针对游戏 `1.0.0.16` 制作，清单声明 `1.0.0`，覆盖 1.0.0 的所有修订版。

## 配置项

入口：主菜单 → 模组菜单 → 本模组的齿轮按钮。分区“容量升级”下共 6 个数字输入框，直接键入数字；每项可填“该机器的原版值”到 6：

| 配置键 | 名称 | 默认（= 原版） | 可填范围 | 影响的机器 |
|---|---|---|---|---|
| `grinder_rows` | 绞肉机 | 1 | 1–6 | `meat_grinder` |
| `forge_rows` | 精锻熔炉 | 2 | 2–6 | `forge_furnace` |
| `canning_rows` | 罐装机 | 2 | 2–6 | `canning_machine` |
| `sealer_rows` | 封装机 | 2 | 2–6 | `seafood_sealer` |
| `perfume_rows` | 香水机器 | 2 | 2–6 | `perfume_oil_extractor`、`perfume_blood_extractor`、`perfume_mixer`、`perfume_blood_collector` |
| `other_rows` | 其他机器 | 2 | 2–6 | 以上未列出的可扩容机器（如原版 `rolling_machine`、`packaging_machine`） |

- 配置保存在 `<persistentDataPath>/ModConfigs/corp_presence_bigger_slots.json`，跨存档、跨创意工坊更新保留；删除该文件即恢复默认。
- **改完按“应用”，再读档就生效，不需要重启游戏**：每次读档和每次升级都会按当前配置重新计算格子尺寸。
- 面板只在主菜单可见；已经读档在玩时改不了配置。不读档的话，只有你新升级的那台机器会按新值重算。

## 尺寸示例

原版满级（2 级）尺寸，以及把 `grinder_rows`/`forge_rows`/`other_rows` 调成 2/2/4 后：

| 机器 | 原版满级 | 2 / 2 / 4 |
|---|---|---|
| 绞肉机（原料 / 成品） | 6×6 / 6×6 | 6×8 / 6×8 |
| 罐装机（肉糜 / 果糊 / 成品） | 4×8 / 4×10 / 8×12 | 4×12 / 4×14 / 8×16 |
| 封装机（原料 / 成品） | 6×8 / 4×6 | 6×12 / 4×10 |
| 精锻熔炉（原料 / 成品） | 6×8 / 6×8 | 6×8 / 6×8（`forge_rows` 仍是 2） |
| 香水三台（输入 / 输出） | 4×8 / 6×8 | 4×12 / 6×12 |

## 工作原理

`MachineUpgrade` 是公司增强里的 `internal` 类型，编译期不能 `typeof`，所以走 `ModReflect` 运行时查找 + 手动 Harmony 补丁：

1. **`Attach` 前缀**：机器刚建好、还没拿到 `identifier` 时，记下它挂载的格子数组和基准宽高。
2. **`Resize` 后缀**：`identifier` 此时已就绪，按机器 id 取当前配置的“每级行数”，用 `基准尺寸 + 等级 × 行数` 重设格子，再 `Validate()`。原版 `Resize` 每次都从基准重算，所以这里也是幂等的，读档/连续升级不会越堆越高。
3. **`Apply` 前缀/后缀 + `StoreUIManager.Notify` 前缀**（可选）：公司增强的升级提示读的是它内部的原始行数，这里把这条提示拦下，确认升级后把数字换成当前配置值再发出。中文、英文各一套匹配规则。

补丁安装时机：加载器是在 `Init`/`OnEnable` **之后**才把 `LoadedMod` 登记进 `ModLoader.Mods`，而 `ModReflect` 靠调用栈反查调用者，所以安装推迟到 `OnModAssetsLoaded`（所有模组都已注册），并保留 `OnGameLoadedInit` 兜底。

不需要声明任何能力（`<Capabilities />` 为空）：只用到了 `ModReflect`、读取 `ModLoader.Mods`、以及对游戏自身方法（`StoreUIManager.Notify`）打补丁。

## 构建

把整个 `CorpPresenceBiggerSlots` 文件夹放到游戏目录下的 `Modding/`，使 `..\..\Probably Stolen_Data\Managed` 指向游戏程序集，然后：

```bash
dotnet build -c Release
```

游戏装在别处时，用参数指定程序集目录：

```bash
dotnet build -c Release -p:GameManagedDir="D:\SteamLibrary\steamapps\common\Probably Stolen\Probably Stolen_Data\Managed"
```

产物：`bin/Release/netstandard2.1/CorpPresenceBiggerSlots.dll`

## 安装与启用

```
Probably Stolen/
└── Mods/
    └── CorpPresenceBiggerSlots/
        ├── manifest.xml
        └── CorpPresenceBiggerSlots.dll
```

先启用公司增强，再启用本补丁（清单里已把 `CorpPresence` 写成前置），然后重启游戏。重新编译后若提示“审核并启用”，在该模组详情面板打开一次开发者模式即可免重复审核。

## 验证

- 日志应出现：`[公司增强：更大栏位]: 扩容补丁已安装：绞肉机 1，精锻熔炉 2，罐装机 2，封装机 2，香水机器 2，其他 2（每级行数）；升级提示文案已同步。`
- 配置面板里应只有“容量升级”下的 6 个数字输入框，没有开发者/调试条目。
- 把“罐装机”调成 4 → 应用 → 读档 → 升到 2 级：成品格应为 8×16（原 8×12），升级提示里的行数也应显示 4。
- 把“绞肉机”调成 2 → 应用 → 读档 → 升到 2 级：原料/成品应为 6×8（原 6×6）。
- 发布前在控制台跑 `mod-scan corp_presence_bigger_slots`，确认 `declared` 与 `detected` 均为空。

## 已知限制

1. **调小是破坏性的**：行数调小后 `Validate()` 会让超出的格子消失，里面的物品去向由游戏决定。请在调小前清空机器。
2. **窗口会变高**：罐装机成品格 8×16 时机器窗口明显更高，请确认没有超出屏幕；建议数值不要超过 4。
3. **已摆出的机器**：在下次读档（或升级那台机器）时才按新配置重算。
4. **版本耦合**：依赖 `MachineUpgrade` 的 `Attach`/`Resize`/`Apply` 内部签名。公司增强更新内部实现后，日志会提示“扩容核心补丁未装上”或“升级提示文案保持公司增强原文”，需要同步更新本补丁。
5. **提示文案改写是尽力而为**：公司增强若改动提示措辞，改写会失效，但格子尺寸不受影响。

## 许可证

本项目（`CorpPresenceBiggerSlots` 的源码、`manifest.xml`、编译产物 `CorpPresenceBiggerSlots.dll` 与 `preview.png`）以 **[CC BY-NC 4.0（署名—非商业性使用 4.0 国际）](https://creativecommons.org/licenses/by-nc/4.0/)** 许可协议发布。

- **署名**：转载、修改、再分发时请保留作者 `GitWhimPunch` 的署名及本项目链接。
- **非商业性使用**：不得用于商业目的，包括付费整合包、付费下载、带广告的转载站、付费委托定制等。
- **完整条款**：见仓库根目录 [LICENSE](LICENSE)，打包目录内为 `LICENSE.txt`。

Copyright (c) 2026 GitWhimPunch

---

# CorpPresence: Production Slot Expansion (corp_presence_bigger_slots)

Gives [CorpPresence](https://github.com/aamobe/CorpPresence)'s “drag metal ingots to expand” upgrade larger slot increments. It does **not** change the level cap (still 2 levels) or the ingot cost (still 3 + 6 ingots).

The increments are driven by the game's native mod configuration, and **the defaults equal CorpPresence's original values** — with the defaults, behaviour is identical to vanilla, so the mod is effectively “options only, no balance change”.

Requires CorpPresence installed and enabled (Workshop item `3828913695`, tested with 1.3.4). Built against game `1.0.0.16`; the manifest declares `1.0.0`, which covers every 1.0.0 revision.

## Settings

Open: main menu → Mods menu → the gear button of this mod. The “容量升级” (capacity upgrades) section holds six numeric input fields; each accepts the machine's vanilla value up to 6:

| Key | Name | Default (= vanilla) | Range | Affected machines |
|---|---|---|---|---|
| `grinder_rows` | Meat Grinder | 1 | 1–6 | `meat_grinder` |
| `forge_rows` | Precision Forge | 2 | 2–6 | `forge_furnace` |
| `canning_rows` | Canning Machine | 2 | 2–6 | `canning_machine` |
| `sealer_rows` | Sealer | 2 | 2–6 | `seafood_sealer` |
| `perfume_rows` | Perfume machines | 2 | 2–6 | `perfume_oil_extractor`, `perfume_blood_extractor`, `perfume_mixer`, `perfume_blood_collector` |
| `other_rows` | Other machines | 2 | 2–6 | Any other expandable machine (e.g. vanilla `rolling_machine`, `packaging_machine`) |

- Values live in `<persistentDataPath>/ModConfigs/corp_presence_bigger_slots.json`, survive saves and Workshop updates; delete the file to reset.
- **Press Apply, then load a save — no game restart needed**: every load and every upgrade recomputes slot sizes from the current values.
- The panel is only reachable from the main menu, so you cannot change it while a save is running. Without reloading, only the machine you upgrade next is recomputed.

## Size examples

Vanilla max level (2), and after setting `grinder_rows` / `forge_rows` / `other_rows` to 2 / 2 / 4:

| Machine | Vanilla max | 2 / 2 / 4 |
|---|---|---|
| Meat Grinder (input / output) | 6×6 / 6×6 | 6×8 / 6×8 |
| Canning Machine (mince / paste / output) | 4×8 / 4×10 / 8×12 | 4×12 / 4×14 / 8×16 |
| Sealer (input / output) | 6×8 / 4×6 | 6×12 / 4×10 |
| Precision Forge (input / output) | 6×8 / 6×8 | 6×8 / 6×8 (`forge_rows` stays 2) |
| Perfume machines (input / output) | 4×8 / 6×8 | 4×12 / 6×12 |

## How it works

`MachineUpgrade` is an `internal` type inside CorpPresence, so it cannot be referenced with `typeof` at compile time. The mod uses `ModReflect` at runtime plus manual Harmony patches:

1. **`Attach` prefix**: records each machine's grid array and base dimensions while it is created (its `identifier` is not assigned yet at that point).
2. **`Resize` postfix**: the identifier is available now, so it looks up the configured rows-per-level for that machine and sets `base + level × rows`, then calls `Validate()`. CorpPresence's `Resize` always recomputes from the base, so this is idempotent — reloading or upgrading repeatedly never stacks extra rows.
3. **`Apply` prefix/postfix + `StoreUIManager.Notify` prefix** (optional): CorpPresence's upgrade message reads its internal original row count. The mod intercepts that message, confirms the upgrade actually happened, rewrites the number to the configured value and shows it. Matching rules exist for Chinese and English.

Patch timing: the loader only registers a `LoadedMod` in `ModLoader.Mods` **after** `Init`/`OnEnable`, while `ModReflect` identifies the caller from the call stack. Installation is therefore deferred to `OnModAssetsLoaded` (all mods registered), with `OnGameLoadedInit` as a fallback.

No capabilities are declared (`<Capabilities />` is empty): the mod only uses `ModReflect`, reads `ModLoader.Mods`, and patches a game method (`StoreUIManager.Notify`).

## Build

Put the whole `CorpPresenceBiggerSlots` folder under the game's `Modding/` so that `..\..\Probably Stolen_Data\Managed` points at the game assemblies, then:

```bash
dotnet build -c Release
```

If the game lives elsewhere, point at its managed folder:

```bash
dotnet build -c Release -p:GameManagedDir="D:\SteamLibrary\steamapps\common\Probably Stolen\Probably Stolen_Data\Managed"
```

Output: `bin/Release/netstandard2.1/CorpPresenceBiggerSlots.dll`

## Install and enable

```
Probably Stolen/
└── Mods/
    └── CorpPresenceBiggerSlots/
        ├── manifest.xml
        └── CorpPresenceBiggerSlots.dll
```

Enable CorpPresence first, then this mod (the manifest lists `CorpPresence` as a prerequisite), then restart the game. After recompiling, if the mod is shown as needing review, open the mod's developer mode once to avoid re-approving every build.

## Verification

- The log should show: `[公司增强：更大栏位]: 扩容补丁已安装：绞肉机 1，精锻熔炉 2，罐装机 2，封装机 2，香水机器 2，其他 2（每级行数）；升级提示文案已同步。`
- The settings panel should contain exactly the six numeric input fields under “容量升级”, with no developer/debug entries.
- Set Canning Machine to 4 → Apply → load the save → upgrade to level 2: the output grid should be 8×16 (vanilla 8×12), and the upgrade message should report 4 rows.
- Set Meat Grinder to 2 → Apply → load the save → upgrade to level 2: input/output should be 6×8 (vanilla 6×6).
- Before publishing, run `mod-scan corp_presence_bigger_slots` in the console and check that both `declared` and `detected` are empty.

## Known limitations

1. **Shrinking is destructive**: lowering the rows makes `Validate()` drop the extra slots, and the game decides what happens to items inside. Empty the machine before lowering values.
2. **Taller windows**: at 8×16 the Canning Machine window is noticeably taller; make sure it fits on screen, and keep the values at 4 or below.
3. **Machines already placed**: they adopt the new values on the next load (or when that machine is upgraded).
4. **Version coupling**: relies on the internal signatures of `MachineUpgrade.Attach`, `Resize` and `Apply`. If CorpPresence changes them, the log reports “扩容核心补丁未装上” or that the upgrade message stayed vanilla, and this mod needs an update.
5. **Message rewriting is best-effort**: if CorpPresence rewords its upgrade message, the rewrite stops working, but slot sizes are unaffected.

## License

This project — the `CorpPresenceBiggerSlots` source code, `manifest.xml`, the compiled `CorpPresenceBiggerSlots.dll` and `preview.png` — is licensed under **[CC BY-NC 4.0 (Attribution-NonCommercial 4.0 International)](https://creativecommons.org/licenses/by-nc/4.0/)**.

- **Attribution**: keep the author credit `GitWhimPunch` and a link back to this project when you share, modify or redistribute it.
- **NonCommercial**: you may not use it for commercial purposes, including paid mod packs, paywalled downloads, ad-supported mirrors or paid commissions.
- **Full terms**: see [LICENSE](LICENSE) in the repository root, or `LICENSE.txt` inside the packaged folder.

Copyright (c) 2026 GitWhimPunch
