# Pyramids Team Share

A [BepInEx 5](https://github.com/BepInEx/BepInEx) mod for **How They Built the Pyramids**
([Steam AppID 5458210](https://store.steampowered.com/app/5458210/)) that makes the Brick
Bazaar's five *personal* upgrades work for the **whole crew**.

---

## The problem

The Bazaar sells two kinds of upgrades:

| Kind | Paid from | Effect |
|---|---|---|
| Team upgrade | shared team wallet | everyone |
| **Personal upgrade** | shared team wallet | **only the buyer** |

That last row is the odd one. The crew's shared wallet pays for *Long Arms IV*, but only one
player gets the longer reach. On a four-person crew you end up buying the same ladder five
times over, or just accepting that one person carries everything.

## What this mod does

It makes personal upgrades behave like team upgrades:

- **Hand Fan** (莎草扇)
- **Clay Bucket** (黏土桶)
- **Long Arms** (长臂)
- **Gym Gear** (健身器材)
- **Extra Hands** (多手)

Once anyone on the crew owns a level, **everybody** has it. It syncs in both directions and
covers players who join later.

```
before:  A buys Long Arms IV  ->  only A can reach further
after:   A buys Long Arms IV  ->  the whole crew reaches further
```

It does **not** make upgrades free, and it does **not** let anyone buy cheaply: the crew is
kept at a single level, so the next purchase always costs the next level up.

## Install

### Option A — the ready-made package (easiest)

1. Quit the game.
2. Download `PyramidsTeamShare-<version>.zip` from the
   [Releases](../../releases) page.
3. Extract it into the game's root folder (where `Pyramid.exe` lives), overwriting files.
4. Start the game.

BepInEx is included in that zip, so nothing else is needed.

### Option B — plugin only

If you already run BepInEx 5 for other mods, copy just:

```
BepInEx/plugins/PyramidsTeamShare.dll
```

## Multiplayer: only the host needs it

The mod runs on the host and writes levels through the game's own `ServerSetLevel`, so the
values travel over the game's normal `SyncVar` replication — the same channel as coins and
carried bricks.

- **Host:** must have the mod.
- **Clients:** need nothing. Installing it is harmless (it does nothing as a client).
- Host and clients must run the same game build; that is the game's own version check.

Verified with two real instances (host modded, client with no mod at all): the client's own
`UpgradeLevels` received the host's values.

## Configuration

Generated on first run at `BepInEx/config/com.dsh.pyramids.teamshare.cfg`:

| Key | Default | Meaning |
|---|---|---|
| `General.Enabled` | `true` | Master switch. `false` = untouched vanilla behaviour. |
| `General.SyncIntervalSeconds` | `0.5` | How often the host reconciles the crew. |
| `General.Verbose` | `true` | Log every sync to `LogOutput.log`. |

The `Debug` section is for running two local copies while testing. Leave it alone.

## How it works

Each player owns a `Pyramid.Player.PlayerUpgrades`, a `NetworkBehaviour` holding a
`SyncVar<UpgradeLevels>` — five `byte`s, one per upgrade type. The shop writes to it with a
server-only setter:

```csharp
[Server]
public void ServerSetLevel(UpgradeType type, int level) => _levels.Value = _levels.Value.With(type, level);
```

The mod does not touch the shop, the UI, or the save format. It runs a small reconciler on
the host:

1. collect every online player's `PlayerUpgrades` (via `PlayerCarry.All`);
2. for each upgrade type, find the highest level anyone owns;
3. raise anyone below that with the game's own `ServerSetLevel`.

Nothing else. No Harmony patches are used for the feature itself, no new network messages,
no save migration. Because the write goes through the game's server setter, replication,
saving and reconnecting are all handled by the game.

The only Harmony patch in the assembly belongs to a `Debug`-only test helper that lifts the
release build's Steam-only restriction so two local copies can join over loopback. It is
never applied unless `Debug.EnableTestHooks` is set to `true`.

## Build from source

Requirements: .NET SDK 8, the game installed, BepInEx 5 in the game folder.

```powershell
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
& $dotnet build .\src\PyramidsTeamShare\PyramidsTeamShare.csproj -c Release `
    -p:GameDir="D:\Steam\steamapps\common\How They Built the Pyramids"
```

The build copies `PyramidsTeamShare.dll` into the game's `BepInEx/plugins` automatically.
`-p:GameDir` overrides the default install path baked into the project.

To rebuild the release zip:

```powershell
.\scripts\package.ps1 -GameDir "D:\Steam\steamapps\common\How They Built the Pyramids"
```

## Repository layout

| Path | What it is |
|---|---|
| `src/PyramidsTeamShare/` | The mod itself — this is what ships. |
| `scripts/build.ps1` | Build, then copy the DLL into the game's `BepInEx/plugins`. |
| `scripts/package.ps1` | Build and assemble the release zip (BepInEx included). |
| `scripts/publish-github.ps1` | Sign in, create the repository, push, and publish the release. Run it from `发布到GitHub.cmd`. |
| `packaging/` | Install notes that get copied into the release zip. |
| `tools/PyramidsProbe/` | Dev-only. Prints the local player's synced upgrade levels; used to prove a client *without* the mod still receives them. |
| `tools/PyramidsTuner/` | Dev-only. Early proof that the game's `GameTuning` asset can be edited at runtime. Not shipped. |
| `tools/dump_types.py` | Dev-only. Dumps a .NET assembly's type/member map (`pip install dnfile`). |

Nothing in `tools/` is part of the released mod.

## Compatibility

| | |
|---|---|
| Tested against | game **0.43.0**, protocol **51**, Unity 6000.4.10f1 (Mono) |
| BepInEx | 5.4.23.5 (x64) |
| OS | Windows 10/11, 64-bit |

The game updates often. If an update renames `PlayerUpgrades` or changes the level fields,
the mod will fail to load that world — the reconciler catches its own exceptions and disables
itself rather than crashing the game.

## Known issues

- The Bazaar still prints *"PERSONAL UPGRADE · ONLY YOU"* under the personal cards. The
  behaviour is team-wide now; that string lives in the game's localisation assets
  (6,542 entries) and was left untouched on purpose.
- Not tested with more than two players. The reconciler is a simple max over all players, so
  more players should behave the same, but it is unverified.

## Credits

- [BepInEx](https://github.com/BepInEx/BepInEx) — plugin loader and HarmonyX (LGPL-2.1).
  The release zip redistributes it unmodified.
- Pattez Games for the game.

## License

MIT — see [LICENSE](LICENSE).

---

## 中文说明

**作用**：把砖块集市里 5 种「个人升级」改成全队共享 —— 莎草扇 / 黏土桶 / 长臂 /
健身器材 / 多手。任何人买到某一级，全队立刻都有。

**安装**：退出游戏 → 把 Release 里的 `PyramidsTeamShare-<版本>.zip` 解压到游戏根目录
（`Pyramid.exe` 所在的文件夹）→ 启动游戏。包里已含 BepInEx，不需要额外安装。

**联机**：**只有主机需要装**，朋友什么都不用装。主机和客机游戏版本需一致（游戏自带校验）。

**配置**：`BepInEx\config\com.dsh.pyramids.teamshare.cfg`，`Enabled = false` 即恢复原版。

**卸载**：删除 `BepInEx\plugins\PyramidsTeamShare.dll`，存档不受影响。
