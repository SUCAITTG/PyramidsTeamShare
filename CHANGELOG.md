# Changelog

## 1.0.0 — 2026-11-30

First release.

- The Brick Bazaar's five personal upgrades (Hand Fan, Clay Bucket, Long Arms, Gym Gear,
  Extra Hands) now apply to the whole crew.
- Works in both directions: whoever buys, everyone gets it.
- Players who join later are brought up to the crew's current levels.
- Host-only: clients do not need the mod; levels arrive through the game's own `SyncVar`
  replication.
- Config: master switch, reconcile interval, verbose logging.
- Verified against game 0.43.0 (protocol 51) with two real instances, including a client
  with no mod installed.
