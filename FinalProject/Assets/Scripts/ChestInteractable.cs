using UnityEngine;

/// <summary>
/// Interactive Dark Fantasy Treasure Chest implementing IInteractable.
/// Smoothly rotates its lid around an upright hinge pivot, fades in a warm
/// treasure glow light + golden sparkle burst when opened, and plays 3D spatial audio.
/// </summary>
public class ChestInteractable : MonoBehaviour, IInteractable
{
    [Header("Chest Lid")]
    [SerializeField] private Transform lidPivot;
    [Tooltip("Local X rotation angle (degrees) when opened. Negative tilts the lid back cleanly.")]
    [SerializeField] private float openAngleX = -95f;
    [SerializeField] private float openSpeed = 5.0f;

    [Header("Treasure Glow & VFX")]
    [SerializeField] private Light treasureLight;
    [SerializeField] private float openLightIntensity = 3.2f;
    [SerializeField] private ParticleSystem openSparkleVfx;

    [Header("Audio")]
    [SerializeField] private AudioSource chestAudioSource;
    [SerializeField] private AudioClip openCloseClip;
    [Range(0f, 1f)] [SerializeField] private float soundVolume = 0.65f;

    [Header("State & Prompts")]
    [SerializeField] private bool isOpen = false;
    [SerializeField] private string openPrompt = "[E] Buka Peti Relik";
    [SerializeField] private string closePrompt = "[E] Tutup Peti";

    private Quaternion closedRot;
    private Quaternion openRot;

    private void Awake()
    {
        if (lidPivot != null)
        {
            closedRot = lidPivot.localRotation;
            openRot = closedRot * Quaternion.Euler(openAngleX, 0f, 0f);
        }
    }

    private void Start()
    {
        if (lidPivot != null)
        {
            lidPivot.localRotation = isOpen ? openRot : closedRot;
        }

        if (treasureLight != null)
        {
            treasureLight.intensity = isOpen ? openLightIntensity : 0f;
            treasureLight.enabled = isOpen;
        }
    }

    private void Update()
    {
        float lerp = 1f - Mathf.Exp(-openSpeed * Time.deltaTime);

        if (lidPivot != null)
        {
            Quaternion target = isOpen ? openRot : closedRot;
            if (Quaternion.Angle(lidPivot.localRotation, target) <= 0.1f)
            {
                lidPivot.localRotation = target;
            }
            else
            {
                lidPivot.localRotation = Quaternion.Slerp(lidPivot.localRotation, target, lerp);
            }
        }

        if (treasureLight != null)
        {
            float targetIntensity = isOpen ? openLightIntensity : 0f;
            treasureLight.intensity = Mathf.Lerp(treasureLight.intensity, targetIntensity, lerp);
            treasureLight.enabled = treasureLight.intensity > 0.03f;
        }
    }

    public void Interact()
    {
        isOpen = !isOpen;

        if (isOpen && openSparkleVfx != null)
        {
            openSparkleVfx.Emit(24);
        }

        if (chestAudioSource != null && openCloseClip != null)
        {
            chestAudioSource.pitch = isOpen ? Random.Range(1.04f, 1.14f) : Random.Range(0.84f, 0.92f);
            chestAudioSource.PlayOneShot(openCloseClip, soundVolume);
        }
    }

    public string GetPromptText()
    {
        return isOpen ? closePrompt : openPrompt;
    }
}
