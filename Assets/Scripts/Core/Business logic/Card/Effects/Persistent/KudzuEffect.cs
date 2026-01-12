using System;
using System.Linq;
using UnityEngine;

// Kudzu. When this takes damage, boost all cards in your hand.
[CreateAssetMenu(fileName = "KudzuEffect", menuName = "Card/Persistent Effects/Kudzu", order = 0)]
public class KudzuEffect : PersistentEffect
{
    [NonSerialized] private Card owner;

    public override void Execute(Card playedCard, Slot slot)
    {
        // Not used. This effect responds to damage event.
    }

    public override void RegisterTrigger()
    {
        if (owner == null)
        {
            return;
        }

        owner.OnDamaged += OnOwnerDamaged;
    }

    public override void UnregisterTrigger()
    {
        if (owner != null)
        {
            owner.OnDamaged -= OnOwnerDamaged;
        }

        owner = null;
    }

    public void Initialize(Card ownerCard)
    {
        owner = ownerCard;
    }

    private void OnOwnerDamaged(Card damagedCard, int amount, Card source)
    {
        if (owner == null || damagedCard != owner)
        {
            return;
        }

        owner.FlashEffect();

        if (HandZone.Instance == null)
        {
            return;
        }

        var handCards = HandZone.Instance.Cards;
        if (handCards == null || handCards.Count == 0)
        {
            return;
        }

        foreach (var c in handCards)
        {
            if (c == null || c.CardData == null || c.CardData.Power == null)
            {
                continue;
            }

            if (!c.CardData.IsBuffedInHand)
            {
                c.CardData.IsBuffedInHand = true;
                c.CardData.OriginalBasePower = c.CardData.Power.ToArray();
            }

            for (int i = 0; i < c.CardData.Power.Length; i++)
            {
                c.CardData.Power[i] = Mathf.Clamp(c.CardData.Power[i] + 1, 1, 10);
            }

            c.RefreshPowerDisplayBuffed();
        }
    }
}
