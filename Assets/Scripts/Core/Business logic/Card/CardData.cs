using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(fileName = "Card", menuName = "Card/Create new card", order = 0)]
public class CardData : ScriptableObject, ITableElement
{
    [field: SerializeField] public string Id { get; set; }
    [field: SerializeField] public LocalizedString CardNameKey { get; set; }
    [field: SerializeField] public LocalizedString CardDescriptionKey { get; set; }
    [field: Range(0, 1)][field: SerializeField] public int EnergyCost { get; set; } = 1;
    [field: Range(-10, 10)][field: SerializeField] public int Score { get; set; } = 3;
    [field: Range(1, 10)][field: Min(1)][field: SerializeField] public int[] Power { get; set; } = new int[4];
    [field: SerializeField] public Sprite CardSprite { get; set; }
    [field: SerializeField] public ElementType ElementType { get; set; }
    [field: SerializeField] public List<CardEffect> OnPlayEffects { get; set; } = new List<CardEffect>();
    [field: SerializeField] public List<PersistentEffect> PersistentEffects { get; set; } = new List<PersistentEffect>();
    
    /// <summary>
    /// Tracks whether this card's power has been buffed in hand.
    /// Used to display green text when the card is played.
    /// </summary>
    [System.NonSerialized]
    public bool IsBuffedInHand = false;

    /// <summary>
    /// Stores the original base power values before any buffs were applied.
    /// Used to correctly display buffed cards with green text.
    /// </summary>
    [System.NonSerialized]
    public int[] OriginalBasePower;

    /// <summary>
    /// Creates a runtime copy of this CardData for use during gameplay.
    /// This prevents modifications from affecting the original ScriptableObject asset.
    /// </summary>
    /// <returns>A new runtime instance of CardData with copied values.</returns>
    public CardData CreateRuntimeCopy()
    {
        CardData copy = ScriptableObject.CreateInstance<CardData>();
        
        // Copy all fields
        copy.Id = this.Id;
        copy.CardNameKey = this.CardNameKey;
        copy.CardDescriptionKey = this.CardDescriptionKey;
        copy.EnergyCost = this.EnergyCost;
        
        // Create a new array for Power to avoid reference sharing
        copy.Power = new int[this.Power.Length];
        System.Array.Copy(this.Power, copy.Power, this.Power.Length);
        
        copy.CardSprite = this.CardSprite;
        copy.ElementType = this.ElementType;
        
        // Copy effects list (shallow copy - the CardEffect objects themselves are still shared)
        if (this.OnPlayEffects != null)
        {
            copy.OnPlayEffects = new List<CardEffect>(this.OnPlayEffects);
        }
        
        // Copy persistent effects list (shallow copy - the PersistentEffect objects themselves are still shared)
        if (this.PersistentEffects != null)
        {
            copy.PersistentEffects = new List<PersistentEffect>(this.PersistentEffects);
        }
        
        copy.IsBuffedInHand = false; // Reset for new instance
        
        // Store the original base power values (before any buffs)
        copy.OriginalBasePower = new int[this.Power.Length];
        System.Array.Copy(this.Power, copy.OriginalBasePower, this.Power.Length);
        
        return copy;
    }
}

public enum ElementType
{
    NONE = 0,
    FIRE = 1,
    ICE = 2,
    WIND = 3,
    EARTH = 4,
    WATER = 5,
    POISON = 6,
    HOLY = 7,
    LIGHTNING = 8,
    DARKNESS = 9
}