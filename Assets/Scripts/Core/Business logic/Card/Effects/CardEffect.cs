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
    /// Execute the card effect when played.
    /// </summary>
    /// <param name="playedCard">The card that was just played</param>
    /// <param name="slot">The slot where the card was placed</param>
    public abstract void Execute(Card playedCard, Slot slot);
    
    /// <summary>
    /// Simulate the effect for AI calculation.
    /// </summary>
    /// <param name="playedCard">The card being simulated</param>
    /// <param name="slot">The slot being tested</param>
    /// <returns>Point value for AI evaluation</returns>
    public abstract int Simulate(Card playedCard, Slot slot);
}
