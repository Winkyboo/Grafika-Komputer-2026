using UnityEngine;

/// <summary>
/// Connects the custom URP Shader Graph (SG_ArcaneCrystalPulse) to user interaction:
/// whenever the player switches Night <-> Dusk (via [L] or Fire Keeper Blessing [3]),
/// the crystal surges in pulse speed/intensity and shifts its exposed HDR emission tint
/// via MaterialPropertyBlock (preserving GPU instancing & shared materials).
/// </summary>
public class CrystalShaderReactor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer crystalRenderer;
    [SerializeField] private Light crystalLight;
    [SerializeField] private LightingAtmosphereController atmosphereController;

    [Header("Night Shader Preset (Moonlit Arcane)")]
    [SerializeField] private Color nightEmissionColor = new Color(0.38f, 0.56f, 1.0f, 1f);
    [SerializeField] private float nightPulseSpeed = 2.0f;
    [SerializeField] private float nightPulseIntensity = 3.0f;
    [SerializeField] private Color nightLightColor = new Color(0.42f, 0.60f, 1.0f, 1f);

    [Header("Dusk Shader Preset (Twilight Resonance)")]
    [SerializeField] private Color duskEmissionColor = new Color(0.95f, 0.52f, 0.98f, 1f);
    [SerializeField] private float duskPulseSpeed = 2.8f;
    [SerializeField] private float duskPulseIntensity = 3.8f;
    [SerializeField] private Color duskLightColor = new Color(0.88f, 0.52f, 0.95f, 1f);

    [Header("Interactive Resonance Surge")]
    [SerializeField] private float surgeDuration = 1.6f;
    [SerializeField] private float surgeSpeedBonus = 2.4f;
    [SerializeField] private float surgeIntensityBonus = 2.2f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int PulseSpeedId = Shader.PropertyToID("_PulseSpeed");
    private static readonly int PulseIntensityId = Shader.PropertyToID("_PulseIntensity");

    private MaterialPropertyBlock propBlock;
    private bool isDuskMode;
    private float blendFactor; // 0 = Night, 1 = Dusk
    private float surgeTimer;
    private float baseLightIntensity = 3.5f;

    private void Awake()
    {
        if (crystalRenderer == null)
        {
            crystalRenderer = GetComponentInChildren<Renderer>(true);
        }

        if (crystalLight != null)
        {
            baseLightIntensity = crystalLight.intensity;
        }

        if (atmosphereController == null)
        {
            atmosphereController = FindAnyObjectByType<LightingAtmosphereController>();
        }

        propBlock = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        if (atmosphereController != null)
        {
            atmosphereController.OnAtmosphereChanged += HandleAtmosphereChanged;
        }
    }

    private void OnDisable()
    {
        if (atmosphereController != null)
        {
            atmosphereController.OnAtmosphereChanged -= HandleAtmosphereChanged;
        }
    }

    private void Start()
    {
        if (atmosphereController != null)
        {
            isDuskMode = atmosphereController.CurrentMode == LightingAtmosphereController.AtmosphereMode.Dusk;
            blendFactor = isDuskMode ? 1f : 0f;
        }
        ApplyProperties(blendFactor, 0f);
    }

    private void Update()
    {
        float targetBlend = isDuskMode ? 1f : 0f;
        bool needsUpdate = false;

        if (!Mathf.Approximately(blendFactor, targetBlend))
        {
            float step = surgeDuration > 0.01f ? Time.deltaTime / surgeDuration : 1f;
            blendFactor = Mathf.MoveTowards(blendFactor, targetBlend, step);
            needsUpdate = true;
        }

        float surgeEnvelope = 0f;
        if (surgeTimer > 0f)
        {
            surgeTimer = Mathf.Max(0f, surgeTimer - Time.deltaTime);
            float normalized = surgeDuration > 0.01f ? (surgeTimer / surgeDuration) : 0f;
            surgeEnvelope = Mathf.Sin(normalized * Mathf.PI);
            needsUpdate = true;
        }

        if (needsUpdate)
        {
            ApplyProperties(blendFactor, surgeEnvelope);
        }
    }

    public void TriggerResonanceSurge()
    {
        surgeTimer = surgeDuration;
    }

    private void HandleAtmosphereChanged(LightingAtmosphereController.AtmosphereMode mode)
    {
        bool nextDusk = mode == LightingAtmosphereController.AtmosphereMode.Dusk;
        if (nextDusk != isDuskMode)
        {
            isDuskMode = nextDusk;
            surgeTimer = surgeDuration;
        }
    }

    private void ApplyProperties(float duskT, float surge)
    {
        Color emColor = Color.Lerp(nightEmissionColor, duskEmissionColor, duskT);
        float pulseSpeed = Mathf.Lerp(nightPulseSpeed, duskPulseSpeed, duskT) + surge * surgeSpeedBonus;
        float pulseIntensity = Mathf.Lerp(nightPulseIntensity, duskPulseIntensity, duskT) + surge * surgeIntensityBonus;

        if (crystalRenderer != null && propBlock != null)
        {
            crystalRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(EmissionColorId, emColor);
            propBlock.SetFloat(PulseSpeedId, pulseSpeed);
            propBlock.SetFloat(PulseIntensityId, pulseIntensity);
            crystalRenderer.SetPropertyBlock(propBlock);
        }

        if (crystalLight != null)
        {
            crystalLight.color = Color.Lerp(nightLightColor, duskLightColor, duskT);
            crystalLight.intensity = baseLightIntensity + surge * 2.0f;
        }
    }
}
