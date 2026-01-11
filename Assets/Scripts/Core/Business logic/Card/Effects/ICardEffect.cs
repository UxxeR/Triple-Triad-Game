/// <summary>
/// Interface for card effects that can be executed when a card is played.
/// </summary>
public interface ICardEffect
{
    /// <summary>
    /// Execute the card effect when played.
    /// </summary>
    /// <param name="playedCard">The card that was just played</param>
    /// <param name="slot">The slot where the card was placed</param>
    void Execute(Card playedCard, Slot slot);
    
    /// <summary>
    /// Simulate the effect for AI calculation.
    /// </summary>
    /// <param name="playedCard">The card being simulated</param>
    /// <param name="slot">The slot being tested</param>
    /// <returns>Point value for AI evaluation</returns>
    int Simulate(Card playedCard, Slot slot);
}
