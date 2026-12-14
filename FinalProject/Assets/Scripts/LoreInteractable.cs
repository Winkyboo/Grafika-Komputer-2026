using TMPro;
using UnityEngine;

/// <summary>
/// Interactive lore object (scroll, plaque, statue, etc.) that toggles a UI Panel containing lore text.
/// Supports either a dedicated panel per object or a shared panel with optional per-object text override.
/// </summary>
public class LoreInteractable : MonoBehaviour, IInteractable
{
    [Header("Lore UI")]
    [Tooltip("UI Panel GameObject containing the lore text to toggle on and off.")]
    [SerializeField] private GameObject lorePanel;

    [Tooltip("Optional: assign a TMP_Text inside lorePanel to override its title with loreTitle below.")]
    [SerializeField] private TMP_Text loreTitleComponent;

    [Tooltip("Optional: title displayed when loreTitleComponent is assigned.")]
    [SerializeField] private string loreTitle;

    [Tooltip("Optional: assign a TMP_Text inside lorePanel to override its text with loreContent below.")]
    [SerializeField] private TMP_Text loreTextComponent;

    [Tooltip("Optional: lore text displayed when loreTextComponent is assigned. Leave empty to keep existing panel text.")]
    [TextArea(3, 10)]
    [SerializeField] private string loreContent;

    [Header("Behavior & Prompts")]
    [Tooltip("Automatically hides the lore panel when the scene starts.")]
    [SerializeField] private bool hidePanelOnStart = true;

    [Tooltip("Prompt shown when this lore panel is closed.")]
    [SerializeField] private string openPrompt = "[E] Read Lore";

    [Tooltip("Prompt shown when this lore panel is open.")]
    [SerializeField] private string closePrompt = "[E] Close Lore";

    private static LoreInteractable activeLore;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        activeLore = null;
    }

    private void Start()
    {
        if (hidePanelOnStart && lorePanel != null)
        {
            lorePanel.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (activeLore == this)
        {
            activeLore = null;
        }
    }

    /// <summary>
    /// Toggles the lore UI panel on or off.
    /// </summary>
    public void Interact()
    {
        if (lorePanel == null)
        {
            Debug.LogWarning($"[LoreInteractable] No lorePanel assigned on '{gameObject.name}'.", this);
            return;
        }

        if (IsCurrentlyShowing())
        {
            lorePanel.SetActive(false);
            if (activeLore == this)
            {
                activeLore = null;
            }
            return;
        }

        // If another lore object has a different panel open, close it first so panels do not overlap.
        if (activeLore != null && activeLore != this && activeLore.lorePanel != null && activeLore.lorePanel != lorePanel)
        {
            activeLore.lorePanel.SetActive(false);
        }

        if (loreTitleComponent != null && !string.IsNullOrEmpty(loreTitle))
        {
            loreTitleComponent.text = loreTitle;
        }

        if (loreTextComponent != null && !string.IsNullOrEmpty(loreContent))
        {
            loreTextComponent.text = loreContent;
        }

        lorePanel.SetActive(true);
        activeLore = this;
    }

    /// <summary>
    /// Returns the appropriate interaction prompt based on whether this lore panel is currently visible.
    /// </summary>
    public string GetPromptText()
    {
        return IsCurrentlyShowing() ? closePrompt : openPrompt;
    }

    private bool IsCurrentlyShowing()
    {
        return lorePanel != null && lorePanel.activeSelf && (activeLore == this || activeLore == null);
    }
}
