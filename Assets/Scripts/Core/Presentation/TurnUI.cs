using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TurnUI : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private TMP_Text teamTurn;
    [SerializeField] private TMP_Text energyText;
    [SerializeField] private CanvasGroup TurnCanvasGroup;
    [SerializeField] private CanvasGroup EndCanvasGroup;

    /// <summary>
    /// Start is called on the frame when a script is enabled just before any of the Update methods are called the first time. Only called once.
    /// </summary>
    private void Start()
    {
        TurnController.Instance.OnVisibilityUpdated += UpdateVisibility;
        TurnController.Instance.OnTurnUpdated += UpdateTurnText;
        TurnController.Instance.OnEnergyUpdated += UpdateEnergyDisplay;
    }

    /// <summary>
    /// Update the visibility of the turn window.
    /// </summary>
    /// <param name="alpha">New alpha, [0f,1f].</param>
    private void UpdateVisibility(float alpha, bool end = false)
    {
        TurnCanvasGroup.alpha = alpha;
        
        if (end)
        {
            EndCanvasGroup.alpha = alpha;
            EndCanvasGroup.blocksRaycasts = end;
        }
    }

    /// <summary>
    /// Update the color and text of the turn UI.
    /// </summary>
    /// <param name="backgroundColor">New color.</param>
    /// <param name="turn">New text.</param>
    private void UpdateTurnText(Color backgroundColor, string turn)
    {
        background.color = backgroundColor;
        teamTurn.text = turn;
    }

    /// <summary>
    /// Update the energy display.
    /// </summary>
    /// <param name="currentEnergy">The current energy amount.</param>
    private void UpdateEnergyDisplay(int currentEnergy)
    {
        if (energyText != null)
        {
            energyText.text = $"Energy: {currentEnergy}";
        }
    }
}
