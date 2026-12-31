<h1 align="center"><a name="en"></a><picture><source media="(prefers-color-scheme: dark)" srcset="docs/brand/logo-horizontal-dark.png"><img src="docs/brand/logo-horizontal-light.png" width="600" alt="ASTAROT Avatar Link"></picture></h1>

<p align="center"><strong>Show translation, text-to-speech and voice changer status on your VRChat avatar.</strong></p>

<p align="center"><a href="#ja">日本語</a> &nbsp;·&nbsp; <a href="#what-you-need">Requirements</a> &nbsp;·&nbsp; <a href="#install">Install</a> &nbsp;·&nbsp; <a href="#astarots-settings">OSC setup</a> &nbsp;·&nbsp; <a href="#parameters">Parameters</a> &nbsp;·&nbsp; <a href="#development">Development</a></p>

<p align="center"> <a href="Packages/io.github.kein5.astarot-avatar-link/package.json"><img src="https://img.shields.io/badge/package-0.11.0-2f6fed" alt="Package 0.11.0"></a> <a href="Dev/setup-dev-project.sh"><img src="https://img.shields.io/badge/Unity-2022.3-555555" alt="Unity 2022.3"></a> <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-16836b" alt="MIT License"></a> </p>

![Badges above the head from the front, side and back, on the chest and left wrist, and with the fallback shader](Art/preview.png)

<p align="center"><em>All four badges on a test avatar, rendered in Unity with</em> <code>Dev/build-and-check.sh</code></p>

[ASTAROT](https://github.com/kein5/astarot) sends its status to VRChat over OSC. The badges use synced avatar parameters so you and the people around you see the same status.

The avatar link feature introduced in ASTAROT 0.8.0 and this prefab are both **experimental**. The code name is Hicpacth and the package ID is `io.github.kein5.astarot-avatar-link`.

## What it shows

| Badge | Shown while | Parameter (from ASTAROT) |
| --- | --- | --- |
| <img src="Art/icons/badge-translating.svg" width="32" alt=""> Blue, "文A" | ASTAROT's translation is on | `ASTAROT/Translating` |
| <img src="Art/icons/badge-speaking.svg" width="32" alt=""> Orange, a speaker, pulsing | text to speech is being heard | `ASTAROT/Speaking` |
| <img src="Art/icons/badge-voice-changer.svg" width="32" alt=""> Purple, a mask over a wave | the voice changer (RVC) is running | `ASTAROT/RVC` |
| <img src="Art/icons/badge-tts.svg" width="32" alt=""> Teal, a speech bubble | synthesized audio is playing, independently of Speaking | `ASTAROT/TTS` |

The custom shader turns the row of badges to face each viewer. Each badge stays in the same spot in the row, so you can tell them apart by position. To check your own badges, look in a mirror or glance down at your left wrist if you wear them there.

### Avatar menu

The prefab adds an **ASTAROT** submenu to your avatar's menu.

- **Show badges** shows or hides the entire row. It's on by default.
- **Badge position** lets you choose **Above head** (the default), **Chest** or **Left wrist**.

Both settings are saved with your avatar. Fixed positions omit **Badge position**. **Phrases Only** omits both settings.

Open **ASTAROT → Phrases** and choose one of four pages of eight buttons. Press 1–32 to send the corresponding phrase. Release to return to 0 (no selection) and press again to repeat. Edit the text in ASTAROT without rebuilding the avatar.

## What you need

| Requirement | Version or budget |
| --- | --- |
| VRChat avatar | PC only. Android and iOS are unsupported. Use a humanoid rig for automatic placement. |
| Unity | 2022.3.22f1 (development project) |
| VRChat Avatars SDK | `>=3.10.6` |
| [Modular Avatar](https://modular-avatar.nadena.dev/) | `>=1.18.7 <2.0.0-a` |
| NDMF | `>=1.14.8 <2.0.0-a` |
| ASTAROT | 0.11.0 or later, on the same PC as VRChat |
| Synced parameters | 21 bits with position switching, 13 with a fixed position, 0 for phrases only. |

## Install

### VCC or ALCOM (VPM)

1. Open the [VPM listing](https://kein5.github.io/astarot-avatar-link/) and select **Add to VCC**. The listing is available from the first release. You can also enter the URL below under **Settings → Packages → Add Repository** in VRChat Creator Companion (VCC) or ALCOM.

   ```text
   https://kein5.github.io/astarot-avatar-link/index.json
   ```

2. Add **ASTAROT Avatar Link** to your avatar project. VCC installs missing dependencies, including Modular Avatar and NDMF.

### Manual installation

1. Install the SDK, Modular Avatar and NDMF versions listed above.
2. Download `io.github.kein5.astarot-avatar-link-<version>.zip` from [Releases](https://github.com/kein5/astarot-avatar-link/releases).
3. Extract the archive into `Packages/io.github.kein5.astarot-avatar-link/` in your project. Make sure `package.json` sits directly in that folder.

### Add the prefab and upload

1. In the Hierarchy, right-click your avatar or any of its children and choose **ASTAROT Avatar Link → Add to Avatar**. Unity selects the new prefab instance under the avatar's root. You can also drag **ASTAROT Avatar Link.prefab** from `Packages/ASTAROT Avatar Link/Runtime` onto the avatar's root.
2. Choose **Installation** on the prefab as described below, then upload your avatar as usual.

You can leave your existing menu, parameters and animator controller as they are. Modular Avatar merges the selected features at build time.

### Badge position and rendering

Select the prefab's root to find these settings on the **ASTAROT Avatar Link Badges** component.

- **Place automatically** is on by default. At build time, the prefab uses the avatar's bones and view position to place the badges above the head, in front of the upper chest and above the left wrist. The badges scale with the avatar's height.
- **Size** multiplies the badge size by the value you set.
- **Installation** defaults to **Switchable**. Choose **Above Head**, **Chest** or **Left Wrist** to fix the position at build time. This removes the position menu, Place parameter, its FX layer and the constraint. **Phrases Only** keeps the 32 local buttons and omits all badges and their FX.
- By default one skinned mesh uses one material slot. **Separate Meshes** uses four regular meshes and four slots if you need to avoid another skinned mesh.
- **Use Particles** overrides the mesh choice. Each of the four systems holds one stationary mesh particle and uses one slot. Viewers who block particles may see no badges. Check the performance rank in the VRChat SDK before uploading.

To place the badges by hand, turn off **Place automatically** and put your avatar in its usual pose. Under `Anchors`, move each object to where you want the center of the row to appear. `Above head anchor` follows the head, `Chest anchor` follows the torso and `Left wrist anchor` follows the left lower arm.

The build looks for `UpperChest`, `Chest` and `Spine` in that order and uses the first one it finds for the torso.

## ASTAROT's settings

1. Add the **Avatar Link** node to your ASTAROT workflow and enable it.
2. To use phrases, assign text to the numbered slots in the workflow and confirm the consent prompt for phrase support.
3. Keep the parameter names listed below. Use a build that sends `ASTAROT/Alive` about every two seconds. Without it, the badges stay hidden.
4. ASTAROT sends the values to its configured OSC destination. If VRChat runs on the same PC, use ASTAROT's defaults of `127.0.0.1` on port `9000`.

### Enable OSC in VRChat

Open the Action Menu → Options → OSC and turn on OSC. VRChat keeps a separate list of OSC parameters for each avatar. After you first upload the avatar with this prefab, select **Reset Config** in the same menu to load the new parameters.

## Parameters

The table shows **Switchable**. Fixed positions omit Place. **Phrases Only** uses only Phrase.

| Name | Type | Set by | Synced | Saved | At first |
| --- | --- | --- | --- | --- | --- |
| `ASTAROT/Translating` | Bool | ASTAROT | Yes | No | off |
| `ASTAROT/Speaking` | Bool | ASTAROT | Yes | No | off |
| `ASTAROT/RVC` | Bool | ASTAROT | Yes | No | off |
| `ASTAROT/TTS` | Bool | ASTAROT | Yes | No | off |
| `ASTAROT/Alive` | Int | ASTAROT | Yes | No | 0 |
| `ASTAROT/Phrase` | Int | the menu | No | No | 0 |
| `ASTAROT/Badges/Show` | Bool | the menu | Yes | Yes | on |
| `ASTAROT/Badges/Place` | Int | the menu | Yes | Yes | 0 (0 above the head, 1 chest, 2 left wrist) |

The badges stay hidden until `Alive` changes. If its value stays the same for about 10 seconds, all four disappear until the next change. This leaves **Show badges** and **Badge position** untouched.

## How it works

- **The badges.** Four quads share one material and one texture. Four blend shapes control visibility and the Speaking pulse even with a fallback shader. The heartbeat layer hides the entire row when updates stop. By default the shader turns the row toward each viewer. With a fallback shader the meshes face the avatar's front. In particle mode Unity aligns the row to the view even with a fallback shader.
- **The places.** In Switchable mode, Modular Avatar's Bone Proxy moves each of the three anchors onto its bone. A VRChat parent constraint makes the row follow one anchor at a time. The **Badge position** parameter sets the constraint's weights.
- **What it adds to the avatar.** The default installation adds one skinned mesh, one material slot, one constraint, seven FX layers and 21 synced bits.

## Status

Both the prefab and ASTAROT's avatar link feature are experimental. The pull requests document what we've checked so far and what remains untested. Report problems in [Issues](https://github.com/kein5/astarot-avatar-link/issues).

## Development

The package is in `Packages/io.github.kein5.astarot-avatar-link`. The development package in `Dev/io.github.kein5.astarot-avatar-link.dev` builds and checks the assets. You'll find the source files for the icons in `Art`.

- `sh Art/render.sh` converts the SVG icons into textures for the package. It requires `rsvg-convert`, ImageMagick 7 and the Noto Sans CJK JP font.
- `sh Dev/setup-dev-project.sh <folder>` creates a Unity project outside the repository. The project uses pinned versions of the VRChat SDK, NDMF and Modular Avatar and references this repository's packages by path. Before running the script, add the VRChat and bd_ repositories to [vrc-get](https://github.com/vrc-get/vrc-get).
- `sh Dev/build-and-check.sh <project> <output>` requires Unity 2022.3.22f1 with an active license. `HicpacthBuilder` generates the material, meshes, animations, FX controller and prefab from code. The script places the prefab on a test humanoid and runs the same Modular Avatar build used for uploads. `HicpacthChecks` checks the result. The script then renders images of the badges.

Open pull requests against `develop`, the default branch. We use merge commits for pull requests and reserve `main` for releases.

The **Release the package** workflow publishes a release using the version in `package.json`. After publishing a release, run the **VPM listing (GitHub Pages)** workflow by hand to publish the updated `index.json` to GitHub Pages.

## License

This project uses the MIT license. See [LICENSE](LICENSE). The menu icon comes from ASTAROT (MIT). The translation badge uses images of "文" and "A" rendered with Noto Sans CJK JP (SIL Open Font License 1.1). The package doesn't include the font file.

VRChat is a trademark of VRChat Inc. This project is not affiliated with VRChat Inc.

---

<h1 align="center"><a name="ja"></a><picture><source media="(prefers-color-scheme: dark)" srcset="docs/brand/logo-horizontal-dark.png"><img src="docs/brand/logo-horizontal-light.png" width="600" alt="ASTAROT Avatar Link（日本語）"></picture></h1>

<p align="center"><strong>VRChatのアバターに翻訳・読み上げ・ボイスチェンジャーの状態をバッジで表示します。</strong></p>

<p align="center"><a href="#en">English</a> &nbsp;·&nbsp; <a href="#必要なもの">必要なもの</a> &nbsp;·&nbsp; <a href="#導入">導入</a> &nbsp;·&nbsp; <a href="#astarotの設定">OSC設定</a> &nbsp;·&nbsp; <a href="#パラメーター">パラメーター</a> &nbsp;·&nbsp; <a href="#開発">開発</a></p>

<p align="center"> <a href="Packages/io.github.kein5.astarot-avatar-link/package.json"><img src="https://img.shields.io/badge/package-0.11.0-2f6fed" alt="Package 0.11.0"></a> <a href="Dev/setup-dev-project.sh"><img src="https://img.shields.io/badge/Unity-2022.3-555555" alt="Unity 2022.3"></a> <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-16836b" alt="MIT License"></a> </p>

![頭の上のバッジを正面・横・後ろから見た様子と、胸・左手首・代替シェーダーでの表示](Art/preview.png)

<p align="center"><em><code>Dev/build-and-check.sh</code> でUnityのテスト用アバターに4つのバッジを表示した例です。</em></p>

[ASTAROT](https://github.com/kein5/astarot)がOSCでVRChatに状態を送ります。バッジは同期されたアバターパラメーターに連動するので、自分にも周りの人にも同じ状態が見えます。

アバターとの連携はASTAROT 0.8.0で加わった**実験的機能**です。このPrefabも実験段階です。コードネームはHicpacthで、パッケージ名は`io.github.kein5.astarot-avatar-link`です。

## 表示するもの

| バッジ | 表示する間 | パラメーター（ASTAROTが送る） |
| --- | --- | --- |
| <img src="Art/icons/badge-translating.svg" width="32" alt=""> 青、「文A」 | ASTAROTの翻訳がオン | `ASTAROT/Translating` |
| <img src="Art/icons/badge-speaking.svg" width="32" alt=""> 橙、スピーカー、脈打つ | テキスト読み上げが聞こえている | `ASTAROT/Speaking` |
| <img src="Art/icons/badge-voice-changer.svg" width="32" alt=""> 紫、波の上の仮面 | ボイスチェンジャー（RVC）が動いている | `ASTAROT/RVC` |
| <img src="Art/icons/badge-tts.svg" width="32" alt=""> 青緑、吹き出し | 合成音声の再生中（Speakingとは独立） | `ASTAROT/TTS` |

カスタムシェーダーが有効なときは、横一列に並んだバッジが見る人のほうを向きます。並び順は固定なので、位置でもバッジを見分けられます。

自分のバッジは鏡で確認できます。左手首に表示している場合は手元でも確認できます。

### アバターメニュー

アバターのメニューに**ASTAROT**のサブメニューが加わります。

- **Show badges** で列全体の表示と非表示を切り替えます。最初はオンです。
- **Badge position** で表示する場所を選びます。最初は **Above head**（頭の上）で、**Chest**（胸）や **Left wrist**（左の手首）に変更できます。

どちらの設定もアバターに保存されます。位置を固定すると **Badge position** は表示されません。**Phrases Only** では両方とも表示されません。

**ASTAROT → Phrases** からページを選び、1～32の番号を押すと定型文を送れます。1ページ8件、全4ページです。

ボタンを離すと0（未選択）に戻り、同じ番号を続けて押せます。文面はASTAROT側で変更でき、アバターの再アップロードは不要です。

## 必要なもの

| 項目 | バージョン・条件 |
| --- | --- |
| VRChatアバター | PC向けのみ。Android・iOSは未対応。自動配置にはHumanoidリグが必要です。 |
| Unity | 2022.3.22f1（開発プロジェクトで使用） |
| VRChat Avatars SDK | `>=3.10.6` |
| [Modular Avatar](https://modular-avatar.nadena.dev/) | `>=1.18.7 <2.0.0-a` |
| NDMF | `>=1.14.8 <2.0.0-a` |
| ASTAROT | 0.11.0以降。VRChatと同じPCで使います。 |
| 同期パラメーター | 位置切替ありは21ビット。固定位置は13ビット。定型文のみは0ビット。 |

## 導入

### VCCまたはALCOMで導入する（VPM）

1. [VPMリスティング](https://kein5.github.io/astarot-avatar-link/)を開いて **Add to VCC** を選びます。リスティングは初回リリースから利用できます。VRChat Creator Companion（VCC）またはALCOMの **Settings → Packages → Add Repository** に次のURLを直接入力しても追加できます。

   ```text
   https://kein5.github.io/astarot-avatar-link/index.json
   ```

2. アバターのプロジェクトに **ASTAROT Avatar Link** を追加します。Modular AvatarやNDMFなどの依存パッケージが足りない場合は、VCCが一緒に追加します。

### 手動で導入する

1. 上の表で指定したバージョンのSDK、Modular Avatar、NDMFをインストールします。

2. [Releases](https://github.com/kein5/astarot-avatar-link/releases)から次のファイルをダウンロードします。

   `io.github.kein5.astarot-avatar-link-<version>.zip`

3. ダウンロードしたファイルをプロジェクトの`Packages/io.github.kein5.astarot-avatar-link/`に展開します。フォルダーの直下に`package.json`があることを確認します。

### Prefabを配置してアップロードする

1. Hierarchyでアバターを右クリックして **ASTAROT Avatar Link → Add to Avatar** を選びます。ドラッグで追加する場合はProjectウィンドウで`Packages/ASTAROT Avatar Link/Runtime`を開きます。**ASTAROT Avatar Link.prefab** をアバターのルートにドラッグし、ルートの子として配置します。

2. 下の **Installation** で使う機能を選んでからアバターをアップロードします。

既存のメニューやパラメーター、アニメーターコントローラーを直接編集する必要はありません。ビルド時にModular Avatarが選んだ機能をアバターに組み込みます。

### バッジの場所と表示方式

Prefabのルートで **ASTAROT Avatar Link Badges** コンポーネントを選びます。

- **Place automatically**（最初はオン）で自動配置を切り替えます。オンにすると、ビルド時にボーンとビューポジションをもとにバッジの位置を決めます。配置先は頭の上、胸の上部の手前、左の手首の上です。大きさはアバターの身長に合わせて調整します。
- **Size** でバッジの大きさに掛ける倍率を指定します。

**Installation** で導入時に使う機能を選びます。

| 選択肢 | 使える機能 |
| --- | --- |
| Switchable（初期設定） | メニューで表示位置を切り替えられます。 |
| Above Head / Chest / Left Wrist | 頭上・胸・左手首のいずれかに固定します。位置メニューと Place パラメーターを省きます。 |
| Phrases Only | 定型文32件だけを残します。バッジや専用のFXレイヤーは追加しません。 |

標準ではスキンメッシュ1個とマテリアルスロット1枠を使います。スキンメッシュを増やしたくない場合は **Separate Meshes** で従来の通常メッシュ4個と4枠に戻せます。

**Use Particles** をオンにするとメッシュの設定より優先されます。4つのパーティクルシステムで各1粒を表示し、計4枠を使います。パーティクルを非表示にしている人にはバッジが見えないことがあります。

アップロード前にVRChat SDKでランクを確認してください。

手動で配置するには、**Place automatically** をオフにしてアバターをいつもの姿勢にします。次に`Anchors`の下にある各オブジェクトをバッジの列の中心にしたい場所へ移動します。

`Above head anchor`は頭、`Chest anchor`は胴体、`Left wrist anchor`は左の前腕のボーンに付いて動きます。

胸のアンカーには`UpperChest`、`Chest`、`Spine`の順で最初に見つかったボーンを使います。

## ASTAROTの設定

1. ASTAROTのワークフローに **Avatar Link** ノードを追加し、有効にします。

2. 定型文を使う場合は、ワークフローで番号ごとに文面を設定し、定型文の利用に関する確認画面で同意します。

3. 下表のパラメーター名を使ってください。約2秒ごとに`ASTAROT/Alive`の値を変える対応版が必要です。この信号がないとバッジは表示されません。

4. ASTAROTはOSCの送信先にパラメーターの値を送ります。同じPCでVRChatを使う場合は、ASTAROTの既定の送信先（`127.0.0.1`のポート`9000`）を使います。

### VRChatでOSCを有効にする

Action Menu → Options → OSCを開いてOSCをオンにします。VRChatはアバターごとにOSCで受け取るパラメーターの一覧を保存しています。

このPrefabを入れたアバターを初めてアップロードしたら、同じメニューで **Reset Config** を選びます。これでVRChatが新しいパラメーターを読み込みます。

## パラメーター

表は **Switchable** の構成です。固定位置では Place を省きます。**Phrases Only** では Phrase だけを使います。

| 名前 | 型 | 値を決めるもの | 同期 | 保存 | 最初 |
| --- | --- | --- | --- | --- | --- |
| `ASTAROT/Translating` | Bool | ASTAROT | する | しない | オフ |
| `ASTAROT/Speaking` | Bool | ASTAROT | する | しない | オフ |
| `ASTAROT/RVC` | Bool | ASTAROT | する | しない | オフ |
| `ASTAROT/TTS` | Bool | ASTAROT | する | しない | オフ |
| `ASTAROT/Alive` | Int | ASTAROT | する | しない | 0 |
| `ASTAROT/Phrase` | Int | メニュー | しない | しない | 0 |
| `ASTAROT/Badges/Show` | Bool | メニュー | する | する | オン |
| `ASTAROT/Badges/Place` | Int | メニュー | する | する | 0（0は頭の上、1は胸、2は左の手首） |

`Alive`の値が初めて変わるまで、バッジは非表示です。約10秒間変化がないと4つとも隠れ、次の変化で表示を再開します。**Show badges** と **Badge position** の設定は維持されます。

## しくみ

- **バッジ**　板ポリゴン4枚でマテリアルとテクスチャを1つずつ共有します。標準では4つのBlendShapeで個別に表示を切り替えます。`Alive`の変化が止まると4つとも隠します。

  通常はシェーダーがバッジの列を各ユーザーのほうに向けます。代替シェーダーではメッシュ版はアバターの正面を向きます。パーティクル版はUnityが向きを調整するので、代替シェーダーでも見る人のほうを向きます。
- **場所**　位置切替ありではModular AvatarのBone Proxyが3つのアンカーをそれぞれのボーンに移します。バッジの列はVRChatのParent Constraintでアンカーの1つに付いて動きます。コンストレイントの重みは **Badge position** のパラメーターで決まります。
- **アバターに足すもの**　位置切替ありではコンストレイント1つとFXレイヤー7つを追加します。位置を固定するとコンストレイントはなくなり、FXは6層になります。

## 状態

このPrefabもASTAROTのアバター連携機能も実験段階です。プルリクエストには確認したことと未確認のことを記録しています。問題があれば[Issues](https://github.com/kein5/astarot-avatar-link/issues)に報告してください。

## 開発

パッケージは`Packages/io.github.kein5.astarot-avatar-link`にあります。アセットの作成と確認には`Dev/io.github.kein5.astarot-avatar-link.dev`にある開発用パッケージを使います。アイコンの元データの保存先は`Art`です。

- `sh Art/render.sh`でSVGアイコンをパッケージのテクスチャに書き出します。`rsvg-convert`、ImageMagick 7、フォントのNoto Sans CJK JPが必要です。
- `sh Dev/setup-dev-project.sh <フォルダー>`でリポジトリの外にUnityプロジェクトを作ります。VRChat SDK・NDMF・Modular Avatarはバージョンを固定し、このリポジトリのパッケージはパスで参照します。あらかじめ[vrc-get](https://github.com/vrc-get/vrc-get)にVRChatとbd_のリポジトリを追加しておきます。
- `sh Dev/build-and-check.sh <プロジェクト> <出力先>`の実行にはライセンスが有効なUnity 2022.3.22f1が必要です。`HicpacthBuilder`がマテリアル・メッシュ・アニメーション・FXのコントローラー・Prefabをコードから作ります。次にPrefabをテスト用の人型アバターに配置し、アップロード時と同じようにModular Avatarでビルドします。`HicpacthChecks`で結果を確認してからバッジの画像を書き出します。

プルリクエストの送り先は既定のブランチ`develop`です。マージにはマージコミットを使います。`main`はリリース専用です。

「**Release the package**」ワークフローは`package.json`のバージョンでリリースを作成します。リリースを公開したら「**VPM listing (GitHub Pages)**」ワークフローを手動で実行して`index.json`をGitHub Pagesに公開します。

## ライセンス

このプロジェクトのライセンスはMITです。詳しくは[LICENSE](LICENSE)をご覧ください。

メニューにはASTAROT（MIT）のアイコンを使っています。翻訳バッジの「文」と「A」はNoto Sans CJK JP（SIL Open Font License 1.1）で描いた画像です。フォントファイルは含みません。

VRChatはVRChat Inc.の商標です。このプロジェクトはVRChat Inc.と関係がありません。
