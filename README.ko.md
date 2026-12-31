# Who is it? - Boss AI Choice

**보스마다 누구의 AI를 쓸지 고릅니다. 바닐라, Calamity, Infernum, Calamity Overhaul 중에서 고를 수 있습니다 (tModLoader 모드, 베타, 비공식).** 같은 보스를 바꾸는 모드를 여러 개 쓰는 사람을 위한 모드입니다. 애드온 **Old Fights**는 Calamity Overhaul이 그 뒤에 새로 바꾼 전투 세 개를 되살립니다.

[English](README.md) · [繁體中文](README.zh-Hant.md) · [简体中文](README.zh-Hans.md) · [日本語](README.ja.md) · **한국어**

[Steam 창작마당: Boss AI Choice](https://steamcommunity.com/sharedfiles/filedetails/?id=3867016605) · [Steam 창작마당: Old Fights](https://steamcommunity.com/sharedfiles/filedetails/?id=3867021613) · [문제 신고](https://github.com/Yurei-ai-chan/BossAIChoice/issues) · [변경 기록](src/BossAIChoice/CHANGELOG.md) · [Old Fights 변경 기록](src/BossAIChoiceOldFights/CHANGELOG.md) · [라이선스](LICENSE)

이 저장소에는 모드 두 개가 있습니다. "Who is it? - Boss AI Choice (Beta)" 0.5.0과 그 애드온 "Who is it? - Old Fights (Beta)" 0.1.0입니다. 아래에서는 Boss AI Choice와 Old Fights라고 부릅니다.

## 무엇을 하나요?

- 모든 보스에 한 가지를 고르고, 다르게 할 보스만 따로 고를 수 있습니다.
- 보스는 고른 모드의 AI, 체력, 피해량을 씁니다. 다른 모드의 것은 겹치지 않습니다. 보스가 부르는 적도 선택을 따릅니다.
- **Auto**(자동)에서는 AI를 바꾸지 않습니다. 지금처럼 설치된 모드가 결정합니다.
- 두 번째 페이지 **Boss Life**에서 보스의 체력을 정합니다.
- 싱글플레이와 멀티플레이에서 모두 작동합니다.

무엇을 고르든 모드의 일반 규칙은 남습니다. 바닐라(Vanilla)를 골라도 같습니다. Calamity가 모든 월드에서 바꾸는 것(피해 감소와 일부 투사체 변경 등), 아드레날린과 대시에 대한 Infernum의 규칙, 전리품이 여기에 들어갑니다.

## 사용 방법

1. Steam 창작마당에서 [Boss AI Choice](https://steamcommunity.com/sharedfiles/filedetails/?id=3867016605)를 받아 모드 메뉴에서 켭니다.
2. 설정에서 **Whose AI Each Boss Uses** 페이지를 엽니다. 맨 위의 **All Bosses**는 따로 고르지 않은 모든 보스에 적용됩니다.
3. 고른 AI에 필요한 모드(mode)를 월드에서 켭니다. 아래 표를 보세요.
4. 보스를 부릅니다. 선택은 다음 출현부터 적용되며, 전투 중에는 바뀌지 않습니다.

| 명령어 | 하는 일 |
|---|---|
| `/bossai` | 보스가 지금 누구의 AI를 쓰는지, 적용되지 않은 선택과 그 이유, 체력이 달라진 보스를 보여 줍니다 |
| `/bossai all` | 같은 내용에 더해, Auto인 보스까지 모든 보스의 이름을 보여 줍니다 |

이 명령어는 서버 콘솔에서도 쓸 수 있습니다. 게임 내 텍스트는 영어와 중국어 간체뿐입니다.

## 어떤 보스가 있나요?

모두 46개입니다. 바닐라 19개, Calamity 27개입니다.

- **바닐라:** 대왕 슬라임(King Slime), 크툴루의 눈(Eye of Cthulhu), 세상을 먹는 자(Eater of Worlds), 크툴루의 뇌(Brain of Cthulhu), 여왕벌(Queen Bee), 스켈레트론(Skeletron), 디어클롭스(Deerclops), 월 오브 플레시(Wall of Flesh), 여왕 슬라임(Queen Slime), 쌍둥이(The Twins), 파괴자(The Destroyer), 스켈레트론 프라임(Skeletron Prime), 메크두사(Mechdusa), 플랜테라(Plantera), 골렘(Golem), 피쉬론 공작(Duke Fishron), 빛의 여제(Empress of Light), 미치광이 신도(Lunatic Cultist), 달의 군주(Moon Lord).
- **Calamity:** Desert Scourge, Crabulon, The Hive Mind, The Perforators, The Slime God, Cryogen, Aquatic Scourge, Brimstone Elemental, Calamitas Clone, Leviathan and Anahita, Astrum Aureus, The Plaguebringer Goliath, Ravager, Astrum Deus, Profaned Guardians, The Dragonfolly, Providence, Ceaseless Void, Storm Weaver, Signus, Polterghast, The Old Duke, The Devourer of Gods, Yharon, Exo Mechs(Draedon 포함), Supreme Calamitas, Primordial Wyrm.

목록에 없는 보스의 AI는 지금처럼 설치된 모드가 결정합니다. 예를 들면 Great Sand Shark입니다.

## 규칙

고를 수 있는 것과 월드에서 켜야 하는 것입니다.

| 선택 | 고를 수 있는 보스 | 필요한 것 |
|---|---|---|
| Auto(자동) | 모두 | 없음. AI를 바꾸지 않습니다 |
| Vanilla(바닐라) | 바닐라 보스 | 필요한 모드(mode) 없음 |
| Calamity | 바닐라 보스 | Revengeance Mode 또는 Boss Rush |
| Calamity | Calamity 보스 | 필요한 모드(mode) 없음 |
| Infernum | Mechdusa를 뺀 모두 | Infernum Mode |
| Calamity Overhaul | Mechdusa와 Empress of Light를 뺀 바닐라 보스 | Brutal World |
| 애드온의 옛 전투 | Skeletron Prime, Lunatic Cultist, Empress of Light | 애드온. 필요한 모드(mode) 없음 |

- 자유롭게 고르려면 Infernum Mode와 Brutal World를 둘 다 켜세요.
- 필요한 모드(mode)가 꺼져 있으면 보스는 Auto로 남습니다. `/bossai`에 표시됩니다.
- **다음 출현부터:** 이미 나와 있는 보스의 AI는 바뀌지 않습니다. Exo Mechs의 새 선택은 Draedon도 떠난 뒤에 적용됩니다.
- **Mechdusa**는 "get fixed boi" 월드에만 나옵니다. Mechdusa가 있는 동안 쌍둥이, 파괴자, 스켈레트론 프라임은 Mechdusa의 선택을 따릅니다. 따로 부르면 각자의 선택을 따릅니다.
- **멀티플레이:** 모든 플레이어에게 이 모드가 필요합니다. 서버의 설정이 모두에게 적용됩니다. 호스트만 바꿀 수 있습니다. 호스트가 없는 서버에서는 첫 번째로 들어온 플레이어가 바꿀 수 있습니다.

## Boss Life

설정의 두 번째 페이지에서 보스의 체력을 x 0.1에서 x 50까지 곱할 수 있습니다.

- AI마다, 또는 보스 하나마다 배율을 정할 수 있습니다. 보스 자신의 배율이 먼저이고, 그다음이 그 보스가 쓰는 AI의 배율입니다.
- 여기에 배율이 없으면 Calamity 자체 설정인 Boss Health Boost Percentage가 적용됩니다. 이제 Infernum의 AI를 쓰는 보스에도 적용됩니다. 아무 설정도 바꾸지 않으면 달라지는 것은 이것뿐이며, 그 설정을 쓰고 있을 때만 그렇습니다.
- 둘이 서로 곱해지는 일은 없습니다.
- 새 배율은 다음 출현부터 적용됩니다.
- 목록에 없어도 Infernum의 AI를 쓰는 보스에는 Infernum의 배율이 적용됩니다. 예를 들면 Great Sand Shark입니다.

## 애드온: Old Fights

[Who is it? - Old Fights](https://steamcommunity.com/sharedfiles/filedetails/?id=3867021613)는 Boss AI Choice의 설정에 선택지 세 개를 더합니다. **Boss AI Choice, Calamity Overhaul, InnoVault**가 필요합니다. 켜야 하는 모드(mode)는 없습니다. 멀티플레이에서는 모든 플레이어에게 필요합니다.

| 보스 | 설정에서의 이름 | 전투 내용 |
|---|---|---|
| Skeletron Prime | Overhaul (old: with the Twins) | 2026년 여름까지의 Calamity Overhaul 전투입니다. 쌍둥이를 불러 도움을 받습니다. 중간에 거대한 파괴자 둘이 화면을 가로지르고, 그동안 프로브 고리가 플레이어를 둘러싸며 좁혀 옵니다 |
| Lunatic Cultist | Overhaul (old: clones and sacrifice) | 2026년 8월까지의 Calamity Overhaul 전투입니다. 분신 사이에 숨습니다. 진짜를 맞히면 비틀거리고 그동안 방어력이 없습니다. 분신을 맞히면 반격하고, 두 번째로 틀리면 붙잡힐 수 있습니다. Phantasm Dragon이 나오기 전에 의식을 멈출 수 있습니다 |
| Empress of Light | Overhaul (old: cage and light bind) | 2026년 8월의 Calamity Overhaul 전투입니다. 제작자가 완성하기 전에 꺼 두었습니다. 찾아낸 빈 곳은 채웠지만 아직 거친 부분이 있을 수 있습니다. 빛의 우리가 플레이어를 둘러싸며 닫히고, 가운데의 문양에 붙잡힐 수 있습니다 |

알아 둘 점:

- 그림과 소리는 설치된 Calamity Overhaul의 것을 씁니다. 거기에 빠진 것이 있으면 설정에 표시되고, 보스는 Auto로 남습니다.
- Skeletron Prime은 체력이 절반이 되면 스스로 완전히 회복합니다. 그래서 전투 전체로는 표시된 체력의 약 1.5배를 깎아야 합니다. 너무 길면 Boss Life 페이지에서 체력을 낮추세요.
- 기계 보스 셋을 한꺼번에 부르지 마세요. Skeletron Prime이 나타날 때 이미 있던 쌍둥이는 전리품 없이 사라집니다.
- Lunatic Cultist의 붙잡기는 세 번 맞습니다. 방어구와 상관없이 피해는 64, 64, 84입니다. 이것으로 죽지는 않습니다.
- Empress of Light의 빛의 속박은 네 번 맞습니다. 이것으로 죽지는 않습니다. **하지만 옛 Empress가 동시에 둘 있으면, 하나에게 붙잡힌 동안 다른 하나에게 죽을 수 있습니다.**
- 낮에는 Empress of Light의 다른 모든 공격이 원래 게임처럼 한 번에 죽입니다.
- Skeletron Prime의 죽음 장면 도중에 들어온 사람에게는 장면이 최대 약 0.4초 늦게 보입니다. 이 장면은 피해를 주지 않습니다.
- 전리품은 그 월드에서 원래 나오는 것과 같습니다. 옛 전리품은 돌아오지 않았습니다.

이 전투들은 HoCha113과 Calamity Overhaul 팀이 만들었고 MIT 라이선스입니다([소스](https://github.com/HoCha113/CalamityOverhaul)). 이 애드온은 그들이 만든 것이 아닙니다. 애드온의 버그를 그들에게 신고하지 말아 주세요.

## 테스트한 버전

| 모드 | 버전 |
|---|---|
| Calamity Mod | 2.2.4 |
| Infernum Mode | 2.0.1.35 |
| Calamity Overhaul | 0.9209 |
| Wrath of the Gods (NoxusBoss) | 1.2.31 |
| Call of Void (CalamityEntropy) | 4.3 |
| Hunt of the Old God (CalamityHunt) | 1.2.4, 일부 테스트는 1.2.3 |
| Catalyst (CatalystMod) | 1.1.8 |
| Hypnos (HypnosMod) | 1.0.6 |
| CalValEX | 11.4.2 |
| InnoVault | 1.9.107 |
| Luminance | 1.0.14 |

이 모드들이 업데이트되면 결과가 달라질 수 있습니다. 바뀐 모드를 Boss AI Choice가 제어할 수 없으면 그 부분은 아무것도 바꾸지 않습니다. `/bossai`에 표시됩니다.

## 베타에서 알려진 한계

- **모든 것은 테스트용 모드로 자동 테스트했습니다. 아직 사람이 보스와 처음부터 끝까지 싸운 적은 없습니다.** 테스트용 모드가 보스의 체력을 단계적으로 낮췄기 때문에 전투가 실제보다 훨씬 짧았습니다.
- **멀티플레이**는 Windows PC 한 대에서 전용 서버 하나와 플레이어 두 명으로 테스트했습니다. **테스트하지 않은 것:** 세 명 이상, 실제 인터넷.
- **월드와 캐릭터를 백업하세요.**
- 특수 월드 테스트는 대부분 0.5.0의 이전 빌드로 했습니다. 마지막 수정 뒤에는 관련된 보스와 옛 Empress of Light만 다시 테스트했습니다.
- Infernum은 마스터, "for the worthy", "get fixed boi", 전설 난이도 월드에서 자기 모드(mode)를 끕니다. 그곳에서는 Infernum을 고를 수 없습니다.
- 멀티플레이의 Skeletron: Calamity에는 이 보스의 전용 AI가 없습니다. Calamity를 고르면 바닐라 AI로 싸우지만 체력과 피해량은 Calamity의 것입니다.
- The Old Duke: Calamity Overhaul의 이야기가 먼저입니다. 이야기가 진행되는 동안에는 싸우지 않고 말만 하거나 떠날 수 있습니다.
- Infernum의 AI에서는 Ceaseless Void, Storm Weaver, Signus가 월드에서 기다리기도 합니다. Calamity로 바꾸면 기다리기만 하던 보스는 떠납니다. Signus를 Profaned Garden에서 만나는 것은 월드마다 한 번뿐이며, 이때 그 기회가 사라질 수 있습니다.
- Call of Void의 Entropy Mode는 무엇을 고르든 일부 보스에 자체 변경을 더합니다.

모든 보스, 알려진 문제, 이 모드가 없어도 일어나는 일, 테스트 결과는 [docs/BOSSES.zh-Hant.md](docs/BOSSES.zh-Hant.md)에 있습니다(중국어 번체만).

## 문제가 생겼나요?

[이슈를 등록](https://github.com/Yurei-ai-chan/BossAIChoice/issues)하고 다음을 알려 주세요. 다섯 언어 중 어느 것으로 써도 됩니다.

1. `/bossai all`의 출력.
2. 어느 보스이고 무엇을 골랐는지.
3. 켜져 있던 모드(mode)와 월드의 난이도.
4. Boss AI Choice, Old Fights, Calamity, Infernum, Calamity Overhaul의 버전.
5. 싱글플레이인지 멀티플레이인지.
6. 무슨 일이 일어났고, 원래 어떻게 되어야 했는지.
7. `tModLoader-Logs` 폴더의 `client.log`. **먼저 사용자 이름과 모든 IP 주소를 지워 주세요.** 다음에 게임을 켜면 덮어써지므로 그 전에 복사해 두세요.

이 모드를 켠 상태에서 생긴 문제는 다른 모드의 제작자에게 신고하지 말아 주세요.

## 직접 빌드하기

tModLoader와 .NET 8 SDK가 필요합니다. 환경 변수 `TModLoaderDir`을 tModLoader 폴더로 설정하거나, `Directory.Build.props` 옆에 `local.props` 파일을 만들고 `TModLoaderDir` 속성을 적으세요. 그다음 실행하세요.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Mods BossAIChoice,BossAIChoiceOldFights
```

패키지는 `dist`에 만들어집니다. Old Fights보다 Boss AI Choice를 먼저 빌드해야 하며, 위 명령은 그 순서입니다. Steam 창작마당의 InnoVault도 필요합니다. InnoVault가 보통의 창작마당 폴더에 없으면 `local.props`에서 `InnoVaultDir`을 설정하세요.

## 라이선스

[MIT](LICENSE). 애드온에는 Calamity Overhaul의 코드와 셰이더 다섯 개가 들어 있으며, 이것도 MIT 라이선스입니다: [LICENSE-CalamityOverhaul.txt](src/BossAIChoiceOldFights/LICENSE-CalamityOverhaul.txt).

Boss AI Choice와 Old Fights는 Re-Logic, tModLoader 팀, 여기에 나온 모드의 제작자가 만들거나 보증한 모드가 아닙니다.
