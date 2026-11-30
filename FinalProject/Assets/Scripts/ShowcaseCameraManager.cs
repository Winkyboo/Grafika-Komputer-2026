using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Runtime utility for switching between the first-person Player camera and static showcase camera angles,
/// plus toggling URP Post-Processing (ON/OFF) and Depth of Field (ON/OFF) from the exact same angle.
/// Uses legacy Input Manager keys: [1-4] Switch Camera, [P] Toggle Post-Processing, [F] Toggle Depth of Field.
/// </summary>
public class ShowcaseCameraManager : MonoBehaviour
{
    [Header("Player Camera & Controls")]
    [Tooltip("Main first-person Camera attached to the Player.")]
    [SerializeField] private Camera playerCamera;

    [Tooltip("PlayerController disabled while inspecting static showcase camera angles.")]
    [SerializeField] private PlayerController playerController;

    [Tooltip("Crosshair UI object hidden on cinematic showcase cameras.")]
    [SerializeField] private GameObject crosshairObject;

    [Tooltip("Interaction prompt UI object hidden on cinematic showcase cameras.")]
    [SerializeField] private GameObject interactionPromptObject;

    [Header("Showcase Cameras (Keys 2, 3, 4...)")]
    [Tooltip("Static showcase cameras representing additional viewing angles of the scene.")]
    [SerializeField] private Camera[] showcaseCameras;

    [Tooltip("Display names for each showcase camera.")]
    [SerializeField] private string[] showcaseLabels;

    [Tooltip("Whether Depth of Field automatically activates on each showcase camera.")]
    [SerializeField] private bool[] enableDofPerCamera;

    [Tooltip("Focus distance (in meters) used when Depth of Field is active on each showcase camera.")]
    [SerializeField] private float[] dofFocusDistances;

    [Header("Post-Processing & HUD")]
    [Tooltip("Global Volume containing Tonemapping, Color Adjustments, Bloom, and Depth of Field.")]
    [SerializeField] private Volume globalVolume;

    [Tooltip("Optional TMP_Text showing the active camera, Post-Processing state, and DoF state.")]
    [SerializeField] private TMP_Text statusText;

    /// <summary>
    /// True whenever a static showcase camera (non-FPS view) is currently active.
    /// </summary>
    public static bool IsShowcaseCameraActive { get; private set; }

    /// <summary>
    /// True when the first-person player camera (key 1) is active.
    /// </summary>
    public bool IsUsingPlayerCamera => activeCameraIndex == 0;

    private int activeCameraIndex = 0; // 0 = Player FPS, 1..N = Showcase Cameras
    private bool postProcessingEnabled = true;
    private bool depthOfFieldEnabled = false;
    private DepthOfField runtimeDof;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        IsShowcaseCameraActive = false;
    }

    private void OnDisable()
    {
        IsShowcaseCameraActive = false;
    }

    private void Start()
    {
        // Access globalVolume.profile (runtime clone) so toggling DoF in Play Mode does not overwrite the saved asset.
        if (globalVolume != null && globalVolume.profile != null)
        {
            globalVolume.profile.TryGet(out runtimeDof);
        }

        ApplyPostProcessingState(true);
        SelectCamera(0);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            SelectCamera(0);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            SelectCamera(1);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            SelectCamera(2);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            SelectCamera(3);
        }

        // Toggle URP Post-Processing ON/OFF from the exact same camera angle.
        if (Input.GetKeyDown(KeyCode.P))
        {
            ApplyPostProcessingState(!postProcessingEnabled);
            UpdateStatusText();
        }

        // Toggle Depth of Field ON/OFF manually.
        if (Input.GetKeyDown(KeyCode.F))
        {
            ApplyDepthOfFieldState(!depthOfFieldEnabled, GetCurrentFocusDistance());
            UpdateStatusText();
        }
    }

    /// <summary>
    /// Activates either the Player FPS camera (index 0) or a showcase camera (index 1..N).
    /// </summary>
    public void SelectCamera(int index)
    {
        int maxIndex = showcaseCameras != null ? showcaseCameras.Length : 0;
        if (index < 0 || index > maxIndex)
        {
            return;
        }

        activeCameraIndex = index;
        bool isPlayerCam = activeCameraIndex == 0;
        IsShowcaseCameraActive = !isPlayerCam;

        if (playerCamera != null)
        {
            playerCamera.enabled = isPlayerCam;
        }

        if (showcaseCameras != null)
        {
            for (int i = 0; i < showcaseCameras.Length; i++)
            {
                if (showcaseCameras[i] != null)
                {
                    showcaseCameras[i].enabled = (!isPlayerCam && i == activeCameraIndex - 1);
                }
            }
        }

        if (playerController != null)
        {
            playerController.enabled = isPlayerCam;
        }

        if (crosshairObject != null)
        {
            crosshairObject.SetActive(isPlayerCam);
        }

        if (!isPlayerCam && interactionPromptObject != null)
        {
            interactionPromptObject.SetActive(false);
        }

        // Auto-apply Depth of Field for close-up showcase shots and keep FPS view sharp by default.
        bool shouldEnableDof = false;
        float focusDist = 4.0f;

        if (!isPlayerCam)
        {
            int scIndex = activeCameraIndex - 1;
            if (enableDofPerCamera != null && scIndex < enableDofPerCamera.Length)
            {
                shouldEnableDof = enableDofPerCamera[scIndex];
            }
            if (dofFocusDistances != null && scIndex < dofFocusDistances.Length)
            {
                focusDist = dofFocusDistances[scIndex];
            }
        }

        ApplyDepthOfFieldState(shouldEnableDof, focusDist);
        UpdateStatusText();
    }

    private void ApplyPostProcessingState(bool enabled)
    {
        postProcessingEnabled = enabled;

        SetCameraPostProcessing(playerCamera, enabled);

        if (showcaseCameras != null)
        {
            for (int i = 0; i < showcaseCameras.Length; i++)
            {
                SetCameraPostProcessing(showcaseCameras[i], enabled);
            }
        }
    }

    private static void SetCameraPostProcessing(Camera cam, bool enabled)
    {
        if (cam == null)
        {
            return;
        }

        UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();
        if (camData != null)
        {
            camData.renderPostProcessing = enabled;
        }
    }

    private void ApplyDepthOfFieldState(bool enabled, float focusDistance)
    {
        depthOfFieldEnabled = enabled;

        if (runtimeDof != null)
        {
            runtimeDof.active = enabled;
            if (focusDistance > 0.1f)
            {
                runtimeDof.focusDistance.Override(focusDistance);
            }
        }
    }

    private float GetCurrentFocusDistance()
    {
        if (activeCameraIndex > 0 && dofFocusDistances != null && activeCameraIndex - 1 < dofFocusDistances.Length)
        {
            return dofFocusDistances[activeCameraIndex - 1];
        }
        return 4.0f;
    }

    private void UpdateStatusText()
    {
        if (statusText == null)
        {
            return;
        }

        string camName = "1. Player FPS";
        if (activeCameraIndex > 0)
        {
            int scIndex = activeCameraIndex - 1;
            if (showcaseLabels != null && scIndex < showcaseLabels.Length && !string.IsNullOrEmpty(showcaseLabels[scIndex]))
            {
                camName = $"{activeCameraIndex + 1}. {showcaseLabels[scIndex]}";
            }
            else
            {
                camName = $"{activeCameraIndex + 1}. Showcase";
            }
        }

        string ppState = postProcessingEnabled ? "ON" : "OFF";
        string dofState = depthOfFieldEnabled ? "ON" : "OFF";

        statusText.text = $"[1-4] Kamera: {camName}  |  [P] Post-FX: {ppState}  |  [F] DoF: {dofState}";
    }
}
