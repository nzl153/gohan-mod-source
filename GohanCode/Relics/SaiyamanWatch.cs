using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Relics;

/// <summary>赛亚超人手表：每场战斗第一次切换懦弱 / 觉醒时抽牌。</summary>
public sealed class SaiyamanWatch : GohanRelic, IStanceChangeListener
{
    private bool _usedThisCombat;

    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override string ArtName => "saiyaman_watch";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(GohanBalance.SaiyamanWatchDraw)];

    public override Task BeforeCombatStart()
    {
        _usedThisCombat = false;
        return Task.CompletedTask;
    }

    public async Task OnStanceChangedAsync(PlayerChoiceContext choiceContext, GohanStance oldStance, GohanStance newStance)
    {
        if (_usedThisCombat || oldStance == newStance || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        _usedThisCombat = true;
        Flash();
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }
}
