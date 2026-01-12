using System;
using UnityEngine;

// Snapdragon. Turn End: Deal 1 to ALL nearby cards.
[CreateAssetMenu(fileName = "SnapdragonEffect", menuName = "Card/Persistent Effects/Snapdragon", order = 0)]
public class SnapdragonEffect : PersistentEffect
{
    [NonSerialized] private Card owner;

    public override void Execute(Card playedCard, Slot slot)
    {
        // Not used. This effect is driven by turn events.
    }

    public override void RegisterTrigger()
    {
        if (TurnController.Instance == null)
        {
            return;
        }

        TurnController.Instance.OnTurnEnded += OnTurnEnded;
    }

    public override void UnregisterTrigger()
    {
        if (TurnController.Instance == null)
        {
            return;
        }

        TurnController.Instance.OnTurnEnded -= OnTurnEnded;
        owner = null;
    }

    public void Initialize(Card ownerCard)
    {
        owner = ownerCard;
    }

    private void OnTurnEnded(Team team)
    {
        if (owner == null || !owner.Placed || owner.Team != team)
        {
            return;
        }

        owner.FlashEffect();

        // Nearby = orthogonally adjacent.
        for (int i = 0; i < 4; i++)
        {
            Card neighbor = owner.GetAdjacentCard(i);
            if (neighbor != null && neighbor.Placed)
            {
                neighbor.FlashEffect();
                neighbor.Deal(1, owner);
            }
        }
    }
}
