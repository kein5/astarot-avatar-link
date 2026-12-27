# Changelog

## 0.11.0 (2026-12-28)

Experimental. The new badges and phrases require ASTAROT 0.11.0 or later. Without a heartbeat, all badges stay hidden.

- All four badges hide automatically if the ASTAROT heartbeat stops changing for about 10 seconds. They return when the heartbeat changes again, preserving your visibility and position settings.
- A teal speech bubble shows when synthesized audio is playing, independently of the Speaking badge.
- Choose **ASTAROT → Phrases** in the Expression Menu to trigger up to 32 phrases. Edit the text in ASTAROT without uploading your avatar again.
- In Unity, right-click your avatar or one of its children in the Hierarchy and choose **ASTAROT Avatar Link → Add to Avatar** to install the prefab.

The synced parameter budget increases from 12 to 21 bits. Phrase selection stays local.

## 0.10.0 (2026-12-26)

Experimental, for ASTAROT 0.10.0.

- Fixed the automatic placement on avatars whose root object is scaled. The badges above the head were too low on a scaled-down avatar and too high on a scaled-up one, and the size of the badges was off in every place.

## 0.8.0 (2026-12-06)

The first version, experimental, for ASTAROT 0.8.0.

- Badges for ASTAROT's state, from the avatar parameters ASTAROT sends by default: translating (`ASTAROT/Translating`), text to speech speaking (`ASTAROT/Speaking`) and the voice changer (`ASTAROT/RVC`).
- An ASTAROT submenu in the avatar's menu: show or hide the badges, and put them above the head, on the chest or on the left wrist.
- Installed with Modular Avatar: the prefab goes on the avatar, and the parameters, the menu and the FX layers are added when the avatar is built. The badges are fitted to the avatar's size and bones at build time.
