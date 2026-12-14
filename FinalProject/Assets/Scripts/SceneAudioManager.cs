using UnityEngine;

/// <summary>
/// Central audio mixer & atmosphere manager for the Dark Fantasy Courtyard.
/// Balances BGM, Night/Dusk wind ambience, occasional Night creepy wind gusts,
/// and gentle dialogue ducking so SFX (footsteps, jump landing, gate, braziers)
/// always remain crisp and clearly audible.
/// Shortcut: [M] toggles Music (BGM) mute on/off during presentations.
/// </summary>
public class SceneAudioManager : MonoBehaviour
{
    [Header("BGM Clips & Volume Balance")]
    [Tooltip("BGM played during Night atmosphere (recommended: Dark Souls 3 - Firelink Shrine).")]
    [SerializeField] private AudioClip nightBgmClip;

    [Tooltip("BGM played during Dusk atmosphere (recommended: Dark Souls 3 - Premonition).")]
    [SerializeField] private AudioClip duskBgmClip;

    [Tooltip("Balanced for orchestral DS3 dynamic range while keeping SFX clearly audible.")]
    [Range(0f, 1f)]
    [SerializeField] private float bgmBaseVolume = 0.45f;

    [Header("Wind Ambience & Night Gusts")]
    [SerializeField] private AudioClip nightWindLoopClip;
    [SerializeField] private AudioClip duskWindLoopClip;
    [SerializeField] private AudioClip creepyWindGustClip;

    [Range(0f, 1f)]
    [SerializeField] private float nightWindVolume = 0.26f;

    [Range(0f, 1f)]
    [SerializeField] private float duskWindVolume = 0.19f;

    [Range(0f, 1f)]
    [SerializeField] private float windGustVolume = 0.30f;

    [SerializeField] private float nightWindPitch = 0.90f;
    [SerializeField] private float duskWindPitch = 1.05f;
    [SerializeField] private float minGustInterval = 18f;
    [SerializeField] private float maxGustInterval = 34f;

    [Header("Crossfade & Dialogue Ducking")]
    [SerializeField] private float crossfadeSpeed = 1.4f;
    [SerializeField] private float dialogueDuckMultiplier = 0.68f;

    private AudioSource bgmNightSource;
    private AudioSource bgmDuskSource;
    private AudioSource windNightSource;
    private AudioSource windDuskSource;
    private AudioSource gustOneShotSource;

    private LightingAtmosphereController.AtmosphereMode targetMode = LightingAtmosphereController.AtmosphereMode.Night;
    private float duskBlend; // 0 = Night, 1 = Dusk
    private float duckFactor = 1f;
    private float gustTimer;
    private bool bgmMuted;

    private void Awake()
    {
        bgmNightSource = Create2DLoopSource("Audio_BGM_Night", nightBgmClip, 1f);
        bgmDuskSource = Create2DLoopSource("Audio_BGM_Dusk", duskBgmClip != null ? duskBgmClip : nightBgmClip, 1f);

        AudioClip resolvedDuskWind = duskWindLoopClip != null ? duskWindLoopClip : nightWindLoopClip;
        windNightSource = Create2DLoopSource("Audio_Wind_Night", nightWindLoopClip, nightWindPitch);
        windDuskSource = Create2DLoopSource("Audio_Wind_Dusk", resolvedDuskWind, duskWindPitch);

        GameObject gustGo = new GameObject("Audio_NightWindGust");
        gustGo.transform.SetParent(transform, false);
        gustOneShotSource = gustGo.AddComponent<AudioSource>();
        gustOneShotSource.playOnAwake = false;
        gustOneShotSource.loop = false;
        gustOneShotSource.spatialBlend = 0f;

        gustTimer = Random.Range(minGustInterval * 0.6f, maxGustInterval * 0.9f);
    }

    private void Start()
    {
        LightingAtmosphereController atmo = FindAnyObjectByType<LightingAtmosphereController>();
        if (atmo != null)
        {
            targetMode = atmo.CurrentMode;
        }

        duskBlend = targetMode == LightingAtmosphereController.AtmosphereMode.Dusk ? 1f : 0f;
        StartPlaybackIfNeeded();
        ApplyMix(immediate: true);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M) && !FirekeeperNPC.IsAnyDialogOpen)
        {
            bgmMuted = !bgmMuted;
        }

        ApplyMix(immediate: false);
        UpdateNightWindGusts();
    }

    public void SetAtmosphereMode(LightingAtmosphereController.AtmosphereMode mode)
    {
        targetMode = mode;
    }

    private void ApplyMix(bool immediate)
    {
        float desiredDusk = targetMode == LightingAtmosphereController.AtmosphereMode.Dusk ? 1f : 0f;
        float desiredDuck = FirekeeperNPC.IsAnyDialogOpen ? dialogueDuckMultiplier : 1f;

        if (immediate)
        {
            duskBlend = desiredDusk;
            duckFactor = desiredDuck;
        }
        else
        {
            float dt = Time.deltaTime;
            duskBlend = Mathf.MoveTowards(duskBlend, desiredDusk, crossfadeSpeed * 0.5f * dt);
            duckFactor = Mathf.Lerp(duckFactor, desiredDuck, 1f - Mathf.Exp(-4.5f * dt));
        }

        float nightWeight = 1f - duskBlend;
        float duskWeight = duskBlend;
        float musicGain = bgmMuted ? 0f : bgmBaseVolume * duckFactor;

        if (bgmNightSource != null) bgmNightSource.volume = musicGain * nightWeight;
        if (bgmDuskSource != null) bgmDuskSource.volume = musicGain * duskWeight;

        if (windNightSource != null) windNightSource.volume = nightWindVolume * duckFactor * nightWeight;
        if (windDuskSource != null) windDuskSource.volume = duskWindVolume * duckFactor * duskWeight;
    }

    private void UpdateNightWindGusts()
    {
        if (creepyWindGustClip == null || gustOneShotSource == null || targetMode != LightingAtmosphereController.AtmosphereMode.Night)
        {
            return;
        }

        gustTimer -= Time.deltaTime;
        if (gustTimer <= 0f)
        {
            gustTimer = Random.Range(minGustInterval, maxGustInterval);
            gustOneShotSource.panStereo = Random.Range(-0.45f, 0.45f);
            gustOneShotSource.pitch = Random.Range(0.92f, 1.06f);
            gustOneShotSource.PlayOneShot(creepyWindGustClip, windGustVolume * duckFactor);
        }
    }

    private void StartPlaybackIfNeeded()
    {
        PlayIfClipValid(bgmNightSource);
        PlayIfClipValid(bgmDuskSource);
        PlayIfClipValid(windNightSource);
        PlayIfClipValid(windDuskSource);
    }

    private static void PlayIfClipValid(AudioSource src)
    {
        if (src != null && src.clip != null && !src.isPlaying)
        {
            src.Play();
        }
    }

    private AudioSource Create2DLoopSource(string childName, AudioClip clip, float pitch)
    {
        GameObject go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.pitch = pitch;
        src.volume = 0f;
        return src;
    }
}
