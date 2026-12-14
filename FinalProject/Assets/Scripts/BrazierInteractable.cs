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

    [Header("Audio")]
    [SerializeField] private AudioSource fireLoopSource;
    [SerializeField] private AudioClip toggleClip;
    [Range(0f, 1f)] [SerializeField] private float toggleVolume = 0.55f;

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

        if (fireLoopSource != null && toggleClip != null)
        {
            fireLoopSource.pitch = isLit ? Random.Range(0.98f, 1.08f) : Random.Range(0.78f, 0.88f);
            fireLoopSource.PlayOneShot(toggleClip, toggleVolume);
        }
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

        if (fireLoopSource != null && fireLoopSource.clip != null)
        {
            if (isLit)
            {
                if (!fireLoopSource.isPlaying)
                {
                    fireLoopSource.pitch = Random.Range(0.94f, 1.06f);
                    fireLoopSource.Play();
                }
            }
            else if (fireLoopSource.isPlaying)
            {
                fireLoopSource.Stop();
            }
        }
    }
}
