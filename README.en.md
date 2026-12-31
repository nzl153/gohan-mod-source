# Son Gohan · Slay the Spire 2

[中文](README.md) · [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3860820490) · [Mod Wiki](https://nzl153.github.io/sts2-mod-wiki/)

I wanted Gohan to grow up during a run. When he's young, taking a hit can wake up his Potential and change the cards he's already holding. Between fights, the time he spends studying or training shapes the hand he starts with as an adult.

This repository contains the C# code and text for all six languages. Thanks to Pegote [ESP] for the [Spanish (Spain) translation](https://github.com/nzl153/gohan-mod-source/pull/1)!

To play, install Gohan, [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) and [Kakarot](https://steamcommunity.com/sharedfiles/filedetails/?id=3749037087) from the Workshop. Kakarot provides the Frieza encounter at the end of Act 4.

## Start with Strike

[GohanStrike.cs](GohanCode/Cards/Basic/GohanStrike.cs) fits on one screen. Find the damage variable in `CanonicalVars`, the attack in `OnPlayCard` and the upgrade in `OnUpgrade`. Search [GohanBalance.cs](GohanCode/GohanBalance.cs) for `StrikeDamage` to see the numbers.

Look for `StartingDeck` in [Gohan.cs](GohanCode/Character/Gohan.cs) to see how Strike gets into the deck. Its English text lives under `GOHANMOD-GOHAN_STRIKE` in [cards.json](Gohan/localization/eng/cards.json).

## Why does Masenko sometimes hit everyone?

[Masenko](GohanCode/Cards/Uncommon/GohanMasenko.cs) takes two target types in its constructor. The Timid face hits one enemy. The Awakened face hits all enemies. From the Cell Games onward, both faces apply Vulnerable to surviving targets after dealing damage.

Here are three useful breakpoints for following a play.

1. [GohanCardRules.ResolveDualStance](GohanCode/Cards/GohanCardRules.cs) checks for a locked face. Scholars use Timid, Fighters use Awakened, and Future Gohan takes precedence over both. If no rule locks the face, [Potential](GohanCode/Potential/PotentialPower.cs) decides.
2. [GohanDualCard.PlayFacesAsync](GohanCode/Cards/GohanDualCard.cs) runs the effect. With Double Life active, it plays the Timid face first. If that ends combat, the Awakened attack never fires.
3. [GohanMasenko.ApplyPermanentGrowth](GohanCode/Cards/Uncommon/GohanMasenko.cs) updates the card in combat and its original in the deck, `DeckVersion`. The `[SavedProperty]` on `BonusDamage` carries that increase across saves.

For a small experiment, increase `MasenkoCellVulnerable`. Check the text and the Vulnerable stacks on both faces during the Cell Games. Try the same card on Namek. Neither face should apply Vulnerable there. Look for `IsCellOrLater` in the card to see where the two cases diverge.

## Other places to explore

| Question | Follow the code |
| --- | --- |
| Why can Gohan still study after trading away his starting relic? | [Victory hook](GohanCode/Growth/GohanRunHooks.cs) → [Study reward](GohanCode/Rewards/GohanStudyReward.cs) → [Growth and route selection](GohanCode/Growth/GohanGrowth.cs) |
| How does the Boss Rush event appear outside the normal event pool? | [Act transition](GohanCode/Acts/GohanBossRushGatePatch.cs) → [Boss Rush entrance](GohanCode/Events/GohanBossRushGate.cs) |
| What happens to Gohan's form and Potential when he uses the Time Machine? | [Synchronized action](GohanCode/Future/GohanFutureEnterAction.cs) → [EnterAsync](GohanCode/Future/GohanFuture.cs) |
| Who decides whether Act 4 is available in multiplayer? | [Host settings](GohanCode/Config/GohanRunSettings.cs) → [Act generation](GohanCode/Acts/GohanActFourRunPatch.cs) |

## Build locally

Gohan v4.1.2 uses the .NET 9 SDK and Godot.NET.Sdk 4.5.1. You need the game assemblies and BaseLib to compile. Running the mod also requires Gohan's PCK and Kakarot.

| Branch | Game assemblies used for this build | Runtime dependencies |
| --- | --- | --- |
| Stable | v0.111.1 | BaseLib ≥ 3.4.8 and Kakarot ≥ 8.4.0 |
| Beta | v0.115.0 | Same as stable |

Select the branch in Steam and let it finish updating. Open PowerShell 7 in the repository root.

```powershell
$env:STS2_GAME_DIR = Read-Host 'Slay the Spire 2 installation folder'
$beta = (Read-Host 'Are you on the Beta branch? Enter y for Beta').Trim() -eq 'y'
dotnet restore GohanMod.csproj --locked-mode
if ($LASTEXITCODE -eq 0) {
    dotnet build GohanMod.csproj -c ExportRelease --no-restore "-p:Sts2Beta=$beta"
}
```

By default the project looks for a Windows installation and BaseLib in the same Steam library. For other layouts, pass `"-p:Sts2DataDir=folder containing sts2.dll"` and `"-p:BaseLibDll=full path to BaseLib.dll"` to the build command. The Beta switch selects the code path. Supply the matching assemblies for that branch.

Both branches write to `.godot/mono/temp/bin/ExportRelease/GohanMod.dll`. The build leaves your game installation untouched. Changes to translations or artwork need a separate PCK export.

[Contributing](CONTRIBUTING.md#english) · [MIT License](LICENSE) · [Rights and assets](NOTICE.md)
