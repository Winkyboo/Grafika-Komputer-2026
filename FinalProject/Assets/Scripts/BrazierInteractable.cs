using UnityEngine;

/// <summary>
/// Interactive brazier that toggles a Point Light and flame GameObject on or off when interacted with.
/// Requires a Collider on this GameObject or a child so the player's raycast can hit it.
/// </summary>
public class BrazierInteractable : MonoBehaviour, IInteractable
{
    [Header("Brazier References")]
    [Tooltip("Point Light illuminated when the brazier is lit.")]
    [SerializeField] private Light brazierLight;

    [Tooltip("Flame VFX or mesh GameObject toggled alongside the light.")]
    [SerializeField] private GameObject flameObject;

    [Header("State & Prompts")]
    [Tooltip("Whether the brazier starts lit when the scene begins.")]
    [SerializeField] private bool isLit = false;

    [Tooltip("Prompt shown when the brazier is unlit.")]
    [SerializeField] private string lightPrompt = "[E] Light Brazier";

    [Tooltip("Prompt shown when the brazier is already lit.")]
    [SerializeField] private string extinguishPrompt = "[E] Extinguish Brazier";

    private void Start()
    {
        ApplyBrazierState();
    }

    /// <summary>
    /// Toggles the brazier between lit and extinguished states.
    /// </summary>
    public void Interact()
    {
        isLit = !isLit;
        ApplyBrazierState();
    }

    /// <summary>
    /// Returns the appropriate interaction prompt based on the brazier's current state.
    /// </summary>
    public string GetPromptText()
    {
        return isLit ? extinguishPrompt : lightPrompt;
    }

    private void ApplyBrazierState()
    {
        if (brazierLight != null)
        {
            brazierLight.enabled = isLit;
        }

        if (flameObject != null)
        {
            flameObject.SetActive(isLit);
        }
    }
}
