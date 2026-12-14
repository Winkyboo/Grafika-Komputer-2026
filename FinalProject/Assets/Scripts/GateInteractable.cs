using UnityEngine;

/// <summary>
/// Interactive double gate that smoothly rotates a left and right door around their local Y axes.
/// Attach this script to the gate root (or a door) with a Collider on the root or child meshes.
/// </summary>
public class GateInteractable : MonoBehaviour, IInteractable
{
    [Header("Door Transforms")]
    [Tooltip("Pivot Transform for the left gate door.")]
    [SerializeField] private Transform leftDoor;

    [Tooltip("Pivot Transform for the right gate door.")]
    [SerializeField] private Transform rightDoor;

    [Header("Rotation Settings")]
    [Tooltip("Local Y rotation offset (in degrees) applied to the left door when opened.")]
    [SerializeField] private float leftOpenAngle = -90f;

    [Tooltip("Local Y rotation offset (in degrees) applied to the right door when opened.")]
    [SerializeField] private float rightOpenAngle = 90f;

    [Tooltip("Smoothness speed of the opening and closing rotation.")]
    [SerializeField] private float rotationSpeed = 3f;

    [Header("State & Prompts")]
    [Tooltip("Whether the gate starts open when the scene begins.")]
    [SerializeField] private bool isOpen = false;

    [Tooltip("Prompt shown when the gate is closed.")]
    [SerializeField] private string openPrompt = "[E] Open Gate";

    [Tooltip("Prompt shown when the gate is open.")]
    [SerializeField] private string closePrompt = "[E] Close Gate";

    [Header("Audio")]
    [SerializeField] private AudioSource gateAudioSource;
    [SerializeField] private AudioClip gateMoveClip;
    [Range(0f, 1f)] [SerializeField] private float gateVolume = 0.78f;

    private Quaternion leftClosedRotation;
    private Quaternion leftOpenRotation;
    private Quaternion rightClosedRotation;
    private Quaternion rightOpenRotation;

    private const float SnapThresholdDegrees = 0.05f;

    private void Awake()
    {
        // Cache each door's initial closed pose and compute open targets relative to local Y.
        if (leftDoor != null)
        {
            leftClosedRotation = leftDoor.localRotation;
            leftOpenRotation = leftClosedRotation * Quaternion.Euler(0f, leftOpenAngle, 0f);
        }

        if (rightDoor != null)
        {
            rightClosedRotation = rightDoor.localRotation;
            rightOpenRotation = rightClosedRotation * Quaternion.Euler(0f, rightOpenAngle, 0f);
        }
    }

    private void Start()
    {
        if (isOpen)
        {
            if (leftDoor != null)
            {
                leftDoor.localRotation = leftOpenRotation;
            }

            if (rightDoor != null)
            {
                rightDoor.localRotation = rightOpenRotation;
            }
        }
    }

    private void Update()
    {
        // Framerate-independent exponential smoothing factor for Quaternion.Slerp.
        float lerpFactor = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);

        if (leftDoor != null)
        {
            RotateDoorTowards(leftDoor, isOpen ? leftOpenRotation : leftClosedRotation, lerpFactor);
        }

        if (rightDoor != null)
        {
            RotateDoorTowards(rightDoor, isOpen ? rightOpenRotation : rightClosedRotation, lerpFactor);
        }
    }

    /// <summary>
    /// Toggles the gate between opening and closing.
    /// </summary>
    public void Interact()
    {
        isOpen = !isOpen;
        if (gateAudioSource != null && gateMoveClip != null)
        {
            gateAudioSource.pitch = isOpen ? Random.Range(0.96f, 1.04f) : Random.Range(0.84f, 0.92f);
            gateAudioSource.PlayOneShot(gateMoveClip, gateVolume);
        }
    }

    /// <summary>
    /// Returns the appropriate interaction prompt based on the gate's current state.
    /// </summary>
    public string GetPromptText()
    {
        return isOpen ? closePrompt : openPrompt;
    }

    private static void RotateDoorTowards(Transform door, Quaternion targetRotation, float lerpFactor)
    {
        if (Quaternion.Angle(door.localRotation, targetRotation) <= SnapThresholdDegrees)
        {
            door.localRotation = targetRotation;
            return;
        }

        door.localRotation = Quaternion.Slerp(door.localRotation, targetRotation, lerpFactor);
    }
}
