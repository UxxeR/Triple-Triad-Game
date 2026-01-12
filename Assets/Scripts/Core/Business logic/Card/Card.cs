using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class Card : MonoBehaviour, IBeginDragHandler, IEndDragHandler, IDragHandler, IPointerClickHandler
{
    [SerializeField] private SpriteRenderer background;
    [SerializeField] private SpriteRenderer cardSprite;
    [SerializeField] private SpriteRenderer elementSprite;
    [SerializeField] private SpriteRenderer frameSprite;
    [SerializeField] private Side[] sides = new Side[4];
    [SerializeField] private TMP_Text effectIndicatorText;
    public Vector3 startPosition;
    private Vector3 offsetToMouse;
    private float zDistanceToCamera;
    [field: SerializeField] public Team Team { get; set; }
    [field: SerializeField] public Power Power { get; set; } = Power.NORMAL;
    [field: SerializeField] public int Score { get; set; }
    [field: SerializeField] public CardData CardData { get; set; }
    [field: SerializeField] public int[] OriginalPower { get; set; }
    [field: SerializeField] public bool Placed { get; set; } = false;
    [field: SerializeField] public bool Dragging { get; set; } = false;

    [Header("Effect VFX")]
    [SerializeField] private float effectFlashDuration = 0.12f;
    [SerializeField] private Color effectFlashColor = new Color(1f, 1f, 1f, 0.65f);

    private Coroutine flashRoutine;

    // Stable flash implementation: an overlay renderer that does not modify base renderer colors.
    [NonSerialized] private SpriteRenderer flashOverlay;

    /// <summary>
    /// Fired when this card takes damage (i.e., its power is reduced).
    /// Params: (this card, amount, source)
    /// </summary>
    public event Action<Card, int, Card> OnDamaged;

    /// <summary>
    /// Active persistent effects registered by this card.
    /// These effects remain active while the card is on the board.
    /// </summary>
    private List<PersistentEffect> activePersistentEffects = new List<PersistentEffect>();

    /// <summary>
    /// Reference to the slot where this card is placed.
    /// Used for persistent effect context.
    /// </summary>
    private Slot currentSlot;

    /// <summary>
    /// First method that will be called when a script is enabled. Only called once.
    /// </summary>
    private void Awake()
    {
        startPosition = transform.position;
    }

    private void EnsureFlashOverlay()
    {
        if (flashOverlay != null)
        {
            SyncFlashOverlayToBackground();
            return;
        }

        if (background == null)
        {
            return;
        }

        GameObject overlayObj = new GameObject("FlashOverlay");
        overlayObj.transform.SetParent(background.transform, false);
        overlayObj.transform.localPosition = Vector3.zero;
        overlayObj.transform.localRotation = Quaternion.identity;
        overlayObj.transform.localScale = Vector3.one;

        flashOverlay = overlayObj.AddComponent<SpriteRenderer>();
        flashOverlay.sprite = background.sprite;
        flashOverlay.sortingLayerID = background.sortingLayerID;
        flashOverlay.sortingOrder = background.sortingOrder + 1000;
        flashOverlay.color = new Color(effectFlashColor.r, effectFlashColor.g, effectFlashColor.b, 0f);
        flashOverlay.enabled = false;

        SyncFlashOverlayToBackground();
    }

    private void SyncFlashOverlayToBackground()
    {
        if (flashOverlay == null || background == null)
        {
            return;
        }

        // Make sure overlay uses the same sprite and transform scale as the background.
        flashOverlay.sprite = background.sprite;

        // If background has been resized (Draw Mode = Sliced/Tiled), copy size too.
        flashOverlay.drawMode = background.drawMode;
        flashOverlay.size = background.size;

        // Match local transform.
        flashOverlay.transform.localPosition = Vector3.zero;
        flashOverlay.transform.localRotation = Quaternion.identity;
        flashOverlay.transform.localScale = Vector3.one;
    }

    /// <summary>
    /// Start is called on the frame when a script is enabled just before any of the Update methods are called the first time. Only called once.
    /// </summary>
    private void Start()
    {

        Score = CardData.Score;

        // Store original power (use OriginalBasePower if card was buffed in hand)
        if (CardData.IsBuffedInHand && CardData.OriginalBasePower != null)
        {
            OriginalPower = CardData.OriginalBasePower;
        }
        else
        {
            OriginalPower = CardData.Power;
        }

        // Check if card was buffed in hand and show green text if so
        if (CardData.IsBuffedInHand)
        {
            UpdatePowerText(Power.INCREASED);
        }
        else
        {
            UpdatePowerText(Power.NORMAL);
        }

        UpdateTeam(this.Team);
        background.sprite = CardData.CardSprite;
        elementSprite.sprite = Resources.Load<Sprite>($"Sprites/Elements/{CardData.ElementType}");
        UpdateEffectIndicator();

        // Overlay must match final background sprite.
        EnsureFlashOverlay();
        SyncFlashOverlayToBackground();
    }

    /// <summary>
    /// Update the layers that can be interacted.
    /// </summary>
    /// <param name="layer">The layers should be writed using bitwise.</param>
    public void UpdateRaycast(LayerMask layer)
    {
        GameController.Instance.UpdateRaycastPhysics(layer);
    }

    /// <summary>
    /// Update the team of a selected card.
    /// </summary>
    /// <param name="team">Card's new team.</param>
    public void UpdateTeam(Team team)
    {
        this.Team = team;
        if (frameSprite == null)
        {
            return;
        }
        this.frameSprite.color = GenericAttribute.GetAttribute<CustomColorAttribute>(team).HexadecimalToRGBColor();

        for (int i = 0; i < sides.Length; i++)
        {
            this.sides[i].Background.color = GenericAttribute.GetAttribute<CustomColorAttribute>(team).HexadecimalToRGBColor();
        }
    }

    /// <summary>
    /// Update the order in layer of the sprite renderer components of a card so it will be in front or behind other elements in the scene.
    /// </summary>
    /// <param name="layer">New layer number that will be summed.</param>
    public void UpdateOrderInLayer(int layer)
    {
        background.sortingOrder += layer;
        cardSprite.sortingOrder += layer;
        elementSprite.sortingOrder += layer;
        frameSprite.sortingOrder += layer;

        foreach (Side side in sides)
        {
            side.Background.sortingOrder += layer;
            side.Frame.sortingOrder += layer;
            side.PowerText.GetComponent<MeshRenderer>().sortingOrder += layer;
        }

        if (effectIndicatorText != null)
        {
            effectIndicatorText.GetComponent<MeshRenderer>().sortingOrder += layer;
        }
    }

    /// <summary>
    /// Card will attack the adjacent cards and conquer them if their power side is lesser than yours, apply plus, same, same wall and combo rules.
    /// </summary>
    /// <param name="isCombo">Especify if the attack is from the main card (combo = false) or if the attack is from an adjacent card (combo = true).</param>
    public void Attack(bool isCombo = false)
    {
        Debug.Log("Attacking from card: " + CardData.CardNameKey + " | Is Combo: " + isCombo);
        int powerIndex = 0;
        bool activeRule = false;
        List<Card> capturedCards = new List<Card>();
        List<KeyValuePair<Card, bool>> sameRuleCards = new List<KeyValuePair<Card, bool>>();
        List<KeyValuePair<Card, int>> plusRuleCards = new List<KeyValuePair<Card, int>>();

        for (int i = 0; i < sides.Length; i++)
        {
            //Getting opposite side of power of enemy
            Card enemy = this.sides[i].GetTarget();
            powerIndex = i + 2;

            if (powerIndex >= sides.Length)
            {
                powerIndex = powerIndex % 2;
            }

            if (enemy != null && enemy.Placed)
            {
                //Normal capture
                if (CardData.Power[i] > enemy.CardData.Power[powerIndex] && enemy.Team != this.Team)
                {
                    capturedCards.Add(enemy);
                }

                //Same rule capture
                if (DataController.Instance.SettingData.SameRule)
                {
                    sameRuleCards.Add(new KeyValuePair<Card, bool>(enemy, CardData.Power[i] == enemy.CardData.Power[powerIndex]));
                }


                //Plus rule capture
                if (enemy.gameObject.layer != LayerMask.NameToLayer("Wall") && DataController.Instance.SettingData.PlusRule)
                {
                    plusRuleCards.Add(new KeyValuePair<Card, int>(enemy, CardData.Power[i] + enemy.CardData.Power[powerIndex]));
                }
            }
        }

        if (!isCombo)
        {
            //Gets the cards that are affected by same rule
            sameRuleCards.GroupBy(pair => pair.Value)
            .Where(group => group.Count() >= 2 && group.Key)
            .SelectMany(group => group)
            .ToList()
            .ForEach(pair =>
            {
                activeRule = true;

                if (pair.Key.Team != this.Team)
                {
                    pair.Key.UpdateTeam(Team);
                    pair.Key.Attack(true);
                }
            });

            //Gets the cards that are affected by plus rule
            plusRuleCards.GroupBy(pair => pair.Value)
            .Where(group => group.Count() >= 2)
            .SelectMany(group => group)
            .ToList()
            .ForEach(pair =>
            {
                activeRule = true;

                if (pair.Key.Team != this.Team)
                {
                    pair.Key.UpdateTeam(Team);
                    pair.Key.Attack(true);
                }
            });
        }

        capturedCards.ForEach(card =>
        {
            card.UpdateTeam(this.Team);

            if (activeRule)
            {
                card.Attack(true);
            }
        });
    }

    /// <summary>
    /// Card will simulate an attack to the adjacent cards and add points if conquer them, apply plus, same, same wall and combo rules. Is a Minimax like solution with depth 0.
    /// </summary>
    /// <param name="slot">Slot in which will simulate the attack.</param>
    /// <param name="isCombo">Especify if the attack is from the main card (combo = false) or if the attack is from an adjacent card (combo = true).</param>
    public int AttackSimulation(Slot slot, bool isCombo = false)
    {
        int powerIndex = 0;
        int simulationPoints = 0;
        bool activeRule = false;
        Slot capturedSlot;
        List<Card> capturedCards = new List<Card>();
        List<KeyValuePair<Card, bool>> sameRuleCards = new List<KeyValuePair<Card, bool>>();
        List<KeyValuePair<Card, int>> plusRuleCards = new List<KeyValuePair<Card, int>>();

        if (!isCombo)
        {
            this.transform.position = slot.transform.position;
        }

        if (CardData.ElementType == slot.ElementType)
        {
            ++simulationPoints;
        }
        else if (slot.ElementType != ElementType.NONE && CardData.ElementType != slot.ElementType)
        {
            --simulationPoints;
        }

        // Simulate card effects before attack (only for main card, not combo)
        if (!isCombo && CardData.OnPlayEffects != null && CardData.OnPlayEffects.Count > 0)
        {
            foreach (var effect in CardData.OnPlayEffects)
            {
                if (effect != null)
                {
                    simulationPoints += effect.Simulate(this, slot);
                }
            }
        }

        for (int i = 0; i < sides.Length; i++)
        {
            //Getting opposite side of power of enemy
            Card enemy = this.sides[i].GetTarget();
            powerIndex = i + 2;

            if (powerIndex >= sides.Length)
            {
                powerIndex = powerIndex % 2;
            }

            if (enemy != null && enemy.Placed)
            {
                //Normal capture
                if (CardData.Power[i] > enemy.CardData.Power[powerIndex] && enemy.Team != this.Team)
                {
                    capturedCards.Add(enemy);
                }

                //Same rule capture
                sameRuleCards.Add(new KeyValuePair<Card, bool>(enemy, CardData.Power[i] == enemy.CardData.Power[powerIndex]));


                //Plus rule capture
                if (enemy.gameObject.layer != LayerMask.NameToLayer("Wall"))
                {
                    plusRuleCards.Add(new KeyValuePair<Card, int>(enemy, CardData.Power[i] + enemy.CardData.Power[powerIndex]));
                }
            }
        }

        if (!isCombo)
        {
            //Gets the cards that are affected by same rule
            sameRuleCards.GroupBy(pair => pair.Value)
            .Where(group => group.Count() >= 2 && group.Key)
            .SelectMany(group => group)
            .ToList()
            .ForEach(pair =>
            {
                activeRule = true;

                if (pair.Key.Team != this.Team)
                {
                    capturedSlot = pair.Key.GetComponentInParent<Slot>();
                    if (capturedSlot != null)
                    {
                        simulationPoints += pair.Key.AttackSimulation(capturedSlot, true);
                    }
                }
            });

            //Gets the cards that are affected by plus rule
            plusRuleCards.GroupBy(pair => pair.Value)
            .Where(group => group.Count() >= 2)
            .SelectMany(group => group)
            .ToList()
            .ForEach(pair =>
            {
                activeRule = true;

                if (pair.Key.Team != this.Team)
                {
                    capturedSlot = pair.Key.GetComponentInParent<Slot>();
                    if (capturedSlot != null)
                    {
                        simulationPoints += pair.Key.AttackSimulation(capturedSlot, true);
                    }
                }
            });
        }

        capturedCards.ForEach(card =>
        {
            simulationPoints += 2;

            if (activeRule)
            {
                capturedSlot = card.GetComponentInParent<Slot>();
                if (capturedSlot != null)
                {
                    simulationPoints += card.AttackSimulation(capturedSlot, true);
                }
            }
        });

        if (!isCombo)
        {
            this.transform.position = startPosition;
        }

        return simulationPoints;
    }

    /// <summary>
    /// Increase the power of the card in all sides in 1.
    /// </summary>
    public void IncreasePower()
    {
        this.CardData.Power = this.CardData.Power.Select(power => power = Mathf.Clamp(power + 1, 1, 10)).ToArray();
        UpdatePowerText(Power.INCREASED);
    }

    /// <summary>
    /// Decrease the power of the card in all sides in 1.
    /// </summary>
    public void DecreasePower()
    {
        this.CardData.Power = CardData.Power.Select(power => power = Mathf.Clamp(power - 1, 1, 10)).ToArray();
        UpdatePowerText(Power.DECREASED);
    }

    /// <summary>
    /// Update the text and the color of the text of the sides of the card.
    /// </summary>
    /// <param name="powerType">Determines the color of the text (green if is increased or red if is decreased).</param>
    public void UpdatePowerText(Power powerType)
    {
        for (int i = 0; i < sides.Length; i++)
        {
            this.sides[i].PowerText.text = this.CardData.Power[i].ToString();
            this.sides[i].PowerText.color = GenericAttribute.GetAttribute<CustomColorAttribute>(powerType).HexadecimalToRGBColor();
        }

        Power = powerType;
    }

    /// <summary>
    /// Called before a drag is started.
    /// </summary>
    /// <param name="eventData">The object that is dragged.</param>
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (this.Placed)
        {
            return;
        }

        UpdateOrderInLayer(300);
        UpdateRaycast(1 << LayerMask.NameToLayer("Slot"));
        zDistanceToCamera = Mathf.Abs(startPosition.z - Camera.main.transform.position.z);
        offsetToMouse = startPosition - Camera.main.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, zDistanceToCamera));
        Dragging = true;
    }

    /// <summary>
    /// Called while is dragged.
    /// </summary>
    /// <param name="eventData">The object that is dragged.</param>
    public void OnDrag(PointerEventData eventData)
    {
        if (Input.touchCount > 1 || this.Placed)
        {
            return;
        }

        transform.position = Camera.main.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, zDistanceToCamera)) + offsetToMouse;
    }

    /// <summary>
    /// Called after a drag has ended.
    /// </summary>
    /// <param name="eventData">The object that is dragged.</param>
    public void OnEndDrag(PointerEventData eventData)
    {
        if (this.Placed)
        {
            return;
        }

        Slot targetSlot = eventData.pointerCurrentRaycast.gameObject?.GetComponent<Slot>();

        if (targetSlot == null || (targetSlot != null && targetSlot.Occupied))
        {
            this.transform.position = startPosition;
            UpdateRaycast(1 << LayerMask.NameToLayer("PlayerCard"));
            UpdateOrderInLayer(-300);
        }
    }

    /// <summary>
    /// Update the effect indicator text to show if this card has on-play effects.
    /// </summary>
    private void UpdateEffectIndicator()
    {
        if (effectIndicatorText == null)
        {
            return;
        }

        // Count all effects (on-play and persistent)
        int totalEffectCount = 0;
        
        if (CardData.OnPlayEffects != null && CardData.OnPlayEffects.Count > 0)
        {
            totalEffectCount += CardData.OnPlayEffects.Count(effect => effect != null);
        }
        
        if (CardData.PersistentEffects != null && CardData.PersistentEffects.Count > 0)
        {
            totalEffectCount += CardData.PersistentEffects.Count(effect => effect != null);
        }
        
        if (totalEffectCount > 0)
        {
            // Show indicator with effect count
            effectIndicatorText.gameObject.SetActive(true);
            effectIndicatorText.text = $"+{totalEffectCount}";
            effectIndicatorText.color = new Color(1f, 0.84f, 0f); // Gold color
        }
        else
        {
            effectIndicatorText.gameObject.SetActive(false);
        }
    }
    
    /// <summary>
    /// Register all persistent effects for this card.
    /// Should be called when the card is placed on the board.
    /// </summary>
    /// <param name="slot">The slot where the card is placed.</param>
    public void RegisterPersistentEffects(Slot slot)
    {
        currentSlot = slot;

        if (CardData.PersistentEffects == null || CardData.PersistentEffects.Count == 0)
        {
            return;
        }

        foreach (var effect in CardData.PersistentEffects)
        {
            if (effect != null)
            {
                // IMPORTANT: PersistentEffect ScriptableObjects are assets and are shared.
                // Instantiate a runtime instance per placed card so owner references/events don't collide.
                var runtimeEffect = Instantiate(effect);

                // Inject owner if the effect supports it.
                // (Keeps base PersistentEffect unchanged.)
                var initMethod = runtimeEffect.GetType().GetMethod("Initialize");
                if (initMethod != null)
                {
                    initMethod.Invoke(runtimeEffect, new object[] { this });
                }

                Debug.Log($"Registering persistent effect: {runtimeEffect.EffectName} for card: {CardData.CardNameKey}");
                FlashEffect();
                runtimeEffect.RegisterTrigger();
                activePersistentEffects.Add(runtimeEffect);
            }
        }
    }
    
    /// <summary>
    /// Unregister all active persistent effects for this card.
    /// Should be called when the card is removed from the board or destroyed.
    /// </summary>
    public void UnregisterPersistentEffects()
    {
        if (activePersistentEffects == null || activePersistentEffects.Count == 0)
        {
            return;
        }
        
        foreach (var effect in activePersistentEffects)
        {
            if (effect != null)
            {
                Debug.Log($"Unregistering persistent effect: {effect.EffectName} for card: {CardData.CardNameKey}");
                effect.UnregisterTrigger();
            }
        }
        
        activePersistentEffects.Clear();
        currentSlot = null;
    }
    
    /// <summary>
    /// Get the slot where this card is currently placed.
    /// </summary>
    /// <returns>The current slot, or null if not placed.</returns>
    public Slot GetCurrentSlot()
    {
        return currentSlot;
    }
    
    /// <summary>
    /// Called when the card is destroyed or removed from the game.
    /// Ensures persistent effects are properly cleaned up.
    /// </summary>
    private void OnDestroy()
    {
        UnregisterPersistentEffects();
        StopFlash();
    }

    /// <summary>
    /// Apply damage to this card (reduces all sides by amount).
    /// "Deal 1" == amount 1.
    /// </summary>
    /// <param name="amount">How much to reduce (per side).</param>
    /// <param name="source">Optional source card, if any.</param>
    public void TakeDamage(int amount, Card source = null)
    {
        if (amount <= 0)
        {
            return;
        }

        // Reduce power and update visuals.
        for (int i = 0; i < CardData.Power.Length; i++)
        {
            CardData.Power[i] = Mathf.Clamp(CardData.Power[i] - amount, 1, 10);
        }

        UpdatePowerText(Power.DECREASED);

        if (OnDamaged != null)
        {
            OnDamaged(this, amount, source);
        }
    }

    /// <summary>
    /// Convenience method for "Deal" effects.
    /// </summary>
    public void Deal(int amount, Card source = null)
    {
        TakeDamage(amount, source);
    }

    /// <summary>
    /// Returns the adjacent card for a side index (0..3) using the card's Side raycasts.
    /// Nearby means orthogonally adjacent.
    /// </summary>
    public Card GetAdjacentCard(int sideIndex)
    {
        if (sides == null || sideIndex < 0 || sideIndex >= sides.Length)
        {
            return null;
        }

        return sides[sideIndex] != null ? sides[sideIndex].GetTarget() : null;
    }

    private void OnDisable()
    {
        StopFlash();
    }

    private void StopFlash()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (flashOverlay != null)
        {
            flashOverlay.enabled = false;
            Color c = flashOverlay.color;
            c.a = 0f;
            flashOverlay.color = c;
        }
    }

    /// <summary>
    /// Briefly flashes the card's visuals to indicate an effect triggered.
    /// </summary>
    public void FlashEffect()
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        EnsureFlashOverlay();
        if (flashOverlay == null)
        {
            return;
        }

        SyncFlashOverlayToBackground();

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
        }

        flashRoutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        if (flashOverlay == null)
        {
            yield break;
        }

        flashOverlay.enabled = true;
        flashOverlay.sortingLayerID = background != null ? background.sortingLayerID : flashOverlay.sortingLayerID;
        flashOverlay.sortingOrder = background != null ? background.sortingOrder + 1000 : flashOverlay.sortingOrder;

        // Snap to flash color (with alpha), then fade out to 0.
        Color c = effectFlashColor;
        if (c.a <= 0f)
        {
            c.a = 0.65f;
        }
        flashOverlay.color = c;

        float t = 0f;
        float duration = Mathf.Max(0.01f, effectFlashDuration);
        while (t < duration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(c.a, 0f, t / duration);
            Color cur = flashOverlay.color;
            cur.a = a;
            flashOverlay.color = cur;
            yield return null;
        }

        flashOverlay.enabled = false;
        flashRoutine = null;
    }

    /// <summary>
    /// Called when the card is clicked.
    /// Right-click opens the card view panel.
    /// </summary>
    /// <param name="eventData">The pointer event data.</param>
    public void OnPointerClick(PointerEventData eventData)
    {
        // Right-click (button 1) opens the card view
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            ShowCardView();
        }
    }

    /// <summary>
    /// Shows the card view panel with this card's data.
    /// </summary>
    private void ShowCardView()
    {
        if (CardViewPanel.Instance != null && CardData != null)
        {
            CardViewPanel.Instance.Show(CardData);
        }
    }
}

public enum Team
{
    [CustomColor("#222A5E")] BLUE = 0,
    [CustomColor("#5E2228")] RED = 1
}

public enum Power
{
    [CustomColor("#FFFFFF")] NORMAL = 0,
    [CustomColor("#54FF00")] INCREASED = 1,
    [CustomColor("#F1141B")] DECREASED = 2
}


