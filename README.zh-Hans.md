# Who is it? - Boss AI Choice

**为每个 Boss 单独选择使用谁的 AI：原版、灾厄、炼狱或灾厄大修（tModLoader 模组，测试版，非官方）。** 适合同时装了好几个会改 Boss 的模组的玩家。附属模组 **Old Fights** 找回三场灾厄大修后来换掉的战斗。

[English](README.md) · [繁體中文](README.zh-Hant.md) · **简体中文** · [日本語](README.ja.md) · [한국어](README.ko.md)

[Steam 创意工坊：Boss AI Choice](https://steamcommunity.com/sharedfiles/filedetails/?id=3867016605) · [Steam 创意工坊：Old Fights](https://steamcommunity.com/sharedfiles/filedetails/?id=3867021613) · [反馈问题](https://github.com/Yurei-ai-chan/BossAIChoice/issues) · [更新日志](src/BossAIChoice/CHANGELOG.md) · [Old Fights 更新日志](src/BossAIChoiceOldFights/CHANGELOG.md) · [许可证](LICENSE)

这个仓库里有两个模组：“Who is it? - Boss AI Choice (Beta)” 0.5.0，和它的附属模组“Who is it? - Old Fights (Beta)” 0.1.0。以下简称 Boss AI Choice 和 Old Fights。

## 做什么

- 可以为所有 Boss 设置同一个选择，再为个别 Boss 单独选择。
- Boss 的 AI、生命和伤害都以你选的模组为准，不再叠加其他模组的。Boss 召唤的敌人也跟随这个选择。
- 选**自动**时不改 AI，由你的模组照常决定。
- 第二页 **Boss 血量**可以设置 Boss 的血量倍数。
- 单人和多人游戏都能用。

不管选什么，模组的通用规则仍然有效，选原版也一样：灾厄在每个世界都有的改动（例如伤害减免和少数弹幕改动），炼狱对肾上腺素和冲刺的规则，以及掉落物。

## 怎么用

1. 在 Steam 创意工坊订阅 [Boss AI Choice](https://steamcommunity.com/sharedfiles/filedetails/?id=3867016605)，然后在模组菜单里启用。
2. 打开它的设置，进入 **Boss 使用谁的 AI** 页面。最上面的**所有 Boss** 用于没有单独选择的每个 Boss。
3. 开启你的选择需要的模式，请看下面的表。
4. 召唤 Boss。选择从下一次召唤开始生效，不会在战斗中途改变。

| 指令 | 作用 |
|---|---|
| `/bossai` | 显示 Boss 正在用谁的 AI、哪些选择不生效和原因，以及哪些 Boss 的血量有变化 |
| `/bossai all` | 同上，并列出每个 Boss，包括选自动的 |

这个指令在服务器控制台也能用。游戏内的文字只有英文和简体中文。

## 有哪些 Boss

共 46 个 Boss：原版 19 个，灾厄 27 个。

- **原版：** 史莱姆王、克苏鲁之眼、世界吞噬怪、克苏鲁之脑、蜂王、骷髅王、独眼巨鹿、血肉墙、史莱姆皇后、双子魔眼、毁灭者、机械骷髅王、机械美杜莎（Mechdusa）、世纪之花、石巨人、猪龙鱼公爵、光之女皇、拜月教邪教徒、月亮领主。
- **灾厄：** 荒漠灾虫、菌生蟹、腐巢意志、血肉宿主、史莱姆之神、极地之灵、渊海灾虫、硫磺火元素、灾厄之影、利维坦和阿娜希塔、白金星舰、瘟疫使者歌莉娅、毁灭魔像、星神游龙、亵渎守卫、痴愚金龙、亵渎天神普罗维登斯、无尽虚空、风暴编织者、西格纳斯、噬魂幽花、硫海遗爵、神明吞噬者、犽戎、星流巨械和嘉登、至尊灾厄、始源妖龙。

设置里没有的 Boss，AI 照常由你的模组决定，例如旱海狂鲨。

## 规则

能选什么，以及世界里要开启什么：

| 选择 | 哪些 Boss 能选 | 需要什么 |
|---|---|---|
| 自动 | 全部 | 不需要。AI 不改 |
| 原版 | 原版 Boss | 不需要模式 |
| 灾厄 | 原版 Boss | 复仇模式或 Boss Rush |
| 灾厄 | 灾厄的 Boss | 不需要模式 |
| 炼狱 | 机械美杜莎以外的全部 | 炼狱模式 |
| 灾厄大修 | 机械美杜莎和光之女皇以外的原版 Boss | 残酷世界 |
| 附属模组的旧版战斗 | 机械骷髅王、拜月教邪教徒、光之女皇 | 附属模组。不需要模式 |

- 想自由选择，请同时开启炼狱模式和残酷世界。
- 模式没有开启时，Boss 保持自动，`/bossai` 会说明。
- **从下一次召唤开始：** 已经在场的 Boss，AI 不变。星流巨械要等嘉登也离开之后，新的选择才会生效。
- **机械美杜莎**只在“get fixed boi”种子的世界里出现。她在场时，双子魔眼、毁灭者和机械骷髅王都以她的选择为准。单独召唤时，各用各的选择。
- **多人游戏：** 所有玩家都要安装本模组。以服务器的设置为准，对所有玩家生效。只有房主可以更改；服务器没有房主时，由第一个加入的玩家更改。

## Boss 血量

设置的第二页可以调整 Boss 的血量倍数，从 x 0.1 到 x 50。

- 可以按 AI 设置，也可以为单个 Boss 设置。先看 Boss 自己的倍数，再看它所用 AI 的倍数。
- 这里没有设置倍数时，灾厄自己的设置“Boss生命值百分比强化”有效，现在对使用炼狱 AI 的 Boss 也有效。如果你什么设置都不动，这是唯一的改变，而且只有在你用了那项设置时才会有。
- 两者不会相乘。
- 新的倍数从下一次召唤开始生效。
- 设置里没有、但使用炼狱 AI 的 Boss 也用炼狱的倍数，例如旱海狂鲨。

## 附属模组：Old Fights

[Who is it? - Old Fights](https://steamcommunity.com/sharedfiles/filedetails/?id=3867021613) 在 Boss AI Choice 的设置里增加三个选项。它需要 **Boss AI Choice、灾厄大修（Calamity Overhaul）和 InnoVault**。这些选项不需要开启任何模式。多人游戏中所有玩家都要安装。

| Boss | 设置里的选项 | 战斗内容 |
|---|---|---|
| 机械骷髅王 | 大修（旧版：带双子魔眼） | 灾厄大修 2026 年夏天以前的版本。他会召唤双子魔眼助战，中途还有两条巨大的毁灭者横穿屏幕，同时一圈探测怪向你收拢 |
| 拜月教邪教徒 | 大修（旧版：分身与献祭） | 灾厄大修 2026 年 8 月以前的版本。他会混在分身里。打中真身，他会踉跄一阵，期间没有防御；打中分身，分身会反击，再打错一次就可能被他抓住。你可以在幻影弓龙出现之前打断他的仪式 |
| 光之女皇 | 大修（旧版：光笼与光缚） | 灾厄大修 2026 年 8 月时的版本。作者还没做完就把它停用了。我们补上了找到的缺漏，但有些地方可能仍然粗糙。光笼会把你围住，中央的法印可能会抓住你 |

请先知道：

- 图片和声音来自你安装的灾厄大修。如果那里缺少了什么，设置里会说明，这个 Boss 保持自动。
- 机械骷髅王的生命值降到一半后会完全修复自己，所以整场战斗大约要打掉显示生命值的一倍半。如果觉得太久，可以在“Boss 血量”页面调低。
- 不要同时召唤机械三王。机械骷髅王出现时，已经在场的双子魔眼会直接消失，也没有掉落物。
- 拜月教邪教徒抓住你时会造成三次伤害，分别为 64、64 和 84，不受护甲影响，也不会致死。
- 光之女皇的光缚会打四下，不会致死。**同时有两个旧版光之女皇时，你被其中一个抓住的期间，另一个可能会打死你。**
- 白天时，光之女皇的其他每次命中都会致死，与原版相同。
- 在机械骷髅王的死亡过场中才加入的人，看到的过场最多会慢约 0.4 秒。过场不会造成伤害。
- 掉落物与你的世界里原本的一样，旧版的掉落物没有加回来。

这三场战斗由 HoCha113 和灾厄大修团队制作，采用 MIT 许可证（[源代码](https://github.com/HoCha113/CalamityOverhaul)）。本附属模组不是他们做的，有问题请不要向他们反馈。

## 测试过的版本

| 模组 | 版本 |
|---|---|
| Calamity Mod | 2.2.4 |
| Infernum Mode | 2.0.1.35 |
| Calamity Overhaul | 0.9209 |
| Wrath of the Gods (NoxusBoss) | 1.2.31 |
| Call of Void (CalamityEntropy) | 4.3 |
| Hunt of the Old God (CalamityHunt) | 1.2.4，部分测试用 1.2.3 |
| Catalyst (CatalystMod) | 1.1.8 |
| Hypnos (HypnosMod) | 1.0.6 |
| CalValEX | 11.4.2 |
| InnoVault | 1.9.107 |
| Luminance | 1.0.14 |

这些模组更新后，结果可能不一样。如果 Boss AI Choice 无法控制某个更新过的模组，它在那里就什么都不改，`/bossai` 会说明。

## 测试版的已知限制

- **全部都是用测试模组自动测试的，还没有真人从头到尾打过任何一个 Boss。** 测试模组会分段调低 Boss 的血量，所以比真正的战斗短很多。
- **多人游戏**只用一台专用服务器和两位玩家，在同一台 Windows 电脑上测过。**没测过：** 三人以上、真正的互联网。
- **请备份你的世界和角色。**
- 特殊世界的测试大多是用 0.5.0 较早的构建做的。最后一次修正之后，只重新测试了受影响的 Boss 和旧版光之女皇。
- 炼狱在大师、for the worthy、“get fixed boi”和传奇难度的世界里会关闭自己的模式，所以那里不能选炼狱。
- 多人游戏中的骷髅王：灾厄在那里没有他自己的 AI。选择灾厄时，他使用原版的 AI，但保留灾厄的生命和伤害。
- 硫海遗爵：灾厄大修的剧情优先。剧情进行期间，他可能只对话或离开，而不战斗。
- 使用炼狱的 AI 时，无尽虚空、风暴编织者和西格纳斯平时也会在世界里等待。改选灾厄后，只是在等待的那一只会离开。西格纳斯在亵渎花园里的相遇，每个世界只有一次，可能会因此用掉。
- Call of Void 的 Entropy Mode 会给部分 Boss 加上自己的改动，不管你选什么。

每个 Boss、所有已知问题、不装本模组也会发生的事，以及测试结果，都在 [docs/BOSSES.zh-Hant.md](docs/BOSSES.zh-Hant.md)（只有繁体中文）。

## 遇到问题？

请[提交一个 Issue](https://github.com/Yurei-ai-chan/BossAIChoice/issues)，五种语言都可以，并告诉我们：

1. `/bossai all` 的输出。
2. 哪个 Boss，你为它选了什么。
3. 开启了哪些模式，世界是什么难度。
4. Boss AI Choice、Old Fights、灾厄、炼狱和灾厄大修的版本。
5. 单人还是多人游戏。
6. 发生了什么事，你原本预期会怎样。
7. `tModLoader-Logs` 文件夹里的 `client.log`。**请先删掉用户名和所有 IP 地址。** 下次启动游戏时它会被覆盖，所以请先复制一份。

本模组开着的时候，请不要向其他模组的作者反馈问题。

## 自己构建

你需要 tModLoader 和 .NET 8 SDK。把环境变量 `TModLoaderDir` 设为 tModLoader 的文件夹，或在 `Directory.Build.props` 旁边放一个 `local.props` 文件，里面写 `TModLoaderDir` 属性。然后运行：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Mods BossAIChoice,BossAIChoiceOldFights
```

打包好的文件会放在 `dist`。Old Fights 要等 Boss AI Choice 先构建好，上面的命令就是这个顺序。它还需要 Steam 创意工坊的 InnoVault。如果 InnoVault 不在通常的创意工坊文件夹，请在 `local.props` 里设置 `InnoVaultDir`。

## 许可证

[MIT](LICENSE)。附属模组含有灾厄大修的代码和五个着色器，同样采用 MIT 许可证：[LICENSE-CalamityOverhaul.txt](src/BossAIChoiceOldFights/LICENSE-CalamityOverhaul.txt)。

Boss AI Choice 和 Old Fights 不是由 Re-Logic、tModLoader 团队或这里提到的模组作者制作，也没有得到他们的认可。
