# RavenBot — Ravenfield 单人第三方 AI 人机

版本：2.2.0 ｜ 仓库：https://github.com/Faker1147/RavenBot ｜ 许可：MIT

RavenBot 是一个 Ravenfield（战地模拟器）单人模式的 BepInEx 5 插件：
它会以**真实 AI 士兵**的身份向对局中加入第三方人机，和玩家一样编入小队、
寻路、索敌、开火、阵亡与复活，而不是自瞄、透视或修改弹道的作弊插件。

> **仅限单人模式**：本插件与设置程序只适用于 Ravenfield 单人模式
> （Instant Action / 战役）。请勿用于多人联机或任何线上对局，
> 由此产生的一切后果由使用者自行承担。

---

## 下载与文件

- 在 GitHub Releases 中下载已编译的设置程序（`RavenBot-Setup.exe`，中文界面）与 `RavenBot.dll`（v2.2.0）。
- 也可以从源码自行构建（见下文“构建方法”）。

| 文件 | 说明 |
| --- | --- |
| `dist\RavenBot设置程序.exe` | 中文图形设置程序，内置插件 DLL，可安装/更新/卸载插件并启动游戏（构建产物） |
| `build\RavenBot.dll` | 插件本体（BepInEx 5，x64，HarmonyX，构建产物） |

安装后的游戏内路径：

- 插件：`Ravenfield\BepInEx\plugins\RavenBot\RavenBot.dll`
- 配置：`Ravenfield\BepInEx\config\RavenBot.ini`
- 武器/皮肤导出：`Ravenfield\BepInEx\config\RavenBotWeapons.txt`

前置条件：游戏已安装 BepInEx 5（x64）。设置程序会自动检测 Steam 库中的
Ravenfield，也可以手动选择 `ravenfield.exe` 所在目录。

---

## 使用方法

1. 双击 `dist\RavenBot设置程序.exe`。
2. 确认顶部“游戏目录”正确，状态栏显示 BepInEx 已安装。
3. 在四个标签页中调整参数（见下文）。
4. 点击底部“**保存并安装**”：
   - 写入 `BepInEx\config\RavenBot.ini`；
   - 安装/更新 `BepInEx\plugins\RavenBot\RavenBot.dll`。
5. 点击“**启动游戏**”，进入单人模式（Instant Action / 战役）。
6. 进入战斗约 0.75 秒后，第三方人机会以真实士兵身份编入小队并加入战斗。

游戏运行中修改设置并保存后，插件会在约 0.4 秒内自动热重载，无需重启游戏。
武器、皮肤和自定义名字在机器人下次生成/复活时生效；难度、反应时间、精度、
射程、速度、生命值、伤害倍率等会直接热应用到存活机器人。

### 游戏内热键

| 热键 | 默认值 | 作用 |
| --- | --- | --- |
| 启用/停用 | `F8` | 随时启用或停用第三方人机；停用时会移除已生成的机器人 |
| 重载配置 | `F9` | 立即从 `RavenBot.ini` 重新读取全部设置 |

热键可在设置程序“热键/配置/说明”页修改。左上角状态条显示插件版本、
运行状态、机器人数量与热键提示，可在该页关闭。

---

## 设置项说明

### 1. 数量与阵营

- **启用插件**：总开关（对应 `Enabled`）。
- **加入阵营**：
  - 敌人：机器人加入玩家敌对阵营；
  - 友军：机器人加入玩家阵营；
  - 双方：两个阵营各生成设定数量；
  - 仅红方（RAVEN，队伍 1）：只向红方生成；
  - 仅蓝方（EAGLE，队伍 0）：只向蓝方生成。
- **观察者模式**：玩家无阵营（`PlayerTeam = -1`）时，可选择「仅红方」「仅蓝方」或「双方」；
  「敌人 / 友军」需要玩家已加入阵营，观察者模式下不会生成。
- **每方生成数量**（1–200）：按每个启用阵营分别计算。人数越多对 CPU 与帧率影响越大，请根据电脑配置调整。
- **小队规模**（1–6）：每次生成/复活时成批加入小队的机器人数。
- **阵亡后自动续命**：开启后机器人阵亡会按延迟复活。
- **复活延迟**（0–60 秒）。
- **机器人阵亡不扣兵力票**：避免第三方人机影响单人局兵力票。
- **显示击杀提示**：是否显示机器人击杀信息。

### 2. 难度与战斗

- **AI 难度等级**：新手 / 普通 / 老兵 / 精英（对应游戏 AI 技能等级）。
- **反应时间**：锁定或切换目标后延迟开火的时间区间（秒），每个目标随机取值。
- **射击精度**（0–100%）：越高弹着点越稳定，越低瞄准漂移越明显。
- **爆头率**（0–100%）：锁定目标时瞄准头部的概率；目标坐下或乘车时不会瞄头。
- **交战/探测射程**（10–1000 米）：同时用于 AI 探测距离与强制脱离交战；
  目标超出射程约 10% 后机器人会放弃瞄准/追击。
- **移动速度倍率**（0.2–3.0）。
- **生命值**（10–2000）。
- **伤害倍率**（0.1–5.0）。
- **总是冲锋 / 忽略视野限制 / 允许冲刺**：对应游戏 AI 行为修饰项。

### 3. 武器与外观

- **武器槽位**：主武器、副武器、装备 1/2/3。
  - `随机`：使用游戏 AI 的默认武器选择；
  - `无`：该槽位不携带武器；
  - 其他：按名称精确匹配武器（可下拉选择或手动输入）。
- **自定义名字**：多个名字用逗号或分号分隔（中英文标点均可），按顺序循环
  分配给机器人；留空则使用游戏随机名字。
- **角色皮肤**：`默认（按阵营）` 或从导出列表选择/手动输入皮肤名。

武器与皮肤列表来自插件导出的 `BepInEx\config\RavenBotWeapons.txt`。
首次运行游戏后自动生成；设置程序会每 2 秒检查一次文件变化并刷新下拉框。
未找到的武器/皮肤会在 `LogOutput.log` 中给出警告并使用默认值。

### 4. 热键/配置/说明

- 修改启用/停用热键与配置重载热键；
- 显示/隐藏游戏内状态条；
- 打开配置文件夹、从文件重新读取设置；
- 查看使用说明与单人模式免责声明。

---

## 常见问题

**Q：进入游戏后没有机器人？**
1. 确认已进入单人模式的战斗中（不是主菜单/部署界面），且对局已开始。
2. 确认游戏目录状态为“RavenBot 插件: 已安装”。
3. 查看 `Ravenfield\BepInEx\LogOutput.log`，搜索 `RavenBot:`：
   - 应出现 `RavenBot v2.2.0 loaded`；
   - 应出现 `patches installed: 7/7`；
   - 对局开始后应出现 `match started` 和 `spawned squad`。
4. 若显示 `patches installed: 6/7` 或更少，请把日志中 `patch failed` 行反馈。

**Q：机器人不复活？**
确认“阵亡后自动续命”已勾选，且复活延迟不是很大；同时确认该阵营仍拥有
出生点（`TeamHasAnySpawnPoint`）。被移除/裁剪的机器人不会复活。

**Q：武器名称无效？**
武器名必须与导出列表完全一致（不区分大小写）。先运行一次游戏让插件导出
`RavenBotWeapons.txt`，再在设置程序中刷新下拉列表。

**Q：保存设置后需要重启游戏吗？**
不需要。插件每 0.4 秒检查配置文件修改时间并自动热重载；也可以按 `F9` 手动重载。

**Q：会封号吗？**
本插件只用于单人模式，不修改联网对战数据。但请勿在多人联机中使用；
由此产生的一切后果由使用者自行承担。

---

## 构建方法（无 .NET SDK）

项目使用 Windows 自带的 .NET Framework 4.x 编译器（C# 5 语法），
编译前请确保游戏目录中已安装 BepInEx 5（x64）。

在项目根目录运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

脚本会自动从 Steam 注册表、`libraryfolders.vdf` 与常见磁盘路径查找 Ravenfield。
如果没有找到，可手动指定游戏目录（包含 `ravenfield.exe` 的文件夹）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -GameDir "D:\SteamLibrary\steamapps\common\Ravenfield"
```

脚本会：

1. 引用游戏目录下的 `BepInEx.dll`、`0Harmony.dll`、Unity/Assembly-CSharp 程序集，
   编译 `src\RavenBot\RavenBot.cs` 为 `build\RavenBot.dll`；
2. 把插件 DLL 作为嵌入资源，编译 WinForms 设置程序为
   `dist\RavenBot设置程序.exe`。

构建产物（`build/`、`dist/`）已写入 `.gitignore`，不会提交到源码仓库。

---

## 实现概要

- Harmony 补丁：`Actor.IsReadyToSpawn`、`AiActorController.SetTarget`、
  `DropTarget`、`GetTargetAcquiredPosition`、`WantsToFire`、
  `Actor.Damage`、`BattleMode.ActorDied`。
- 生成流程：`ActorManager.CreateAIActor(team)` → 注册状态 → 命名/生命值 →
  `Actor.SpawnAt(...)` → 应用配置与皮肤 → 创建 `Squad` 并
  `OnSquadSpawned`，使机器人像原生 AI 一样参与小队作战。
- 配置热重载、运行时参数热应用、射程强制脱离、武器/皮肤导出、
  名字轮询、F8/F9 热键与 IMGUI 状态条。
- 观察者模式通过 `GameManager.IsSpectating()`（`PlayerTeam = -1`）识别；
  此时允许在无玩家 Actor 的情况下按绝对队伍生成（0 = 蓝方 EAGLE，1 = 红方 RAVEN）。

---

## 更新日志

### v2.2.0

- 每方可生成人数上限由 30 扩大到 **200**（设置程序、配置文件解析与插件运行时同步放宽）。
- 设置界面提示高人数可能影响 CPU 与帧率。

### v2.1.0

- 新增「仅红方（RAVEN）」「仅蓝方（EAGLE）」阵营选项。
- 支持观察者模式（玩家无阵营）生成第三方 AI 人机：可选择仅红方、仅蓝方或双方。
- 「敌人 / 友军」需要玩家已加入阵营；观察者模式下这两项不会生成机器人。

### v2.0.0

- 首个公开版本：真实 AI 第三方人机、四页中文设置程序、配置热重载与游戏内状态条。
