using UnityEngine;
using UnityEngine.Localization;

/// <summary>
/// Base class for all card effects. Inherit from this to create new effects.
/// </summary>
public abstract class CardEffect : ScriptableObject, ICardEffect
{
    [field: SerializeField] public string EffectName { get; set; }
    [field: SerializeField] public LocalizedString EffectDescriptionKey { get; set; }
    
    /// <summary>
    /// Indicates whether this effect should execute after the card attacks.
    /// Override and return true for effects that need to happen post-attack (e.g., summoning creatures).
    /// </summary>
    public virtual bool HasPostAttackEffect => false;
    
    /// <summary>
    /// Execute the card effect when played (before attack).
    /// </summary>
    /// <param name="playedCard">The card that was just played</param>
    /// <param name="slot">The slot where the card was placed</param>
    public abstract void Execute(Card playedCard, Slot slot);
    
    /// <summary>
    /// Execute the card effect after the card has attacked.
    /// Override this method for effects that need to happen post-attack.
    /// Default implementation does nothing.
    /// </summary>
    /// <param name="playedCard">The card that was just played</param>
    /// <param name="slot">The slot where the card was placed</param>
    public virtual void ExecuteAfterAttack(Card playedCard, Slot slot)
    {
        // Default implementation does nothing
        // Override in derived classes for post-attack effects
    }
    
    /// <summary>
    /// Simulate the effect for AI calculation.
    /// </summary>
    /// <param name="playedCard">The card being simulated</param>
    /// <param name="slot">The slot being tested</param>
    /// <returns>Point value for AI evaluation</returns>
    public abstract int Simulate(Card playedCard, Slot slot);
}
