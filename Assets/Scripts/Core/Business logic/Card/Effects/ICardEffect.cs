/// <summary>
/// Interface for card effects that can be executed when a card is played.
/// </summary>
public interface ICardEffect
{
    /// <summary>
    /// Indicates whether this effect should execute after the card attacks.
    /// </summary>
    bool HasPostAttackEffect { get; }
    
    /// <summary>
    /// Execute the card effect when played (before attack).
    /// </summary>
    /// <param name="playedCard">The card that was just played</param>
    /// <param name="slot">The slot where the card was placed</param>
    void Execute(Card playedCard, Slot slot);
    
    /// <summary>
    /// Execute the card effect after the card has attacked.
    /// </summary>
    /// <param name="playedCard">The card that was just played</param>
    /// <param name="slot">The slot where the card was placed</param>
    void ExecuteAfterAttack(Card playedCard, Slot slot);
    
    /// <summary>
    /// Simulate the effect for AI calculation.
    /// </summary>
    /// <param name="playedCard">The card being simulated</param>
    /// <param name="slot">The slot being tested</param>
    /// <returns>Point value for AI evaluation</returns>
    int Simulate(Card playedCard, Slot slot);
}
