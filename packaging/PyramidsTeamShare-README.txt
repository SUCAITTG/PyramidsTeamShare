Pyramids Team Share v1.1.0
==========================

Game: How They Built the Pyramids (Steam AppID 5458210), version 0.43.0


WHAT IT DOES
------------
The Brick Bazaar's five PERSONAL upgrades - Hand Fan, Clay Bucket, Long Arms,
Gym Gear and Extra Hands - become team-wide: once anyone on the crew owns a
level, everybody has it.

Gym training levels (Speed and Strength) are shared the same way: the crew is
kept at whoever trained the highest. Set ShareTraining to false in the config
to keep training personal.

  * Only the HOST needs this mod. Friends need to install nothing.
  * Players who join later are brought up to the crew's current levels.
  * Nobody can re-buy cheaply: the whole crew is kept in sync, so a purchase
    always costs the next level up.


INSTALL
-------
1. Quit the game completely.
2. Extract everything in this archive into the game's root folder, letting it
   overwrite existing files. The root folder is usually:
       ...\steamapps\common\How They Built the Pyramids\
   When done you should see winhttp.dll and a BepInEx folder next to Pyramid.exe.
3. Start the game. The mod is active as soon as you are in a world.

If you already use BepInEx (you have other mods), just copy:
       BepInEx\plugins\PyramidsTeamShare.dll


MULTIPLAYER
-----------
  * The host must have the mod. Clients may or may not - either way works.
  * Host and clients must run the same game build. That is the game's own
    version check, unrelated to this mod.
  * A client buying an upgrade also syncs back to the host - it works both ways.


CONFIG
------
Generated on first run:
       BepInEx\config\com.dsh.pyramids.teamshare.cfg

  General.Enabled              master switch; false = untouched vanilla behaviour
  General.SyncIntervalSeconds  host reconcile interval in seconds (default 0.5)
  General.Verbose              log every sync

The Debug section exists only for running two local copies while testing.
Leave it off - it is off by default.


LOG
---
If something goes wrong, include this file in your report:
       BepInEx\LogOutput.log


UNINSTALL
---------
Delete BepInEx\plugins\PyramidsTeamShare.dll. Saves are not affected.
To remove BepInEx as well, delete winhttp.dll, doorstop_config.ini,
.doorstop_version, changelog.txt and the BepInEx folder.


KNOWN COSMETIC ISSUE
--------------------
The Bazaar still prints "PERSONAL UPGRADE - ONLY YOU" under the personal cards.
The behaviour really is team-wide now; that string lives in the game's
localisation assets and was left untouched on purpose.
