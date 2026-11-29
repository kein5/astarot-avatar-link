# ASTAROT Avatar Link

[日本語](#astarot-avatar-link日本語)

ASTAROT Avatar Link shows the state of [ASTAROT](https://github.com/kein5/astarot) as badges on your VRChat avatar: whether ASTAROT is translating, whether text to speech is speaking, and whether the voice changer is on. ASTAROT sends the state as avatar parameters over OSC, and the badges follow them, for you and for the people around you.

It is an experimental feature of ASTAROT 0.8.0, and so is this gimmick. Its code name is Hicpacth, and its package is `io.github.kein5.astarot-avatar-link`.

## What it shows

| Badge | Shown while | Parameter (from ASTAROT) |
| --- | --- | --- |
| Blue, "文A" | ASTAROT's translation is on | `ASTAROT/Translating` |
| Orange, a speaker, pulsing | text to speech is being heard | `ASTAROT/Speaking` |
| Purple, a mask over a wave | the voice changer (RVC) is running | `ASTAROT/RVC` |

![The three badges above the head, from the front, side and behind, on the chest, on the left wrist, and with VRChat's fallback shader](Art/preview.png)

*All three badges on, on a test avatar, as `Dev/build-and-check.sh` renders them in Unity.*

The badges sit in a row that always faces the person looking at it, in a fixed order, so a badge's place also tells which one it is. The parameters are synced, so everyone sees the same badges. You see them in a mirror, or on your own wrist if you put them there.

Your avatar's menu gets an **ASTAROT** submenu:

- **Show badges**: shows or hides the whole row. On at first.
- **Badge position**: **Above head** (at first), **Chest** or **Left wrist**.

Both are saved with the avatar.

## What you need

- A PC avatar for VRChat, set up with Unity 2022.3.22f1 and the VRChat Avatars SDK 3.10.6 or later. Android and iOS avatars are not supported for now.
- [Modular Avatar](https://modular-avatar.nadena.dev/) 1.18.7 or later (VCC adds it with this package).
- ASTAROT 0.8.0 or later, on the PC that runs VRChat.
- 12 bits of your avatar's synced parameters (three bools from ASTAROT, one bool and one int for the menu).

## Install

1. Add the listing to VRChat Creator Companion (VCC) or ALCOM: open <https://kein5.github.io/astarot-avatar-link/> and press "Add to VCC", or add `https://kein5.github.io/astarot-avatar-link/index.json` under Settings → Packages → Add Repository. The listing exists from the first release.
2. In your avatar's project, add **ASTAROT Avatar Link**. VCC adds Modular Avatar with it if the project does not have it.
3. In the Project window, open `Packages/ASTAROT Avatar Link/Runtime` and drag **ASTAROT Avatar Link.prefab** onto your avatar, so that it is a child of the avatar's root object.
4. Upload the avatar as usual.

Nothing in your avatar's own files changes. When the avatar is built, Modular Avatar adds the parameters, the menu and the animator layers, and moves the anchors onto the bones.

### Where the badges go

On the prefab's root, the **ASTAROT Avatar Link Badges** component has two settings:

- **Place automatically** (on at first): when the avatar is built, the badges are placed from its bones and its view position (above the head, in front of the upper chest, above the left wrist) and sized to its height.
- **Size**: a factor on that size.

To place them by hand, turn off **Place automatically** and move the objects under `Anchors` (`Above head anchor`, `Chest anchor`, `Left wrist anchor`) to where the middle of the row should be, with the avatar in its usual pose. Each anchor follows its bone (the head, the chest and the left lower arm).

## ASTAROT's settings

1. In ASTAROT 0.8.0 or later, open Settings → **Experimental** and turn on **Link with your avatar's parameters**. It is off at first.
2. Keep **Send the app's state** on. The prefab does not use the other part, **Let the avatar's toggles work ASTAROT**: it has no toggles for it yet.
3. Keep the names of **Speaking**, **Translating** and **Voice changer** at their defaults (`ASTAROT/Speaking`, `ASTAROT/Translating`, `ASTAROT/RVC`). The prefab listens to these names only.
4. ASTAROT sends the values to its OSC destination. For VRChat on the same PC, that is `127.0.0.1` and port `9000`, ASTAROT's defaults.

In VRChat, open the Action Menu → Options → OSC and turn it on. VRChat keeps a list of each avatar's parameters for OSC: after you upload the avatar with this prefab for the first time, choose **Reset Config** there, so that VRChat takes the new parameters.

## Parameters

| Name | Type | Set by | Synced | Saved | At first |
| --- | --- | --- | --- | --- | --- |
| `ASTAROT/Translating` | Bool | ASTAROT | Yes | No | off |
| `ASTAROT/Speaking` | Bool | ASTAROT | Yes | No | off |
| `ASTAROT/RVC` | Bool | ASTAROT | Yes | No | off |
| `ASTAROT/Badges/Show` | Bool | the menu | Yes | Yes | on |
| `ASTAROT/Badges/Place` | Int | the menu | Yes | Yes | 0 (0 above the head, 1 chest, 2 left wrist) |

The first three are the names that ASTAROT sends by default ([kein5/astarot#1455](https://github.com/kein5/astarot/pull/1455)). ASTAROT also listens to toggles named `ASTAROT/Toggle/...` and `ASTAROT/Lang/...`; this prefab has none of them.

## How it works

- **The badges.** Three quads with one material and one texture. A badge shows while its object is active, which the FX layers set from its parameter. Their shader turns the row toward the viewer. Where custom shaders are blocked (VRChat's safety settings), VRChat draws its fallback, an unlit transparent quad facing the avatar's front; the same badges show.
- **The places.** Three anchors, each moved onto its bone by Modular Avatar's Bone Proxy. The row follows one of them with a VRChat parent constraint; the **Badge position** parameter sets the constraint's weights.
- **What it adds to the avatar.** Three mesh renderers, one material, one constraint, five FX layers and 12 bits of synced parameters.

## Status

This is experimental, like the feature in ASTAROT. What has been checked so far, and what has not, is recorded in the pull requests. Report problems in [Issues](https://github.com/kein5/astarot-avatar-link/issues).

## Development

The repository holds the package (`Packages/io.github.kein5.astarot-avatar-link`), a development package that builds and checks its assets (`Dev/io.github.kein5.astarot-avatar-link.dev`), and the icons' sources (`Art`).

- `sh Art/render.sh` renders the icons (SVG) into the package's textures. It needs `rsvg-convert`, ImageMagick 7 and the font Noto Sans CJK JP.
- `sh Dev/setup-dev-project.sh <folder>` creates a Unity project outside the repository with the pinned VRChat SDK, NDMF and Modular Avatar, and with this repository's packages by path. It needs [vrc-get](https://github.com/vrc-get/vrc-get).
- `sh Dev/build-and-check.sh <project> <output>` builds the material, meshes, animations, FX controller and prefab from code (`HicpacthBuilder`), then puts the prefab on a test humanoid, builds it with Modular Avatar as for an upload, checks the result (`HicpacthChecks`) and renders pictures of the badges. It needs Unity 2022.3.22f1 with an active license.

Branches: `develop` is the default branch and takes pull requests, merged with merge commits. `main` is for releases only. The **Release the package** workflow publishes a release from the version in `package.json`, and the **VPM listing** workflow publishes `index.json` to GitHub Pages.

## License

MIT, see [LICENSE](LICENSE). The ASTAROT icon in the menu comes from ASTAROT (MIT). The translation badge's "文" and "A" are drawn with Noto Sans CJK JP (SIL Open Font License 1.1) and kept as images; no font file is included.

VRChat is a trademark of VRChat Inc. This project is not affiliated with VRChat Inc.

---

# ASTAROT Avatar Link（日本語）

ASTAROT Avatar Linkは、[ASTAROT](https://github.com/kein5/astarot)の状態を、VRChatのアバターの上にバッジで表示します。表示するのは、翻訳中かどうか、テキスト読み上げが話しているかどうか、ボイスチェンジャーがオンかどうかの3つです。ASTAROTが状態をアバターパラメーターとしてOSCで送り、バッジはそれに従います。自分にも周りの人にも見えます。

ASTAROT 0.8.0の実験的機能で、このギミックも実験的です。コードネームはHicpacth、パッケージ名は`io.github.kein5.astarot-avatar-link`です。

## 表示するもの

| バッジ | 表示する間 | パラメーター（ASTAROTが送る） |
| --- | --- | --- |
| 青、「文A」 | ASTAROTの翻訳がオン | `ASTAROT/Translating` |
| 橙、スピーカー、脈打つ | テキスト読み上げが聞こえている | `ASTAROT/Speaking` |
| 紫、波の上の仮面 | ボイスチェンジャー（RVC）が動いている | `ASTAROT/RVC` |

![頭の上（正面、横、後ろ）、胸、左の手首、VRChatの代わりのシェーダーで見た3つのバッジ](Art/preview.png)

*3つともオンにしたバッジ。テスト用のアバターで、`Dev/build-and-check.sh`がUnityで描いたもの。*

バッジは横一列に並び、列は見ている人のほうを常に向きます。並ぶ順は決まっているので、位置でもどのバッジかが分かります。パラメーターは同期するので、全員に同じバッジが見えます。自分では、鏡で見るか、手首に置けば手首で見られます。

アバターのメニューに**ASTAROT**のサブメニューが加わります。

- **Show badges**: 列全体を表示する、または隠します。最初はオンです。
- **Badge position**: **Above head**（頭の上。最初はここ）、**Chest**（胸）、**Left wrist**（左の手首）から選びます。

どちらもアバターに保存されます。

## 必要なもの

- VRChatのPC向けアバター。Unity 2022.3.22f1と、VRChat Avatars SDK 3.10.6以降で作ったもの。AndroidとiOSのアバターには、当面対応しません。
- [Modular Avatar](https://modular-avatar.nadena.dev/) 1.18.7以降（このパッケージを入れるとVCCが一緒に入れます）。
- ASTAROT 0.8.0以降。VRChatを動かすPCで使います。
- アバターの同期パラメーター12ビット（ASTAROTからの真偽値3つ、メニューの真偽値1つと整数1つ）。

## 導入

1. VRChat Creator Companion（VCC）またはALCOMにリスティングを足します。<https://kein5.github.io/astarot-avatar-link/>を開いて「Add to VCC」を押すか、「Settings」→「Packages」→「Add Repository」に`https://kein5.github.io/astarot-avatar-link/index.json`を入れます。リスティングは最初のリリースからあります。
2. アバターのプロジェクトに**ASTAROT Avatar Link**を足します。プロジェクトにModular Avatarがなければ、VCCが一緒に足します。
3. Projectウィンドウで`Packages/ASTAROT Avatar Link/Runtime`を開き、**ASTAROT Avatar Link.prefab**をアバターにドラッグして、アバターのルートの子にします。
4. いつもどおりアップロードします。

アバターのファイルは何も変わりません。アバターをビルドするときに、Modular Avatarがパラメーター、メニュー、アニメーターのレイヤーを足し、アンカーをボーンへ移します。

### バッジの場所

Prefabのルートにある**ASTAROT Avatar Link Badges**のコンポーネントに、設定が2つあります。

- **Place automatically**（最初はオン）: アバターをビルドするときに、ボーンとビューポジションからバッジの場所（頭の上、胸の上のほうの前、左の手首の上）を決め、背の高さに合わせて大きさを決めます。
- **Size**: その大きさに掛ける倍率です。

自分で置くときは、**Place automatically**をオフにして、`Anchors`の下のオブジェクト（`Above head anchor`、`Chest anchor`、`Left wrist anchor`）を、アバターをいつもの姿勢にした状態で、列の真ん中にしたい場所へ動かします。アンカーはそれぞれのボーン（頭、胸、左の前腕）に付いて動きます。

## ASTAROTの設定

1. ASTAROT 0.8.0以降で、「設定」→「**実験的機能**」を開き、「**アバターのパラメーターと連携する**」をオンにします。最初はオフです。
2. 「**アプリの状態を送る**」はオンのままにします。もう1つの「**アバターのトグルでASTAROTを操作する**」は、このPrefabでは使いません。まだそのためのトグルがないためです。
3. 「**読み上げ中**」「**翻訳中**」「**ボイスチェンジャー**」の名前は既定のまま（`ASTAROT/Speaking`、`ASTAROT/Translating`、`ASTAROT/RVC`）にします。Prefabはこの名前だけを見ます。
4. ASTAROTは値をOSCの送信先に送ります。同じPCのVRChatなら、ASTAROTの既定の`127.0.0.1`、ポート`9000`です。

VRChatでは、Action Menu→Options→OSCを開いてオンにします。VRChatはアバターごとに、OSCで受けるパラメーターの一覧を持っています。このPrefabを入れたアバターを初めてアップロードした後は、そこで**Reset Config**を選び、新しいパラメーターを読み込ませます。

## パラメーター

| 名前 | 型 | 値を決めるもの | 同期 | 保存 | 最初 |
| --- | --- | --- | --- | --- | --- |
| `ASTAROT/Translating` | Bool | ASTAROT | する | しない | オフ |
| `ASTAROT/Speaking` | Bool | ASTAROT | する | しない | オフ |
| `ASTAROT/RVC` | Bool | ASTAROT | する | しない | オフ |
| `ASTAROT/Badges/Show` | Bool | メニュー | する | する | オン |
| `ASTAROT/Badges/Place` | Int | メニュー | する | する | 0（0は頭の上、1は胸、2は左の手首） |

上の3つは、ASTAROTが既定で送る名前です（[kein5/astarot#1455](https://github.com/kein5/astarot/pull/1455)）。ASTAROTは`ASTAROT/Toggle/...`と`ASTAROT/Lang/...`という名前のトグルも受けますが、このPrefabにはそのトグルはありません。

## しくみ

- **バッジ。** 板ポリゴン3枚で、マテリアルとテクスチャは1つずつです。バッジは、そのオブジェクトがアクティブな間だけ表示され、アクティブかどうかはFXレイヤーがパラメーターから決めます。シェーダーは列を見ている人のほうへ向けます。カスタムシェーダーが止められているとき（VRChatのSafetyの設定）は、VRChatが代わりのシェーダー（アバターの正面を向く、ライティングなしの半透明の板）で描きます。表示されるバッジは同じです。
- **場所。** アンカーは3つで、Modular AvatarのBone Proxyがそれぞれをボーンに移します。列はVRChatのParent Constraintで、そのうち1つに付いて動きます。**Badge position**のパラメーターが、コンストレイントの重みを決めます。
- **アバターに足すもの。** メッシュレンダラー3つ、マテリアル1つ、コンストレイント1つ、FXレイヤー5つ、同期パラメーター12ビット。

## 状態

ASTAROTの機能と同じく、実験的です。確かめたことと、まだ確かめていないことは、プルリクエストに記録しています。問題は[Issues](https://github.com/kein5/astarot-avatar-link/issues)に報告してください。

## 開発

リポジトリには、パッケージ（`Packages/io.github.kein5.astarot-avatar-link`）、そのアセットを作って確かめる開発用のパッケージ（`Dev/io.github.kein5.astarot-avatar-link.dev`）、アイコンの元データ（`Art`）があります。

- `sh Art/render.sh`は、アイコン（SVG）をパッケージのテクスチャに書き出します。`rsvg-convert`、ImageMagick 7、フォントのNoto Sans CJK JPが要ります。
- `sh Dev/setup-dev-project.sh <フォルダー>`は、リポジトリの外にUnityのプロジェクトを作ります。版を固定したVRChat SDK、NDMF、Modular Avatarと、このリポジトリのパッケージ（パスで参照）が入ります。[vrc-get](https://github.com/vrc-get/vrc-get)が要ります。
- `sh Dev/build-and-check.sh <プロジェクト> <出力先>`は、マテリアル、メッシュ、アニメーション、FXのコントローラー、Prefabをコードから作ります（`HicpacthBuilder`）。続けて、Prefabをテスト用の人型アバターに置き、アップロードと同じようにModular Avatarでビルドし、結果を確かめ（`HicpacthChecks`）、バッジの画像を書き出します。ライセンスが有効なUnity 2022.3.22f1が要ります。

ブランチ: `develop`が既定のブランチで、プルリクエストを受け、マージコミットでマージします。`main`はリリース専用です。「**Release the package**」のワークフローが`package.json`の版でリリースを作り、「**VPM listing**」のワークフローが`index.json`をGitHub Pagesに公開します。

## ライセンス

MITです。[LICENSE](LICENSE)を見てください。メニューのASTAROTのアイコンは、ASTAROT（MIT）のものです。翻訳のバッジの「文」と「A」は、Noto Sans CJK JP（SIL Open Font License 1.1）で描いて画像にしたものです。フォントのファイルは含みません。

VRChatはVRChat Inc.の商標です。このプロジェクトはVRChat Inc.と関係がありません。
