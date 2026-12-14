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

    [Header("Shader Graph Dissolve VFX")]
    [Tooltip("Duration (seconds) to smoothly dissolve the custom SG_AnimatedFlame shader when lighting or extinguishing.")]
    [SerializeField] private float dissolveDuration = 0.45f;

    [Header("Audio")]
    [SerializeField] private AudioSource fireLoopSource;
    [SerializeField] private AudioClip toggleClip;
    [Range(0f, 1f)] [SerializeField] private float toggleVolume = 0.55f;

    private static readonly int DissolveAmountId = Shader.PropertyToID("_DissolveAmount");
    private static readonly int EmissionIntensityId = Shader.PropertyToID("_EmissionIntensity");

    private Renderer flameRenderer;
    private MaterialPropertyBlock flamePropBlock;
    private bool hasDissolveProperty;
    private float baseLightIntensity = 6.0f;
    private float baseEmissionIntensity = 3.2f;
    private float currentDissolve = 0f;
    private float targetDissolve = 0f;

    private void Awake()
    {
        if (brazierLight != null)
        {
            baseLightIntensity = brazierLight.intensity;
        }

        if (flameObject != null)
        {
            flameRenderer = flameObject.GetComponentInChildren<Renderer>(true);
            if (flameRenderer != null && flameRenderer.sharedMaterial != null)
            {
                hasDissolveProperty = flameRenderer.sharedMaterial.HasProperty(DissolveAmountId);
                if (flameRenderer.sharedMaterial.HasProperty(EmissionIntensityId))
                {
                    baseEmissionIntensity = flameRenderer.sharedMaterial.GetFloat(EmissionIntensityId);
                }
                flamePropBlock = new MaterialPropertyBlock();
            }
        }
    }

    private void Start()
    {
        currentDissolve = isLit ? 0f : 1f;
        targetDissolve = currentDissolve;
        ApplyBrazierState(immediate: true);
    }

    private void Update()
    {
        if (!hasDissolveProperty || flameRenderer == null)
        {
            return;
        }

        if (Mathf.Approximately(currentDissolve, targetDissolve))
        {
            return;
        }

        float step = dissolveDuration > 0.01f ? Time.deltaTime / dissolveDuration : 1f;
        currentDissolve = Mathf.MoveTowards(currentDissolve, targetDissolve, step);
        ApplyFlameShaderDissolve(currentDissolve);

        if (brazierLight != null)
        {
            float litFactor = 1f - currentDissolve;
            brazierLight.intensity = baseLightIntensity * litFactor;
            brazierLight.enabled = litFactor > 0.01f;
        }

        if (flameObject != null && currentDissolve >= 0.995f && !isLit)
        {
            flameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Toggles the brazier between lit and extinguished states.
    /// </summary>
    public void Interact()
    {
        isLit = !isLit;
        ApplyBrazierState(immediate: false);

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

    private void ApplyBrazierState(bool immediate)
    {
        targetDissolve = isLit ? 0f : 1f;

        if (hasDissolveProperty && flameRenderer != null)
        {
            if (isLit && flameObject != null && !flameObject.activeSelf)
            {
                flameObject.SetActive(true);
            }

            if (immediate)
            {
                currentDissolve = targetDissolve;
                ApplyFlameShaderDissolve(currentDissolve);
                if (flameObject != null)
                {
                    flameObject.SetActive(isLit);
                }
                if (brazierLight != null)
                {
                    brazierLight.intensity = isLit ? baseLightIntensity : 0f;
                    brazierLight.enabled = isLit;
                }
            }
            else if (isLit && brazierLight != null)
            {
                brazierLight.enabled = true;
            }
        }
        else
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

    private void ApplyFlameShaderDissolve(float dissolve)
    {
        if (flameRenderer == null || flamePropBlock == null)
        {
            return;
        }

        flameRenderer.GetPropertyBlock(flamePropBlock);
        flamePropBlock.SetFloat(DissolveAmountId, dissolve);
        // Subtle flare boost right as the flame ignites or dies out
        float ignitionFlare = 1f + Mathf.Sin(dissolve * Mathf.PI) * 0.45f;
        flamePropBlock.SetFloat(EmissionIntensityId, baseEmissionIntensity * ignitionFlare);
        flameRenderer.SetPropertyBlock(flamePropBlock);
    }
}
