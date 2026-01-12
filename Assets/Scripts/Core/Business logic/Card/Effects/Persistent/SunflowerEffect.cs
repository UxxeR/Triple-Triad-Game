using System;
using System.Linq;
using UnityEngine;

// Sunflower. Turn Start: Boost a random card in your hand twice.
[CreateAssetMenu(fileName = "SunflowerEffectNew", menuName = "Card/Persistent Effects/SunflowerNew", order = 0)]
public class SunflowerEffectNew : PersistentEffect
{
    [NonSerialized] private Card owner;

    public override void Execute(Card playedCard, Slot slot)
    {
        // Not used. This effect is driven by turn events.
    }

    public override void RegisterTrigger()
    {
        // "owner" is injected by Card when registering.
        if (TurnController.Instance == null)
        {
            return;
        }

        TurnController.Instance.OnTurnStarted += OnTurnStarted;
    }

    public override void UnregisterTrigger()
    {
        if (TurnController.Instance == null)
        {
            return;
        }

        TurnController.Instance.OnTurnStarted -= OnTurnStarted;
        owner = null;
    }

    public void Initialize(Card ownerCard)
    {
        owner = ownerCard;
    }

    private void OnTurnStarted(Team team)
    {
        if (owner == null || owner.Team != team)
        {
            return;
        }

        owner.FlashEffect();

        // Boost a random card in your hand twice.
        if (HandZone.Instance == null)
        {
            return;
        }

        var handCards = HandZone.Instance.Cards;
        if (handCards == null || handCards.Count == 0)
        {
            return;
        }

        int index = UnityEngine.Random.Range(0, handCards.Count);
        var target = handCards[index];
        if (target == null || target.CardData == null || target.CardData.Power == null)
        {
            return;
        }

        // Mark original base power when first buffing in hand.
        if (!target.CardData.IsBuffedInHand)
        {
            target.CardData.IsBuffedInHand = true;
            target.CardData.OriginalBasePower = target.CardData.Power.ToArray();
        }

        for (int i = 0; i < target.CardData.Power.Length; i++)
        {
            target.CardData.Power[i] = Mathf.Clamp(target.CardData.Power[i] + 2, 1, 10);
        }

        target.RefreshPowerDisplayBuffed();
    }
}
