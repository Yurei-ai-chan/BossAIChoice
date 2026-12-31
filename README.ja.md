# Who is it? - Boss AI Choice

**ボスごとに、どのAIを使うかを選べます。バニラ、Calamity、Infernum、Calamity Overhaulの4つです（tModLoader用MOD、ベータ版、非公式）。** 同じボスを変えるMODをいくつも入れている人のためのMODです。アドオンの **Old Fights** は、Calamity Overhaulがその後作り直した3つの戦闘を元の形で遊べるようにします。

[English](README.md) · [繁體中文](README.zh-Hant.md) · [简体中文](README.zh-Hans.md) · **日本語** · [한국어](README.ko.md)

[Steamワークショップ：Boss AI Choice](https://steamcommunity.com/sharedfiles/filedetails/?id=3867016605) · [Steamワークショップ：Old Fights](https://steamcommunity.com/sharedfiles/filedetails/?id=3867021613) · [不具合の報告](https://github.com/Yurei-ai-chan/BossAIChoice/issues) · [変更履歴](src/BossAIChoice/CHANGELOG.md) · [Old Fightsの変更履歴](src/BossAIChoiceOldFights/CHANGELOG.md) · [ライセンス](LICENSE)

このリポジトリには2つのMODがあります。「Who is it? - Boss AI Choice (Beta)」0.5.0と、そのアドオン「Who is it? - Old Fights (Beta)」0.1.0です。以下、Boss AI Choice、Old Fightsと呼びます。

## できること

- 全ボス共通の設定を1つ決め、変えたいボスだけ別に選べます。
- ボスのAI、ライフ、ダメージは、選んだMODのものになります。他のMODの分は重なりません。ボスが呼ぶ敵も選択に従います。
- **Auto**（自動）ではAIを変えません。今までどおり、入れているMODが決めます。
- 2つ目のページ **Boss Life** で、ボスのライフの量を設定できます。
- シングルプレイでもマルチプレイでも使えます。

どれを選んでも、MODの全体的なルールは残ります。バニラ（Vanilla）を選んだ場合も同じです。Calamityがすべてのワールドで行う変更（ダメージ軽減や一部の弾の変更など）、アドレナリンとダッシュに関するInfernumのルール、ドロップ品がこれに当たります。

## 使い方

1. Steamワークショップで [Boss AI Choice](https://steamcommunity.com/sharedfiles/filedetails/?id=3867016605) を入手し、MODのメニューで有効にします。
2. 設定の **Whose AI Each Boss Uses** のページを開きます。一番上の **All Bosses** は、個別に選んでいないすべてのボスに使われます。
3. 選んだAIに必要なモードをオンにします。下の表をご覧ください。
4. ボスを呼びます。選択は次の出現から有効です。戦闘の途中では変わりません。

| コマンド | 内容 |
|---|---|
| `/bossai` | ボスが今どのAIを使っているか、有効になっていない選択とその理由、ライフが変わっているボスを表示します |
| `/bossai all` | 同じ内容に加えて、Autoのボスも含めてすべてのボスの名前を表示します |

このコマンドはサーバーのコンソールでも使えます。ゲーム内のテキストは英語と簡体字中国語だけです。

## 対象のボス

全部で46体です。バニラが19体、Calamityが27体です。

- **バニラ：** スライムキング（King Slime）、クトゥルフのめだま（Eye of Cthulhu）、イーターオブワールド（Eater of Worlds）、クトゥルフののうみそ（Brain of Cthulhu）、クイーンビー（Queen Bee）、スケルトロン（Skeletron）、ディアクロップス（Deerclops）、ウォールオブフレッシュ（Wall of Flesh）、クイーンスライム（Queen Slime）、ツインズ（The Twins）、デストロイヤー（The Destroyer）、スケルトロン・プライム（Skeletron Prime）、メカデューサ（Mechdusa）、プランテラ（Plantera）、ゴーレム（Golem）、フィッシュロンこうしゃく（Duke Fishron）、ひかりのじょてい（Empress of Light）、くるったカルト（Lunatic Cultist）、ムーンロード（Moon Lord）。
- **Calamity：** Desert Scourge、Crabulon、The Hive Mind、The Perforators、The Slime God、Cryogen、Aquatic Scourge、Brimstone Elemental、Calamitas Clone、Leviathan and Anahita、Astrum Aureus、The Plaguebringer Goliath、Ravager、Astrum Deus、Profaned Guardians、The Dragonfolly、Providence、Ceaseless Void、Storm Weaver、Signus、Polterghast、The Old Duke、The Devourer of Gods、Yharon、Exo Mechs（Draedonを含む）、Supreme Calamitas、Primordial Wyrm。

一覧にないボスのAIは、今までどおり入れているMODが決めます。例えばGreat Sand Sharkです。

## ルール

選べるAIと、ワールドでオンにする必要があるものです。

| 選択 | 選べるボス | 必要なもの |
|---|---|---|
| Auto（自動） | すべて | なし。AIは変わりません |
| Vanilla（バニラ） | バニラのボス | モードは不要 |
| Calamity | バニラのボス | Revengeance ModeまたはBoss Rush |
| Calamity | Calamityのボス | モードは不要 |
| Infernum | Mechdusa以外のすべて | Infernum Mode |
| Calamity Overhaul | MechdusaとEmpress of Light以外のバニラのボス | Brutal World |
| アドオンの旧版の戦闘 | Skeletron Prime、Lunatic Cultist、Empress of Light | アドオン。モードは不要 |

- 自由に選びたい場合は、Infernum ModeとBrutal Worldの両方をオンにしてください。
- モードがオフのとき、ボスはAutoのままです。`/bossai` に表示されます。
- **次の出現から：** すでにいるボスのAIは変わりません。Exo Mechsの新しい選択は、Draedonも去ってから有効になります。
- **Mechdusa** は「get fixed boi」のワールドにだけ現れます。彼女がいる間、ツインズ、デストロイヤー、スケルトロン・プライムはMechdusaの選択に従います。別々に呼んだときは、それぞれの選択に従います。
- **マルチプレイ：** 全プレイヤーにこのMODが必要です。サーバーの設定が全員に適用されます。変更できるのはホストだけです。ホストのいないサーバーでは、最初に入ったプレイヤーが変更できます。

## Boss Life

設定の2つ目のページで、ボスのライフをx 0.1からx 50まで変えられます。

- AIごとにも、ボスごとにも倍率を設定できます。ボス自身の倍率が優先され、次に、そのボスが使っているAIの倍率が使われます。
- ここに倍率がないときは、Calamity自身の設定「Boss Health Boost Percentage」が有効です。今はInfernumのAIを使うボスにも効きます。何も設定しない場合の変化はこれだけで、その設定を使っているときにだけ起こります。
- 2つが掛け合わされることはありません。
- 新しい倍率は次の出現から有効です。
- 一覧になくてもInfernumのAIを使うボスには、Infernumの倍率が使われます。例えばGreat Sand Sharkです。

## アドオン：Old Fights

[Who is it? - Old Fights](https://steamcommunity.com/sharedfiles/filedetails/?id=3867021613) は、Boss AI Choiceの設定に選択肢を3つ追加します。**Boss AI Choice、Calamity Overhaul、InnoVault** が必要です。モードは不要です。マルチプレイでは全プレイヤーに必要です。

| ボス | 設定での名前 | 戦闘の内容 |
|---|---|---|
| Skeletron Prime | Overhaul (old: with the Twins) | 2026年夏までのCalamity Overhaulの戦闘です。ツインズを助っ人に呼びます。途中で2体の巨大なデストロイヤーが画面を横切り、その間、プローブの輪が周りから迫ってきます |
| Lunatic Cultist | Overhaul (old: clones and sacrifice) | 2026年8月までのCalamity Overhaulの戦闘です。分身の中に隠れます。本物に当てるとよろめき、その間は防御がありません。分身に当てると反撃され、2回目の間違いのあとは捕まることがあります。Phantasm Dragonが来る前に儀式を止められます |
| Empress of Light | Overhaul (old: cage and light bind) | 2026年8月のCalamity Overhaulの戦闘です。作者は完成前に無効にしました。見つけた不足は補いましたが、まだ粗いところがあるかもしれません。光の檻が周りから閉じ、中央の紋章に捕まることがあります |

知っておいてほしいこと：

- 画像と音は、インストール済みのCalamity Overhaulのものを使います。足りないものがあれば設定に表示され、ボスはAutoのままです。
- Skeletron Primeはライフが半分になると完全に回復します。そのため、戦闘全体では表示の約1.5倍のライフを削ることになります。長すぎる場合は、Boss Lifeのページでライフを下げてください。
- 3体のメカボスを同時に呼ばないでください。Skeletron Primeが現れたときにすでにいるツインズは、何も落とさずに消えます。
- Lunatic Cultistのつかみは3回当たります。ダメージは64、64、84で、防具に関係ありません。これで死ぬことはありません。
- Empress of Lightの光の拘束は4回当たります。これで死ぬことはありません。**ただし旧版のEmpressが同時に2体いると、1体に捕まっている間に、もう1体に倒されることがあります。**
- 昼の間、Empress of Lightのその他の攻撃は、元のゲームと同じくすべて即死です。
- Skeletron Primeの死亡シーンの途中で参加した人には、シーンが最大で約0.4秒遅れて見えます。このシーンにダメージはありません。
- ドロップ品は、そのワールドで元々落とすものと同じです。昔のドロップ品は戻っていません。

これらの戦闘はHoCha113とCalamity Overhaulチームの作品で、MITライセンスです（[ソース](https://github.com/HoCha113/CalamityOverhaul)）。このアドオンは彼らが作ったものではありません。アドオンの不具合を彼らに報告しないでください。

## テストしたバージョン

| MOD | バージョン |
|---|---|
| Calamity Mod | 2.2.4 |
| Infernum Mode | 2.0.1.35 |
| Calamity Overhaul | 0.9209 |
| Wrath of the Gods (NoxusBoss) | 1.2.31 |
| Call of Void (CalamityEntropy) | 4.3 |
| Hunt of the Old God (CalamityHunt) | 1.2.4（一部のテストは1.2.3） |
| Catalyst (CatalystMod) | 1.1.8 |
| Hypnos (HypnosMod) | 1.0.6 |
| CalValEX | 11.4.2 |
| InnoVault | 1.9.107 |
| Luminance | 1.0.14 |

これらのMODが更新されると、結果が変わることがあります。変更されたMODをBoss AI Choiceが制御できない場合、そこでは何も変えません。`/bossai` に表示されます。

## ベータ版で分かっている制限

- **すべてテスト用MODによる自動テストです。最初から最後までボスと戦った人は、まだいません。** テスト用MODがボスのライフを段階的に下げたので、戦闘は実際よりずっと短いものでした。
- **マルチプレイ** は、1台のWindows PC上で、専用サーバー1つとプレイヤー2人で確認しました。**未確認：** 3人以上、実際のインターネット。
- **ワールドとキャラクターのバックアップを取ってください。**
- 特殊なワールドのテストの多くは、0.5.0の前のビルドで行いました。最後の修正のあとは、影響のあるボスと旧版のEmpress of Lightだけを再テストしました。
- Infernumは、マスター、「for the worthy」、「get fixed boi」、レジェンダリーのワールドでは自分のモードをオフにします。そこではInfernumを選べません。
- マルチプレイのSkeletron：Calamityには専用のAIがありません。Calamityを選ぶとバニラのAIで戦いますが、ライフとダメージはCalamityのものです。
- The Old Duke：Calamity Overhaulのストーリーが優先されます。ストーリーが続いている間は、戦わずに話すだけだったり、去ったりすることがあります。
- InfernumのAIでは、Ceaseless Void、Storm Weaver、Signusはワールドで待っていることもあります。Calamityに変えると、待っているだけのものは去ります。SignusがProfaned Gardenに現れるのはワールドごとに1回だけで、これで使い切ることがあります。
- Call of VoidのEntropy Modeは、何を選んでも一部のボスに独自の変更を加えます。

すべてのボス、既知の問題、このMODなしでも起こること、テスト結果は [docs/BOSSES.zh-Hant.md](docs/BOSSES.zh-Hant.md) にあります（繁体字中国語のみ）。

## 問題が起きたら

[Issueを作成](https://github.com/Yurei-ai-chan/BossAIChoice/issues)し、次のことを教えてください。5つの言語のどれでも構いません。

1. `/bossai all` の出力。
2. どのボスか、何を選んだか。
3. オンにしていたモードと、ワールドの難易度。
4. Boss AI Choice、Old Fights、Calamity、Infernum、Calamity Overhaulのバージョン。
5. シングルプレイかマルチプレイか。
6. 何が起きたか、本来どうなるはずだったか。
7. `tModLoader-Logs` フォルダーの `client.log`。**先にユーザー名とすべてのIPアドレスを消してください。** 次にゲームを起動すると上書きされるので、その前にコピーしておいてください。

このMODがオンの状態で起きた問題を、他のMODの作者に報告しないでください。

## 自分でビルドする

tModLoaderと.NET 8 SDKが必要です。環境変数 `TModLoaderDir` にtModLoaderのフォルダーを設定するか、`Directory.Build.props` の隣に `local.props` を置き、`TModLoaderDir` プロパティを書いてください。そのあと次を実行します。

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Mods BossAIChoice,BossAIChoiceOldFights
```

パッケージは `dist` に出力されます。Old Fightsの前にBoss AI Choiceをビルドする必要があります。上のコマンドはその順番です。SteamワークショップのInnoVaultも必要です。InnoVaultが通常のワークショップのフォルダーにない場合は、`local.props` で `InnoVaultDir` を設定してください。

## ライセンス

[MIT](LICENSE)。アドオンにはCalamity Overhaulのコードと5つのシェーダーが含まれています。こちらもMITライセンスです：[LICENSE-CalamityOverhaul.txt](src/BossAIChoiceOldFights/LICENSE-CalamityOverhaul.txt)。

Boss AI ChoiceとOld Fightsは、Re-Logic、tModLoaderチーム、ここに挙げたMODの作者が制作したものでも、公認したものでもありません。
