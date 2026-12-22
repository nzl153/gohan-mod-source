using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Character;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Cards.Ancient;

public class GohanKnowledgeIsPower()
    : GohanCard(GohanBalance.KnowledgeIsPowerCost, CardType.Power, CardRarity.Ancient, TargetType.Self), ITomeCard
{
    protected override string ArtName => "gohan_knowledge_is_power";

    public CharacterModel TomeCharacter => ModelDb.Character<Gohan>();

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<GohanGotenAttack>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<KnowledgeIsPowerPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.KnowledgeIsPowerUpgradeCost - GohanBalance.KnowledgeIsPowerCost);
    }
}
