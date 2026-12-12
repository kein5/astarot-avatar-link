<a name="en"></a>
<p align="center">
  <img src="Art/icons/astarot-icon-256.png" width="88" height="88" alt="">
</p>
<h1 align="center">ASTAROT Avatar Link</h1>
<p align="center">Show translation, text-to-speech and voice changer status on your VRChat avatar.</p>
<p align="center">
  <a href="Packages/io.github.kein5.astarot-avatar-link/package.json"><img src="https://img.shields.io/badge/package-0.8.0-2f6fed" alt="Package 0.8.0"></a>
  <a href="Dev/setup-dev-project.sh"><img src="https://img.shields.io/badge/Unity-2022.3-555555" alt="Unity 2022.3"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-16836b" alt="MIT License"></a>
</p>
<p align="center"><a href="#ja">日本語</a> &nbsp;·&nbsp; <a href="#what-you-need">Requirements</a> &nbsp;·&nbsp; <a href="#install">Install</a> &nbsp;·&nbsp; <a href="#astarots-settings">OSC setup</a> &nbsp;·&nbsp; <a href="#parameters">Parameters</a> &nbsp;·&nbsp; <a href="#development">Development</a></p>

![Badges above the head from the front, side and back, on the chest and left wrist, and with the fallback shader](Art/preview.png)

<p align="center"><em>All three badges on a test avatar, rendered in Unity with</em> <code>Dev/build-and-check.sh</code></p>

[ASTAROT](https://github.com/kein5/astarot) sends its state to VRChat over OSC. The badges follow the synced avatar parameters, so you and the people around you see the same status.

Both this prefab and the avatar link feature introduced in ASTAROT 0.8.0 are **experimental**. Its code name is Hicpacth and its package ID is `io.github.kein5.astarot-avatar-link`.

## What it shows

| Badge | Shown while | Parameter (from ASTAROT) |
| --- | --- | --- |
| <img src="Art/icons/badge-translating.svg" width="32" alt=""> Blue, "文A" | ASTAROT's translation is on | `ASTAROT/Translating` |
| <img src="Art/icons/badge-speaking.svg" width="32" alt=""> Orange, a speaker, pulsing | text to speech is being heard | `ASTAROT/Speaking` |
| <img src="Art/icons/badge-voice-changer.svg" width="32" alt=""> Purple, a mask over a wave | the voice changer (RVC) is running | `ASTAROT/RVC` |

With the custom shader, the row faces each viewer. Each badge has a fixed spot, so you can tell them apart by position. Check your badges in a mirror or look down at your left wrist if you wear them there.

### Avatar menu

Your avatar's menu gets an **ASTAROT** submenu:

- **Show badges**: shows or hides the whole row. On at first.
- **Badge position**: **Above head** (at first), **Chest** or **Left wrist**.

Both are saved with the avatar.

## What you need

| Requirement | Version or budget |
| --- | --- |
| VRChat avatar | PC only. Android and iOS are unsupported. Use a humanoid rig for automatic placement. |
| Unity | 2022.3.22f1 (development project) |
| VRChat Avatars SDK | `>=3.10.6` |
| [Modular Avatar](https://modular-avatar.nadena.dev/) | `>=1.18.7 <2.0.0-a` |
| NDMF | `>=1.14.8 <2.0.0-a` |
| ASTAROT | 0.8.0 or later, on the same PC as VRChat |
| Synced parameters | 12 bits (three bools from ASTAROT, one bool and one int from the menu) |

## Install

### VCC or ALCOM (VPM)

1. Open the [VPM listing](https://kein5.github.io/astarot-avatar-link/) and select **Add to VCC**. In VRChat Creator Companion (VCC) or ALCOM, you can also add the repository URL below via **Settings → Packages → Add Repository**. The listing is available from the first release.

   ```text
   https://kein5.github.io/astarot-avatar-link/index.json
   ```

2. Add **ASTAROT Avatar Link** to your avatar project. VCC installs missing dependencies, including Modular Avatar and NDMF.

### Manual installation

1. Install the SDK, Modular Avatar and NDMF versions listed above.
2. Download `io.github.kein5.astarot-avatar-link-<version>.zip` from [Releases](https://github.com/kein5/astarot-avatar-link/releases).
3. Extract it into your project's `Packages/io.github.kein5.astarot-avatar-link/` folder. Check that `package.json` is directly inside that folder.

### Add the prefab and upload

1. In the Project window, open `Packages/ASTAROT Avatar Link/Runtime` and drag **ASTAROT Avatar Link.prefab** onto your avatar, so that it is a child of the avatar's root object.
2. Adjust placement if needed, then upload the avatar as usual.

You can leave your existing menu, parameters and animator controller untouched. When the avatar is built, Modular Avatar adds the parameters, the menu and the animator layers, and moves the anchors onto the bones.

### Where the badges go

On the prefab's root, the **ASTAROT Avatar Link Badges** component has two settings:

- **Place automatically** (on at first): when the avatar is built, the badges are placed from its bones and its view position (above the head, in front of the upper chest, above the left wrist) and sized to its height.
- **Size**: a factor on that size.

To place them by hand, turn off **Place automatically** and move the objects under `Anchors` (`Above head anchor`, `Chest anchor`, `Left wrist anchor`) to where the middle of the row should be, with the avatar in its usual pose. Each anchor follows its bone (head, torso and left lower arm).

For the torso, the build uses the first available bone in this order: `UpperChest`, `Chest`, `Spine`.

## ASTAROT's settings

1. In ASTAROT 0.8.0 or later, open Settings → **Experimental** and turn on **Link with your avatar's parameters**. It is off at first.
2. Keep **Send the app's state** on. The prefab does not use the other part, **Let the avatar's toggles work ASTAROT**: it has no toggles for it yet.
3. Keep the names of **Speaking**, **Translating** and **Voice changer** at their defaults (`ASTAROT/Speaking`, `ASTAROT/Translating`, `ASTAROT/RVC`). The prefab listens to these names only.
4. ASTAROT sends the values to its OSC destination. For VRChat on the same PC, that is `127.0.0.1` and port `9000`, ASTAROT's defaults.

### Enable OSC in VRChat

Open the Action Menu → Options → OSC and turn it on. VRChat keeps a list of each avatar's parameters for OSC: after you upload the avatar with this prefab for the first time, choose **Reset Config** there, so that VRChat takes the new parameters.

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

- **The badges.** Three quads with one material and one texture. A badge shows while its object is active, which the FX layers set from its parameter. Their shader turns the row toward the viewer. Where custom shaders are blocked (VRChat's safety settings), VRChat draws its fallback, an unlit transparent quad facing the avatar's front; the same badges are visible from the front.
- **The places.** Three anchors, each moved onto its bone by Modular Avatar's Bone Proxy. The row follows one of them with a VRChat parent constraint; the **Badge position** parameter sets the constraint's weights.
- **What it adds to the avatar.** Three mesh renderers, one material, one constraint, five FX layers and 12 bits of synced parameters.

## Status

This is experimental, like the feature in ASTAROT. What has been checked so far, and what has not, is recorded in the pull requests. Report problems in [Issues](https://github.com/kein5/astarot-avatar-link/issues).

## Development

The repository holds the package (`Packages/io.github.kein5.astarot-avatar-link`), a development package that builds and checks its assets (`Dev/io.github.kein5.astarot-avatar-link.dev`), and the icons' sources (`Art`).

- `sh Art/render.sh` renders the icons (SVG) into the package's textures. It needs `rsvg-convert`, ImageMagick 7 and the font Noto Sans CJK JP.
- `sh Dev/setup-dev-project.sh <folder>` creates a Unity project outside the repository with the pinned VRChat SDK, NDMF and Modular Avatar, and with this repository's packages by path. It needs [vrc-get](https://github.com/vrc-get/vrc-get) with the VRChat and bd_ repositories added.
- `sh Dev/build-and-check.sh <project> <output>` builds the material, meshes, animations, FX controller and prefab from code (`HicpacthBuilder`), then puts the prefab on a test humanoid, builds it with Modular Avatar as for an upload, checks the result (`HicpacthChecks`) and renders pictures of the badges. It needs Unity 2022.3.22f1 with an active license.

Branches: `develop` is the default branch and takes pull requests, merged with merge commits. `main` is for releases only. The **Release the package** workflow publishes a release from the version in `package.json`, and the **VPM listing** workflow publishes `index.json` to GitHub Pages.

## License

MIT, see [LICENSE](LICENSE). The ASTAROT icon in the menu comes from ASTAROT (MIT). The translation badge's "文" and "A" are drawn with Noto Sans CJK JP (SIL Open Font License 1.1) and kept as images; no font file is included.

VRChat is a trademark of VRChat Inc. This project is not affiliated with VRChat Inc.

---

<a name="ja"></a>
<p align="center">
  <img src="Art/icons/astarot-icon-256.png" width="88" height="88" alt="">
</p>
<h1 align="center">ASTAROT Avatar Link（日本語）</h1>
<p align="center">翻訳・読み上げ・ボイスチェンジャーの状態を、VRChatのアバターにバッジで表示します。</p>
<p align="center">
  <a href="Packages/io.github.kein5.astarot-avatar-link/package.json"><img src="https://img.shields.io/badge/package-0.8.0-2f6fed" alt="Package 0.8.0"></a>
  <a href="Dev/setup-dev-project.sh"><img src="https://img.shields.io/badge/Unity-2022.3-555555" alt="Unity 2022.3"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-16836b" alt="MIT License"></a>
</p>
<p align="center"><a href="#en">English</a> &nbsp;·&nbsp; <a href="#必要なもの">必要なもの</a> &nbsp;·&nbsp; <a href="#導入">導入</a> &nbsp;·&nbsp; <a href="#astarotの設定">OSC設定</a> &nbsp;·&nbsp; <a href="#パラメーター">パラメーター</a> &nbsp;·&nbsp; <a href="#開発">開発</a></p>

![頭の上のバッジを正面・横・後ろから見た様子と、胸・左手首・代替シェーダーでの表示](Art/preview.png)

<p align="center"><em><code>Dev/build-and-check.sh</code> でUnityのテスト用アバターに3つのバッジを表示した例です。</em></p>

[ASTAROT](https://github.com/kein5/astarot)がOSCでVRChatに状態を送ります。バッジは同期されたアバターパラメーターに連動するので、自分にも周りの人にも同じ状態が見えます。

ASTAROT 0.8.0で加わった**実験的機能**です。このPrefabも実験段階です。コードネームはHicpacth、パッケージ名は`io.github.kein5.astarot-avatar-link`です。

## 表示するもの

| バッジ | 表示する間 | パラメーター（ASTAROTが送る） |
| --- | --- | --- |
| <img src="Art/icons/badge-translating.svg" width="32" alt=""> 青、「文A」 | ASTAROTの翻訳がオン | `ASTAROT/Translating` |
| <img src="Art/icons/badge-speaking.svg" width="32" alt=""> 橙、スピーカー、脈打つ | テキスト読み上げが聞こえている | `ASTAROT/Speaking` |
| <img src="Art/icons/badge-voice-changer.svg" width="32" alt=""> 紫、波の上の仮面 | ボイスチェンジャー（RVC）が動いている | `ASTAROT/RVC` |

カスタムシェーダーが有効なときは、横一列のバッジが見る人のほうを向きます。並び順は固定で、位置でも見分けられます。自分のバッジは鏡で確認できます。左手首に置いた場合は、手元でも確認できます。

### アバターメニュー

アバターのメニューに**ASTAROT**のサブメニューが加わります。

- **Show badges**: 列全体を表示する、または隠します。最初はオンです。
- **Badge position**: **Above head**（頭の上。最初はここ）、**Chest**（胸）、**Left wrist**（左の手首）から選びます。

どちらもアバターに保存されます。

## 必要なもの

| 項目 | バージョン・条件 |
| --- | --- |
| VRChatアバター | PC向けのみ。Android・iOSは未対応。自動配置にはHumanoidリグが必要です。 |
| Unity | 2022.3.22f1（開発プロジェクトで使用） |
| VRChat Avatars SDK | `>=3.10.6` |
| [Modular Avatar](https://modular-avatar.nadena.dev/) | `>=1.18.7 <2.0.0-a` |
| NDMF | `>=1.14.8 <2.0.0-a` |
| ASTAROT | 0.8.0以降。VRChatと同じPCで使います。 |
| 同期パラメーター | 12ビット（ASTAROTからの真偽値3つ、メニューの真偽値1つと整数1つ） |

## 導入

### VCCまたはALCOMで導入する（VPM）

1. [VPMリスティング](https://kein5.github.io/astarot-avatar-link/)を開き、**Add to VCC** を選びます。VRChat Creator Companion（VCC）またはALCOMの **Settings → Packages → Add Repository** で、次のURLを直接追加することもできます。リスティングは初回リリースから利用できます。

   ```text
   https://kein5.github.io/astarot-avatar-link/index.json
   ```

2. アバターのプロジェクトに **ASTAROT Avatar Link** を追加します。Modular AvatarやNDMFなど、足りない依存パッケージはVCCが一緒に追加します。

### 手動で導入する

1. 上の表にあるバージョンのSDK、Modular Avatar、NDMFを入れます。
2. [Releases](https://github.com/kein5/astarot-avatar-link/releases)から `io.github.kein5.astarot-avatar-link-<version>.zip` をダウンロードします。
3. プロジェクトの `Packages/io.github.kein5.astarot-avatar-link/` に展開します。このフォルダーの直下に `package.json` があることを確認します。

### Prefabを配置してアップロードする

1. Projectウィンドウで`Packages/ASTAROT Avatar Link/Runtime`を開き、**ASTAROT Avatar Link.prefab**をアバターにドラッグして、アバターのルートの子にします。
2. 必要に応じて位置を調整し、いつもどおりアップロードします。

既存のメニュー、パラメーター、アニメーターコントローラーを直接編集する必要はありません。アバターをビルドするときに、Modular Avatarがパラメーター、メニュー、アニメーターのレイヤーを足し、アンカーをボーンへ移します。

### バッジの場所

Prefabのルートにある**ASTAROT Avatar Link Badges**のコンポーネントに、設定が2つあります。

- **Place automatically**（最初はオン）: アバターをビルドするときに、ボーンとビューポジションからバッジの場所（頭の上、胸の上のほうの前、左の手首の上）を決め、背の高さに合わせて大きさを決めます。
- **Size**: その大きさに掛ける倍率です。

自分で置くときは、**Place automatically**をオフにして、`Anchors`の下のオブジェクト（`Above head anchor`、`Chest anchor`、`Left wrist anchor`）を、アバターをいつもの姿勢にした状態で、列の真ん中にしたい場所へ動かします。アンカーはそれぞれのボーン（頭、胴体、左の前腕）に付いて動きます。

胸のアンカーには、`UpperChest`、`Chest`、`Spine` の順で最初に見つかったボーンを使います。

## ASTAROTの設定

1. ASTAROT 0.8.0以降で、「設定」→「**実験的機能**」を開き、「**アバターのパラメーターと連携する**」をオンにします。最初はオフです。
2. 「**アプリの状態を送る**」はオンのままにします。もう1つの「**アバターのトグルでASTAROTを操作する**」は、このPrefabでは使いません。まだそのためのトグルがないためです。
3. 「**読み上げ中**」「**翻訳中**」「**ボイスチェンジャー**」の名前は既定のまま（`ASTAROT/Speaking`、`ASTAROT/Translating`、`ASTAROT/RVC`）にします。Prefabはこの名前だけを見ます。
4. ASTAROTは値をOSCの送信先に送ります。同じPCのVRChatなら、ASTAROTの既定の`127.0.0.1`、ポート`9000`です。

### VRChatでOSCを有効にする

Action Menu→Options→OSCを開いてオンにします。VRChatはアバターごとに、OSCで受けるパラメーターの一覧を持っています。このPrefabを入れたアバターを初めてアップロードした後は、そこで**Reset Config**を選び、新しいパラメーターを読み込ませます。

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

- **バッジ**　 板ポリゴン3枚で、マテリアルとテクスチャは1つずつです。バッジは、そのオブジェクトがアクティブな間だけ表示され、アクティブかどうかはFXレイヤーがパラメーターから決めます。シェーダーは列を見ている人のほうへ向けます。カスタムシェーダーが止められているとき（VRChatのSafetyの設定）は、VRChatが代わりのシェーダー（アバターの正面を向く、ライティングなしの半透明の板）で描きます。正面からは同じバッジが見えます。
- **場所**　 アンカーは3つで、Modular AvatarのBone Proxyがそれぞれをボーンに移します。列はVRChatのParent Constraintで、そのうち1つに付いて動きます。**Badge position**のパラメーターが、コンストレイントの重みを決めます。
- **アバターに足すもの**　 メッシュレンダラー3つ、マテリアル1つ、コンストレイント1つ、FXレイヤー5つ、同期パラメーター12ビット。

## 状態

ASTAROTの機能と同じく、実験的です。確かめたことと、まだ確かめていないことは、プルリクエストに記録しています。問題は[Issues](https://github.com/kein5/astarot-avatar-link/issues)に報告してください。

## 開発

リポジトリには、パッケージ（`Packages/io.github.kein5.astarot-avatar-link`）、そのアセットを作って確かめる開発用のパッケージ（`Dev/io.github.kein5.astarot-avatar-link.dev`）、アイコンの元データ（`Art`）があります。

- `sh Art/render.sh`は、アイコン（SVG）をパッケージのテクスチャに書き出します。`rsvg-convert`、ImageMagick 7、フォントのNoto Sans CJK JPが要ります。
- `sh Dev/setup-dev-project.sh <フォルダー>`は、リポジトリの外にUnityのプロジェクトを作ります。版を固定したVRChat SDK、NDMF、Modular Avatarと、このリポジトリのパッケージ（パスで参照）が入ります。[vrc-get](https://github.com/vrc-get/vrc-get)にVRChatとbd_のリポジトリを追加しておきます。
- `sh Dev/build-and-check.sh <プロジェクト> <出力先>`は、マテリアル、メッシュ、アニメーション、FXのコントローラー、Prefabをコードから作ります（`HicpacthBuilder`）。続けて、Prefabをテスト用の人型アバターに置き、アップロードと同じようにModular Avatarでビルドし、結果を確かめ（`HicpacthChecks`）、バッジの画像を書き出します。ライセンスが有効なUnity 2022.3.22f1が要ります。

ブランチ: `develop`が既定のブランチで、プルリクエストを受け、マージコミットでマージします。`main`はリリース専用です。「**Release the package**」のワークフローが`package.json`の版でリリースを作り、「**VPM listing**」のワークフローが`index.json`をGitHub Pagesに公開します。

## ライセンス

MITです。[LICENSE](LICENSE)を見てください。メニューのASTAROTのアイコンは、ASTAROT（MIT）のものです。翻訳のバッジの「文」と「A」は、Noto Sans CJK JP（SIL Open Font License 1.1）で描いて画像にしたものです。フォントのファイルは含みません。

VRChatはVRChat Inc.の商標です。このプロジェクトはVRChat Inc.と関係がありません。
