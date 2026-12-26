# Changelog

## 0.10.0 (2026-12-26)

Experimental, for ASTAROT 0.10.0.

- Fixed the automatic placement on avatars whose root object is scaled. The badges above the head were too low on a scaled-down avatar and too high on a scaled-up one, and the size of the badges was off in every place.

## 0.8.0 (2026-12-06)

The first version, experimental, for ASTAROT 0.8.0.

- Badges for ASTAROT's state, from the avatar parameters ASTAROT sends by default: translating (`ASTAROT/Translating`), text to speech speaking (`ASTAROT/Speaking`) and the voice changer (`ASTAROT/RVC`).
- An ASTAROT submenu in the avatar's menu: show or hide the badges, and put them above the head, on the chest or on the left wrist.
- Installed with Modular Avatar: the prefab goes on the avatar, and the parameters, the menu and the FX layers are added when the avatar is built. The badges are fitted to the avatar's size and bones at build time.
