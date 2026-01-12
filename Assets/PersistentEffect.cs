using UnityEngine;

public abstract class PersistentEffect : ScriptableObject
{
    [field: SerializeField] public string EffectName { get; set; }

    // Execute the persistent effect when triggered
    public abstract void Execute(Card playedCard, Slot slot);

    // Subscribes to specific events to trigger the Execute function
    public abstract void RegisterTrigger();

    // If card is removed/destroyed, unsubscribe from events
    public abstract void UnregisterTrigger();

}
