# Pyramids Team Share

这是一个 [BepInEx 5](https://github.com/BepInEx/BepInEx) 插件，用于游戏
**How They Built the Pyramids**（[Steam AppID 5458210](https://store.steampowered.com/app/5458210/)）。
它把砖块集市里的五种「个人升级」改成**全队共享**。

---

## 问题在哪

砖块集市卖两类升级：

| 类型 | 付钱的钱包 | 效果范围 |
|---|---|---|
| 团队升级 | 团队共享钱包 | 所有人都能吃到 |
| **个人升级** | 团队共享钱包 | **只有买家自己** |

最后一行是不合理的：钱是团队钱包出的，但只有一个人能拿到长臂的加长距离。
四个人一起玩，等于同一条梯子要买四遍，否则就只能默认一个人多扛点。

## 这个 mod 做了什么

把个人升级改成和团队升级一样的行为：

- **莎草扇**（Hand Fan）
- **黏土桶**（Clay Bucket）
- **长臂**（Long Arms）
- **健身器材**（Gym Gear）
- **多手**（Extra Hands）

任何一个人买到某一级，**全队立刻都拥有**。双向同步，中途加入的玩家也会被补齐。

### 训练等级也共享

除了上面五种升级，健身房练出来的**速度**和**力量**等级同样按「全队最高」对齐：
队里谁练得最高，全队就是那个等级。不想共享这一项的话，把配置里的
`ShareTraining` 改成 `false` 即可，训练等级就恢复成各人独立。

```
改之前：A 买了长臂 IV  ->  只有 A 能伸得更远
改之后：A 买了长臂 IV  ->  全队都能伸得更远
```

它**不会**让升级变免费，也**不会**让人低价重买：全队等级被保持在同一个数值上，
所以下一次购买付的永远是「团队等级 + 1」的价钱。

## 安装

### 方式一：直接用打包好的压缩包（最简单）

1. 完全退出游戏。
2. 到 [Releases](../../releases) 页面下载 `PyramidsTeamShare-<版本>.zip`。
3. 解压到游戏根目录（`Pyramid.exe` 所在的那个文件夹），覆盖同名文件。
4. 启动游戏。

压缩包里已经包含 BepInEx，不需要额外安装任何东西。

### 方式二：只放插件

如果你已经在用 BepInEx（装过别的 mod），只需要复制一个文件：

```
BepInEx/plugins/PyramidsTeamShare.dll
```

## 联机：只有主机需要装

插件运行在主机上，通过游戏自带的 `ServerSetLevel` 写入等级，之后的数据传输完全交给
游戏自己的 `SyncVar` 复制机制 —— 和金币、背包内容走的是同一条路。

- **主机**：必须装。
- **客机**：什么都不用装。装了也无害（作为纯客户端时插件不会执行任何逻辑）。
- 主机和客机的游戏版本必须一致，这是游戏自带的版本校验。

已用两个真实实例验证过（主机装了 mod，客机**完全没装**）：客机本地的
`UpgradeLevels` 和训练等级都确实收到了主机写入的数值，正反两个方向都测过。

## 配置

首次运行后自动生成在 `BepInEx/config/com.dsh.pyramids.teamshare.cfg`：

| 配置项 | 默认值 | 含义 |
|---|---|---|
| `General.Enabled` | `true` | 总开关。改成 `false` 就完全是原版行为。 |
| `General.SyncIntervalSeconds` | `0.5` | 主机多久对账一次（秒）。 |
| `General.Verbose` | `true` | 是否把每次同步写进 `LogOutput.log`。 |
| `General.ShareTraining` | `true` | 是否共享速度 / 力量训练等级。`false` = 训练等级各人独立。 |

`Debug` 段是给「同一台机器开两份游戏」做测试用的，正常游玩请保持默认关闭。

## 工作原理

每位玩家身上有一个 `Pyramid.Player.PlayerUpgrades`，是个 `NetworkBehaviour`，
内部持有一个 `SyncVar<UpgradeLevels>` —— 五个 `byte`，对应五种升级。商店通过一个
仅服务端可用的 setter 写入：

```csharp
[Server]
public void ServerSetLevel(UpgradeType type, int level) => _levels.Value = _levels.Value.With(type, level);
```

插件**不碰**商店、不碰界面、不改存档格式。它只在主机上跑一个小的对账循环：

1. 收集所有在线玩家的 `PlayerUpgrades`（通过 `PlayerCarry.All`）；
2. 对每一种升级类型，找出全队最高的等级；
3. 用游戏自己的 `ServerSetLevel` 把低于这个值的玩家抬上去。

训练等级走的是同一套思路，只是换了个数据源：玩家身上还有一个
`Pyramid.Training.PlayerStats`，它的 `SyncVar<StatsData>` 里存着速度 / 力量的
XP 与等级。游戏里等级是由总 XP 推导的，而 `ServerAddLevels` 会把 XP 一并设到该等级的
起点，所以对齐时用「补差值」的方式：

```csharp
stats.ServerAddLevels(stat, bestLevel - currentLevel);
```

就这些。功能本身**没有使用任何 Harmony 补丁**，没有新增网络消息，也没有存档迁移。
因为写入走的是游戏的服务端 setter，所以同步、存档、重连全部由游戏自己负责。

程序集里唯一的一处 Harmony 补丁属于 `Debug` 测试工具（解除正式版的 Steam-only 限制，
好让本机两份游戏能用 loopback 联机）。除非把 `Debug.EnableTestHooks` 设成 `true`，
否则这个补丁永远不会被应用。

## 从源码构建

需要：.NET SDK 8、已安装的游戏、游戏目录里已放好 BepInEx 5。

```powershell
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
& $dotnet build .\src\PyramidsTeamShare\PyramidsTeamShare.csproj -c Release `
    -p:GameDir="D:\Steam\steamapps\common\How They Built the Pyramids"
```

构建会自动把 `PyramidsTeamShare.dll` 复制进游戏的 `BepInEx/plugins`。
`-p:GameDir` 可以覆盖项目里写死的默认安装路径。

重新生成发布压缩包：

```powershell
.\scripts\package.ps1 -GameDir "D:\Steam\steamapps\common\How They Built the Pyramids"
```

## 仓库结构

| 路径 | 说明 |
|---|---|
| `src/PyramidsTeamShare/` | 插件本体，真正发布的就是这里。 |
| `scripts/build.ps1` | 构建，并把 DLL 复制进游戏的 `BepInEx/plugins`。 |
| `scripts/package.ps1` | 构建并组装发布压缩包（内含 BepInEx）。 |
| `scripts/publish-github.ps1` | 登录、建仓库、推送、发 Release。可通过 `发布到GitHub.cmd` 运行。 |
| `packaging/` | 会被复制进发布压缩包的安装说明。 |
| `tools/PyramidsProbe/` | 仅开发用。打印本地玩家的已同步等级，用来验证「没装 mod 的客机也能收到」。 |
| `tools/PyramidsTuner/` | 仅开发用。早期验证「游戏的 `GameTuning` 资产可以在运行时修改」，不随包发布。 |
| `tools/dump_types.py` | 仅开发用。导出 .NET 程序集的类型/成员清单（需 `pip install dnfile`）。 |

`tools/` 里的东西都不属于发布版本。

## 兼容性

| 项目 | 说明 |
|---|---|
| 实测游戏版本 | **0.43.0**，协议号 **51**，Unity 6000.4.10f1（Mono） |
| BepInEx | 5.4.23.5（x64） |
| 系统 | Windows 10/11，64 位 |

游戏更新很频繁。如果某次更新改了 `PlayerUpgrades` 的字段名，插件在那一局会加载失败 ——
对账循环会自己捕获异常并停用，而不会把游戏拖崩。

## 已知问题

- 集市里个人升级卡片下面那行「个人升级 · 仅限你自己」仍然是游戏原文。功能已经是全队
  共享了，但那句文案在游戏的本地化资源里（6542 条），没有改动。
- 只在两人环境下验证过。对账逻辑就是对所有玩家取最大值，人更多理论上行为一致，但未实测。

## 致谢

- [BepInEx](https://github.com/BepInEx/BepInEx) —— 插件加载器与 HarmonyX（LGPL-2.1）。
  发布压缩包原样再分发了它。
- 游戏作者 Pattez Games。

## 许可证

MIT —— 见 [LICENSE](LICENSE)。

---

## English summary

A BepInEx 5 mod for **How They Built the Pyramids** (Steam AppID 5458210). It makes the
Brick Bazaar's five personal upgrades — Hand Fan, Clay Bucket, Long Arms, Gym Gear, Extra
Hands — apply to the whole crew instead of just the buyer.

- **Only the host needs it.** Levels reach clients through the game's own `SyncVar`
  replication, so clients install nothing.
- Download the zip from [Releases](../../releases) and extract it into the game folder
  (next to `Pyramid.exe`). BepInEx is included.
- Config lives in `BepInEx/config/com.dsh.pyramids.teamshare.cfg`.
- Verified against game 0.43.0 with two real instances, including a client with no mod.

Released under the MIT license. See the sections above (in Chinese) for the full details.
