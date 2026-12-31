# 孙悟饭 · Slay the Spire 2

[English](README.en.md) · [创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3860820490) · [尖塔 Mod 图鉴](https://nzl153.github.io/sts2-mod-wiki/)

我想让悟饭在爬塔的过程中长大。小时候，挨了一拳可能让他觉醒，连手里的牌都会变。战后选学习还是锻炼，又会影响他长大后拿到的牌。

这里有悟饭的 C# 源码和六种语言的文本。感谢 Pegote [ESP] 提供[西班牙语（西班牙）翻译](https://github.com/nzl153/gohan-mod-source/pull/1)！

想玩的话，请从工坊安装悟饭、[BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) 和[卡卡罗特](https://steamcommunity.com/sharedfiles/filedetails/?id=3749037087)。第四幕最后一战的弗利萨来自卡卡罗特。

## 第一次看角色 Mod，从「打击」开始

打开 [GohanStrike.cs](GohanCode/Cards/Basic/GohanStrike.cs)。`CanonicalVars` 定义伤害，`OnPlayCard` 执行攻击，`OnUpgrade` 写升级加值。基础数值可以在 [GohanBalance.cs](GohanCode/GohanBalance.cs) 里搜 `StrikeDamage`。

再去 [Gohan.cs](GohanCode/Character/Gohan.cs) 找 `StartingDeck`，看看这张牌怎么进了初始牌组。想找牌面上的中文，在 [cards.json](Gohan/localization/zhs/cards.json) 搜 `GOHANMOD-GOHAN_STRIKE`。

## 一张「魔闪光」，为什么有时能打全场？

[魔闪光](GohanCode/Cards/Uncommon/GohanMasenko.cs) 的构造函数写了两种目标。懦弱面选一个敌人，觉醒面打全体。到了沙鲁期，两个面都会在伤害结算后给存活的目标施加易伤。

想顺着一次出牌往下读，可以在这三处打断点。

1. [GohanCardRules.ResolveDualStance](GohanCode/Cards/GohanCardRules.cs) 先看路线有没有锁定牌面。学者固定懦弱面，锻炼线固定觉醒面，未来悟饭有自己的优先规则。没锁定时才看[潜力](GohanCode/Potential/PotentialPower.cs)。
2. [GohanDualCard.PlayFacesAsync](GohanCode/Cards/GohanDualCard.cs) 决定这次结算哪一面。有「双面人生」时，两面依次结算。两次攻击之间如果战斗已经结束，后半段就不用打了。
3. [GohanMasenko.ApplyPermanentGrowth](GohanCode/Cards/Uncommon/GohanMasenko.cs) 同时修改战斗里的牌和它在原牌组里的 `DeckVersion`。`BonusDamage` 带有 `[SavedProperty]`，下次读档还能拿回这个加值。

有个适合自己试的小改动。把 `MasenkoCellVulnerable` 改大一点，观察两面说明和实际施加的易伤。再开一场娜美克星阶段的战斗，那时两面都不该给易伤。要查原因，找牌里的 `IsCellOrLater`。

## 继续往哪看

| 想弄清楚的事 | 从这里读 |
| --- | --- |
| 换掉四星球帽子，为什么战后还能学习？ | [战斗结束的钩子](GohanCode/Growth/GohanRunHooks.cs) → [学习奖励](GohanCode/Rewards/GohanStudyReward.cs) → [成长与路线判定](GohanCode/Growth/GohanGrowth.cs) |
| 第四幕入口为什么不会在普通问号房出现？ | [换幕时的补丁](GohanCode/Acts/GohanBossRushGatePatch.cs) → [连战入口事件](GohanCode/Events/GohanBossRushGate.cs) |
| 变成未来悟饭时，原来的形态和潜力怎么处理？ | [时光机的同步动作](GohanCode/Future/GohanFutureEnterAction.cs) → [EnterAsync](GohanCode/Future/GohanFuture.cs) |
| 联机时谁决定这局有没有第四幕？ | [房主设置同步](GohanCode/Config/GohanRunSettings.cs) → [生成第四幕](GohanCode/Acts/GohanActFourRunPatch.cs) |

## 本地构建

v4.1.2 使用 .NET 9 SDK 和 Godot.NET.Sdk 4.5.1。编译需要本机的游戏程序集和 BaseLib。运行还需要悟饭的 PCK 和卡卡罗特。

| 游戏分支 | 编译时使用的游戏版本 | 运行依赖 |
| --- | --- | --- |
| 正式版 | v0.111.1 | BaseLib ≥ 3.4.8，Kakarot ≥ 8.4.0 |
| Beta | v0.115.0 | 同上 |

在仓库根目录打开 PowerShell 7。先在 Steam 里选好游戏分支，等更新完成，再运行下面这段。

```powershell
$env:STS2_GAME_DIR = Read-Host 'Slay the Spire 2 安装目录'
$beta = (Read-Host '当前游戏是 Beta 分支吗？是的话输入 y').Trim() -eq 'y'
dotnet restore GohanMod.csproj --locked-mode
if ($LASTEXITCODE -eq 0) {
    dotnet build GohanMod.csproj -c ExportRelease --no-restore "-p:Sts2Beta=$beta"
}
```

默认按 Windows 上同一 Steam 库的目录结构查找依赖。如果游戏程序集和 BaseLib 放在其他地方，给构建命令加上 `"-p:Sts2DataDir=包含 sts2.dll 的目录"` 和 `"-p:BaseLibDll=BaseLib.dll 的完整路径"`。`Sts2Beta` 只控制条件编译，游戏程序集要和分支对应。

两个分支都输出到 `.godot/mono/temp/bin/ExportRelease/GohanMod.dll`，不会自动安装。编译 DLL 不会更新 PCK 里的文字和图片。要在游戏里看见本地化改动，需要另行导出资源包。

[参与开发](CONTRIBUTING.md) · [MIT 许可](LICENSE) · [权利说明](NOTICE.md)
