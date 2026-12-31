# Who is it? - Boss AI Choice

**替每個頭目挑一套 AI：原版、災厄、煉獄或災厄大修（tModLoader 模組，測試版，非官方）。** 適合同時裝了好幾個會改頭目的模組的玩家。附屬模組 **Old Fights** 找回三場災厄大修後來換掉的戰鬥。

[English](README.md) · **繁體中文** · [简体中文](README.zh-Hans.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

[Steam 工作坊：Boss AI Choice](https://steamcommunity.com/sharedfiles/filedetails/?id=3867016605) · [Steam 工作坊：Old Fights](https://steamcommunity.com/sharedfiles/filedetails/?id=3867021613) · [回報問題](https://github.com/Yurei-ai-chan/BossAIChoice/issues) · [更新紀錄](src/BossAIChoice/CHANGELOG.md) · [Old Fights 更新紀錄](src/BossAIChoiceOldFights/CHANGELOG.md) · [授權](LICENSE)

這個 repo 裡有兩個模組：「Who is it? - Boss AI Choice (Beta)」0.5.0，和它的附屬模組「Who is it? - Old Fights (Beta)」0.1.0。以下簡稱 Boss AI Choice 和 Old Fights。

## 做什麼

- 可以替所有頭目設同一個選擇，再替個別頭目另外選。
- 頭目的 AI、生命和傷害都照你選的那個模組，不再混進其他模組的。頭目叫來的敵人也跟著選擇走。
- 選**自動**（Auto）時不改 AI，由你的模組照常決定。
- 第二頁**頭目血量**（Boss Life）可以調頭目的血量。
- 單人和多人模式都能用。

不管選什麼，模組的通用規則都還在，選原版也一樣：災厄在每個世界都有的改動（例如傷害減免和少數彈幕的改動）、煉獄對腎上腺素和衝刺的規則，以及掉落物。

## 怎麼用

1. 在 Steam 工作坊訂閱 [Boss AI Choice](https://steamcommunity.com/sharedfiles/filedetails/?id=3867016605)，然後在模組選單裡啟用。
2. 打開它的設定，進入 **Whose AI Each Boss Uses**（每個頭目用誰的 AI）那一頁。最上面的 **All Bosses**（所有頭目）用在沒有另外選的每個頭目。
3. 開啟你的選擇需要的模式，請看下面的表。
4. 召喚頭目。選擇從下一次出場開始算，不會在打到一半時改變。

| 指令 | 作用 |
|---|---|
| `/bossai` | 顯示頭目現在用誰的 AI、哪些選擇沒有生效和原因，以及哪些頭目的血量有變 |
| `/bossai all` | 同上，並列出每個頭目，包括選自動的 |

這個指令在伺服器主控台也能用。遊戲內的文字只有英文和簡體中文。

## 有哪些頭目

共 46 個頭目：原版 19 個，災厄 27 個。

- **原版：** 史萊姆王、克蘇魯之眼、世界吞噬者、克蘇魯之腦、女王蜂、骷髏王、獨眼巨鹿、血肉牆、史萊姆皇后、雙子魔眼、毀滅者、機械骷髏王、機械三王合體（Mechdusa）、世紀之花、石巨人、豬龍魚公爵、光之女皇、拜月教邪教徒、月亮領主。
- **災厄：** 荒漠災蟲、菌生蟹、腐巢意志、血肉宿主、史萊姆之神、極地之靈、淵海災蟲、硫磺火元素、災厄之影、利維坦和阿娜希塔、白金星艦、瘟疫使者歌莉婭、毀滅魔像、星神遊龍、褻瀆守衛、癡愚金龍、褻瀆天神普羅維登斯、無盡虛空、風暴編織者、西格納斯、噬魂幽花、硫海遺爵、神明吞噬者、犽戎、星流巨械和嘉登、至尊災厄、始源妖龍。

不在表上的頭目，AI 照你的模組決定，例如旱海狂鯊。

## 規則

能選什麼，以及世界裡要開什麼：

| 選擇 | 哪些頭目能選 | 需要什麼 |
|---|---|---|
| 自動（Auto） | 全部 | 不用。AI 不改 |
| 原版（Vanilla） | 原版頭目 | 不用開模式 |
| 災厄（Calamity） | 原版頭目 | 復仇模式或 Boss Rush |
| 災厄（Calamity） | 災厄頭目 | 不用開模式 |
| 煉獄（Infernum） | 機械三王合體以外的全部 | 煉獄模式 |
| 災厄大修（Calamity Overhaul） | 機械三王合體和光之女皇以外的原版頭目 | 殘酷世界 |
| 附屬模組的舊版戰鬥 | 機械骷髏王、拜月教邪教徒、光之女皇 | 附屬模組。不用開模式 |

- 想自由選擇，請同時開啟煉獄模式和殘酷世界。
- 模式沒開時，頭目照「自動」處理，`/bossai` 會說明。
- **下一次出場才算：** 已經在場的頭目，AI 不變。星流巨械要等嘉登也離開後，新的選擇才會生效。
- **機械三王合體**只在天頂世界（get fixed boi）出現。她在場時，雙子魔眼、毀滅者和機械骷髏王都照她的選擇。分開召喚時，各照各的。
- **多人模式：** 每個玩家都要裝這個模組。以伺服器的設定為準，對所有人都有效。只有房主能改；沒有房主的伺服器，由第一個進來的玩家改。

## 頭目血量

設定的第二頁（Boss Life）可以調頭目的血量倍數，從 0.1 倍到 50 倍。

- 可以替每套 AI 設倍數，也可以替單一頭目設。先看頭目自己的倍數，再看牠所用 AI 的倍數。
- 這裡沒有設倍數時，就看災厄自己的設定「Boss生命值百分比強化」（Boss Health Boost Percentage），現在對用煉獄 AI 的頭目也有效。如果你什麼設定都不動，這是唯一的改變，而且只有在你用了那項設定時才會有。
- 兩者不會相乘。
- 新的倍數從下一次出場開始算。
- 不在表上但用煉獄 AI 的頭目，也用煉獄的倍數，例如旱海狂鯊。

## 附屬模組：Old Fights

[Who is it? - Old Fights](https://steamcommunity.com/sharedfiles/filedetails/?id=3867021613) 在 Boss AI Choice 的設定裡多加三個選項。它需要 **Boss AI Choice、災厄大修（Calamity Overhaul）和 InnoVault**。這些選項不用開任何模式。多人模式裡，每個玩家都要裝。

| 頭目 | 設定裡的選項 | 戰鬥內容 |
|---|---|---|
| 機械骷髏王 | Overhaul (old: with the Twins)<br>大修（舊版：帶雙子魔眼） | 災厄大修 2026 年夏天以前的版本。他會叫雙子魔眼來幫忙，中途還有兩條巨大的毀滅者橫越畫面，同時一圈探測器向你收攏 |
| 拜月教邪教徒 | Overhaul (old: clones and sacrifice)<br>大修（舊版：分身與獻祭） | 災厄大修 2026 年 8 月以前的版本。他混在分身裡。打中本尊，他會踉蹌一陣，這時沒有防禦；打中分身，分身會反擊，再打錯一次就可能被他抓住。你可以在幻影弓龍出現前打斷他的儀式 |
| 光之女皇 | Overhaul (old: cage and light bind)<br>大修（舊版：光籠與光縛） | 災厄大修 2026 年 8 月時的版本。作者還沒做完就把它關掉了。我們補上了找到的缺漏，但可能還是有粗糙的地方。光籠會把你圍住，中央的法印可能會抓住你 |

請先知道：

- 圖片和聲音來自你裝的災厄大修。如果那裡少了什麼，選項上會說明，頭目照「自動」處理。
- 機械骷髏王的血量掉到一半後會完全修復自己，所以整場大約要打掉顯示血量的一倍半。覺得太久的話，可以在「頭目血量」那一頁調低。
- 不要同時召喚機械三王。機械骷髏王出現時，已經在場的雙子魔眼會直接消失，也沒有掉落物。
- 拜月教邪教徒的抓取會打三下，傷害是 64、64 和 84，不管護甲多少。它不會打死人。
- 光之女皇的光縛會打四下，不會打死人。**同時有兩個舊版光之女皇時，你被其中一個抓住的期間，另一個可能會打死你。**
- 白天時，光之女皇的其他攻擊每一下都會致死，和原版一樣。
- 在機械骷髏王的死亡過場中才加入的人，看到的過場最多會慢約 0.4 秒。過場不會傷人。
- 掉落物和你世界裡原本的一樣，舊版的掉落物沒有加回來。

這三場戰鬥由 HoCha113 和災厄大修團隊製作，採用 MIT 授權（[原始碼](https://github.com/HoCha113/CalamityOverhaul)）。這個附屬模組不是他們做的，請不要向他們回報它的問題。

## 測試過的版本

| 模組 | 版本 |
|---|---|
| Calamity Mod | 2.2.4 |
| Infernum Mode | 2.0.1.35 |
| Calamity Overhaul | 0.9209 |
| Wrath of the Gods (NoxusBoss) | 1.2.31 |
| Call of Void (CalamityEntropy) | 4.3 |
| Hunt of the Old God (CalamityHunt) | 1.2.4，部分測試用 1.2.3 |
| Catalyst (CatalystMod) | 1.1.8 |
| Hypnos (HypnosMod) | 1.0.6 |
| CalValEX | 11.4.2 |
| InnoVault | 1.9.107 |
| Luminance | 1.0.14 |

這些模組更新後，結果可能不一樣。如果 Boss AI Choice 無法控制某個更新過的模組，它在那裡就什麼都不改，`/bossai` 會說明。

## 測試版的已知限制

- **全部都是用測試模組自動測的，還沒有真人從頭到尾打過任何一個頭目。** 測試模組會分段調低頭目的血量，所以比真的打短很多。
- **多人模式**只用一台專用伺服器和兩位玩家，在同一台 Windows 電腦上測過。**沒測過：** 三人以上、真正的網際網路。
- **請備份你的世界和角色。**
- 特殊世界的測試大多是用 0.5.0 較早的建置做的。最後一次修正後，只重測了受影響的頭目和舊版光之女皇。
- 煉獄在大師、for the worthy、天頂（get fixed boi）和傳奇難度的世界會關掉自己的模式，所以那裡選不了煉獄。
- 多人模式的骷髏王：災厄在那裡沒有他的 AI。選災厄時，他用原版的 AI，但生命和傷害是災厄的。
- 硫海遺爵：災厄大修的劇情優先。劇情進行時，他可能只說話或離開，不跟你打。
- 用煉獄的 AI 時，無盡虛空、風暴編織者和西格納斯平常也會在世界裡等著。改選災厄後，只是在等的那一隻會離開。西格納斯在褻瀆花園的相遇，每個世界只有一次，可能會因此用掉。
- Call of Void 的 Entropy Mode 會替部分頭目加上自己的改動，不管你選什麼。

每個頭目、所有已知問題、不裝這個模組也會發生的事，以及測試結果，都在 [docs/BOSSES.zh-Hant.md](docs/BOSSES.zh-Hant.md)。

## 遇到問題？

請[開一個 Issue](https://github.com/Yurei-ai-chan/BossAIChoice/issues)，五種語言都可以，並告訴我們：

1. `/bossai all` 的輸出。
2. 哪個頭目，你替牠選了什麼。
3. 開了哪些模式，世界是什麼難度。
4. Boss AI Choice、Old Fights、災厄、煉獄和災厄大修的版本。
5. 單人還是多人模式。
6. 發生了什麼事，你原本預期會怎樣。
7. `tModLoader-Logs` 資料夾裡的 `client.log`。**請先刪掉使用者名稱和所有 IP 位址。** 下次啟動遊戲時它會被覆寫，所以請先複製一份。

這個模組開著的時候，請不要向其他模組的作者回報問題。

## 自己建置

你需要 tModLoader 和 .NET 8 SDK。把環境變數 `TModLoaderDir` 設成 tModLoader 的資料夾，或在 `Directory.Build.props` 旁邊放一個 `local.props` 檔案，裡面寫 `TModLoaderDir` 屬性。然後執行：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Mods BossAIChoice,BossAIChoiceOldFights
```

打包好的檔案會放在 `dist`。Old Fights 要等 Boss AI Choice 先建置好，上面的指令就是這個順序。它還需要 Steam 工作坊的 InnoVault。如果 InnoVault 不在平常的工作坊資料夾，請在 `local.props` 裡設定 `InnoVaultDir`。

## 授權

[MIT](LICENSE)。附屬模組含有災厄大修的程式碼和五個著色器，同樣採用 MIT 授權：[LICENSE-CalamityOverhaul.txt](src/BossAIChoiceOldFights/LICENSE-CalamityOverhaul.txt)。

Boss AI Choice 和 Old Fights 不是由 Re-Logic、tModLoader 團隊或這裡提到的模組作者製作，也沒有得到他們的背書。
