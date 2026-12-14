using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Switches the scene atmosphere smoothly at runtime between Night (cool moonlight)
/// and Dusk (warm overcast twilight), updating the Directional Light, Skybox, Fog,
/// Ambient lighting, camera clear colors, and synced SceneAudioManager BGM/Wind.
/// Note: Static baked lightmaps remain tied to the initially loaded scene; real-time
/// Mixed directional light, skybox reflections, ambient fill, and fog update dynamically.
/// </summary>
public class LightingAtmosphereController : MonoBehaviour
{
    public enum AtmosphereMode
    {
        Night = 0,
        Dusk = 1
    }

    [Header("Scene References")]
    [Tooltip("Main Directional Light (Mixed) whose color, intensity, and angle shift between Night and Dusk.")]
    [SerializeField] private Light directionalLight;

    [Tooltip("Optional SceneAudioManager synced with Night <-> Dusk transitions.")]
    [SerializeField] private SceneAudioManager audioManager;

    [Tooltip("Cameras whose fallback background color updates with the active fog color.")]
    [SerializeField] private Camera[] affectedCameras;

    [Header("Skybox Materials")]
    [SerializeField] private Material nightSkybox;
    [SerializeField] private Material duskSkybox;

    [Header("Initial State & Transition")]
    [SerializeField] private AtmosphereMode currentMode = AtmosphereMode.Night;
    [SerializeField] private float transitionDuration = 1.6f;

    [Header("Night Preset (Cool Moonlight)")]
    [SerializeField] private Vector3 nightLightEuler = new Vector3(38f, -35f, 0f);
    [SerializeField] private Color nightLightColor = new Color(155f / 255f, 182f / 255f, 232f / 255f, 1f);
    [SerializeField] private float nightLightIntensity = 0.7f;
    [SerializeField] private float nightShadowStrength = 0.75f;
    [SerializeField] private Color nightAmbientColor = new Color(0.16f, 0.20f, 0.28f, 1f);
    [SerializeField] private float nightReflectionIntensity = 0.75f;
    [SerializeField] private Color nightFogColor = new Color(0.06f, 0.09f, 0.16f, 1f);
    [SerializeField] private float nightFogDensity = 0.015f;

    [Header("Dusk Preset (Warm Twilight)")]
    [SerializeField] private Vector3 duskLightEuler = new Vector3(18f, 145f, 0f);
    [SerializeField] private Color duskLightColor = new Color(255f / 255f, 179f / 255f, 122f / 255f, 1f);
    [SerializeField] private float duskLightIntensity = 1.35f;
    [SerializeField] private float duskShadowStrength = 0.72f;
    [SerializeField] private Color duskAmbientColor = new Color(0.35f, 0.30f, 0.30f, 1f);
    [SerializeField] private float duskReflectionIntensity = 0.85f;
    [SerializeField] private Color duskFogColor = new Color(0.42f, 0.37f, 0.38f, 1f);
    [SerializeField] private float duskFogDensity = 0.014f;

    public AtmosphereMode CurrentMode => currentMode;
    public string CurrentModeDisplayName => currentMode == AtmosphereMode.Night ? "Malam Bulan (Night)" : "Senja Kelabu (Dusk)";
    public string NextModeDisplayName => currentMode == AtmosphereMode.Night ? "Senja Kelabu (Dusk)" : "Malam Bulan (Night)";

    public event System.Action<AtmosphereMode> OnAtmosphereChanged;

    private bool isTransitioning;
    private float transitionTimer;
    private bool skyboxSwappedMidTransition;

    private Quaternion startRot;
    private Color startLightColor;
    private float startLightIntensity;
    private float startShadowStrength;
    private Color startAmbientColor;
    private float startReflectionIntensity;
    private Color startFogColor;
    private float startFogDensity;

    private void Awake()
    {
        if (directionalLight == null)
        {
            Light[] lights = FindObjectsByType<Light>();
            foreach (Light l in lights)
            {
                if (l.type == LightType.Directional)
                {
                    directionalLight = l;
                    break;
                }
            }
        }

        if (audioManager == null)
        {
            audioManager = FindAnyObjectByType<SceneAudioManager>();
        }
    }

    private void Start()
    {
        ApplyImmediate(currentMode);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.L) && !FirekeeperNPC.IsAnyDialogOpen)
        {
            ToggleAtmosphere();
        }

        if (!isTransitioning)
        {
            return;
        }

        transitionTimer += Time.deltaTime;
        float rawT = transitionDuration > 0.01f ? Mathf.Clamp01(transitionTimer / transitionDuration) : 1f;
        float t = rawT * rawT * (3f - 2f * rawT);

        bool toDusk = currentMode == AtmosphereMode.Dusk;
        Quaternion targetRot = Quaternion.Euler(toDusk ? duskLightEuler : nightLightEuler);
        Color targetLightColor = toDusk ? duskLightColor : nightLightColor;
        float targetIntensity = toDusk ? duskLightIntensity : nightLightIntensity;
        float targetShadow = toDusk ? duskShadowStrength : nightShadowStrength;
        Color targetAmbient = toDusk ? duskAmbientColor : nightAmbientColor;
        float targetRefl = toDusk ? duskReflectionIntensity : nightReflectionIntensity;
        Color targetFogColor = toDusk ? duskFogColor : nightFogColor;
        float targetFogDensity = toDusk ? duskFogDensity : nightFogDensity;

        if (directionalLight != null)
        {
            directionalLight.transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
            directionalLight.color = Color.Lerp(startLightColor, targetLightColor, t);
            directionalLight.intensity = Mathf.Lerp(startLightIntensity, targetIntensity, t);
            directionalLight.shadowStrength = Mathf.Lerp(startShadowStrength, targetShadow, t);
        }

        RenderSettings.ambientLight = Color.Lerp(startAmbientColor, targetAmbient, t);
        RenderSettings.reflectionIntensity = Mathf.Lerp(startReflectionIntensity, targetRefl, t);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Color.Lerp(startFogColor, targetFogColor, t);
        RenderSettings.fogDensity = Mathf.Lerp(startFogDensity, targetFogDensity, t);

        UpdateCameraBackgrounds(RenderSettings.fogColor);

        if (!skyboxSwappedMidTransition && rawT >= 0.45f)
        {
            skyboxSwappedMidTransition = true;
            ApplySkyboxForMode(currentMode);
        }

        if (rawT >= 1f)
        {
            isTransitioning = false;
            ApplyImmediate(currentMode);
        }
    }

    public void ToggleAtmosphere()
    {
        AtmosphereMode next = currentMode == AtmosphereMode.Night ? AtmosphereMode.Dusk : AtmosphereMode.Night;
        TransitionTo(next);
    }

    public void TransitionTo(AtmosphereMode targetMode)
    {
        if (currentMode == targetMode && !isTransitioning)
        {
            return;
        }

        currentMode = targetMode;
        OnAtmosphereChanged?.Invoke(targetMode);
        if (audioManager != null)
        {
            audioManager.SetAtmosphereMode(targetMode);
        }

        if (directionalLight != null)
        {
            startRot = directionalLight.transform.rotation;
            startLightColor = directionalLight.color;
            startLightIntensity = directionalLight.intensity;
            startShadowStrength = directionalLight.shadowStrength;
        }
        else
        {
            startRot = Quaternion.identity;
            startLightColor = nightLightColor;
            startLightIntensity = nightLightIntensity;
            startShadowStrength = nightShadowStrength;
        }

        startAmbientColor = RenderSettings.ambientLight;
        startReflectionIntensity = RenderSettings.reflectionIntensity;
        startFogColor = RenderSettings.fogColor;
        startFogDensity = RenderSettings.fogDensity;

        transitionTimer = 0f;
        skyboxSwappedMidTransition = false;
        isTransitioning = true;
    }

    public void ApplyImmediate(AtmosphereMode mode)
    {
        currentMode = mode;
        OnAtmosphereChanged?.Invoke(mode);
        if (audioManager != null)
        {
            audioManager.SetAtmosphereMode(mode);
        }

        bool isDusk = mode == AtmosphereMode.Dusk;

        if (directionalLight != null)
        {
            directionalLight.transform.rotation = Quaternion.Euler(isDusk ? duskLightEuler : nightLightEuler);
            directionalLight.color = isDusk ? duskLightColor : nightLightColor;
            directionalLight.intensity = isDusk ? duskLightIntensity : nightLightIntensity;
            directionalLight.shadowStrength = isDusk ? duskShadowStrength : nightShadowStrength;
            RenderSettings.sun = directionalLight;
        }

        ApplySkyboxForMode(mode);

        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.0f;
        RenderSettings.ambientLight = isDusk ? duskAmbientColor : nightAmbientColor;
        RenderSettings.reflectionIntensity = isDusk ? duskReflectionIntensity : nightReflectionIntensity;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = isDusk ? duskFogColor : nightFogColor;
        RenderSettings.fogDensity = isDusk ? duskFogDensity : nightFogDensity;

        UpdateCameraBackgrounds(RenderSettings.fogColor);
    }

    private void ApplySkyboxForMode(AtmosphereMode mode)
    {
        Material targetSky = mode == AtmosphereMode.Dusk ? duskSkybox : nightSkybox;
        if (targetSky != null)
        {
            RenderSettings.skybox = targetSky;
            DynamicGI.UpdateEnvironment();
        }
    }

    private void UpdateCameraBackgrounds(Color fogColor)
    {
        if (affectedCameras == null)
        {
            return;
        }

        for (int i = 0; i < affectedCameras.Length; i++)
        {
            if (affectedCameras[i] != null)
            {
                affectedCameras[i].backgroundColor = fogColor;
            }
        }
    }
}
