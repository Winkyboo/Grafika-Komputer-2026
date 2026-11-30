using TMPro;
using UnityEngine;

/// <summary>
/// First-person player controller using Unity's CharacterController and legacy Input Manager.
/// Handles WASD movement, responsive Space jumping, gravity, mouse look with cursor locking,
/// and E-key raycast interaction.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Horizontal walking speed in meters per second.")]
    [SerializeField] private float moveSpeed = 5f;

    [Tooltip("Maximum jump height in meters when pressing Space.")]
    [SerializeField] private float jumpHeight = 1.5f;

    [Tooltip("Downward acceleration due to gravity (negative value).")]
    [SerializeField] private float gravity = -18f;

    [Header("Mouse Look")]
    [Tooltip("First-person camera Transform. Auto-detects a child Camera or Camera.main if left empty.")]
    [SerializeField] private Transform cameraTransform;

    [Tooltip("Mouse look rotation sensitivity multiplier.")]
    [SerializeField] private float mouseSensitivity = 2f;

    [Tooltip("Maximum vertical look angle (up and down) in degrees.")]
    [SerializeField] private float maxLookAngle = 85f;

    [Header("Interaction")]
    [Tooltip("Maximum distance in meters from the camera to detect interactable objects.")]
    [SerializeField] private float interactDistance = 3.5f;

    [Tooltip("Physics layers checked by the interaction raycast (defaults to all layers).")]
    [SerializeField] private LayerMask interactLayerMask = ~0;

    [Tooltip("TextMeshPro UI element used to display the current interaction prompt.")]
    [SerializeField] private TMP_Text interactionPromptText;

    private CharacterController characterController;
    private Camera playerCamera;
    private float verticalVelocity;
    private float verticalRotation;
    private IInteractable currentInteractable;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        // Automatically find a camera if one wasn't assigned in the Inspector.
        if (cameraTransform == null)
        {
            Camera childCamera = GetComponentInChildren<Camera>();
            if (childCamera != null)
            {
                cameraTransform = childCamera.transform;
                playerCamera = childCamera;
            }
            else if (Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
                playerCamera = Camera.main;
            }
        }
        else
        {
            playerCamera = cameraTransform.GetComponent<Camera>();
        }
    }

    private void Start()
    {
        SetCursorLocked(true);

        // Preserve the camera's starting vertical angle so the view doesn't snap on Play.
        if (cameraTransform != null)
        {
            float initialPitch = cameraTransform.localEulerAngles.x;
            if (initialPitch > 180f)
            {
                initialPitch -= 360f;
            }
            verticalRotation = Mathf.Clamp(initialPitch, -maxLookAngle, maxLookAngle);
        }

        UpdatePromptText(null);
    }

    private void Update()
    {
        HandleCursorLock();
        HandleMouseLook();
        HandleMovement();
        HandleInteraction();
    }

    /// <summary>
    /// Allows unlocking the cursor with Escape and re-locking by clicking the game window.
    /// </summary>
    private void HandleCursorLock()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SetCursorLocked(false);
        }
        else if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
        {
            SetCursorLocked(true);
        }
    }

    /// <summary>
    /// Rotates the player body horizontally and the camera vertically using mouse input.
    /// </summary>
    private void HandleMouseLook()
    {
        if (!CanControlMovement() || cameraTransform == null)
        {
            return;
        }

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -maxLookAngle, maxLookAngle);

        cameraTransform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);
    }

    /// <summary>
    /// Moves the CharacterController using WASD / arrow keys, handles Space jumping, and applies gravity.
    /// Movement and jumping are disabled while viewing a non-FPS showcase camera or while the cursor is unlocked.
    /// </summary>
    private void HandleMovement()
    {
        bool isGrounded = characterController.isGrounded;

        // Keep a slight downward push while grounded so slopes and ground detection stay reliable.
        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        Vector3 moveDirection = Vector3.zero;

        if (CanControlMovement())
        {
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");

            moveDirection = (transform.right * horizontal) + (transform.forward * vertical);
            moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);

            if (isGrounded && Input.GetKeyDown(KeyCode.Space) && jumpHeight > 0f && gravity < 0f)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 finalVelocity = (moveDirection * moveSpeed) + (Vector3.up * verticalVelocity);
        characterController.Move(finalVelocity * Time.deltaTime);
    }

    /// <summary>
    /// Returns true only when the player is actively controlling the first-person camera with a locked cursor.
    /// </summary>
    private bool CanControlMovement()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            return false;
        }

        if (ShowcaseCameraManager.IsShowcaseCameraActive)
        {
            return false;
        }

        if (playerCamera != null && !playerCamera.enabled)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Casts a ray forward from the camera to detect IInteractable objects and triggers them with E.
    /// </summary>
    private void HandleInteraction()
    {
        if (ShowcaseCameraManager.IsShowcaseCameraActive || (playerCamera != null && !playerCamera.enabled))
        {
            currentInteractable = null;
            UpdatePromptText(null);
            return;
        }

        currentInteractable = null;

        if (cameraTransform != null)
        {
            Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactLayerMask))
            {
                // GetComponentInParent handles scripts placed either on the collider itself or on a parent root.
                currentInteractable = hit.collider.GetComponentInParent<IInteractable>();
            }
        }

        if (currentInteractable != null)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                currentInteractable.Interact();
            }

            // Refresh prompt after potential state change from Interact().
            UpdatePromptText(currentInteractable.GetPromptText());
        }
        else
        {
            UpdatePromptText(null);
        }
    }

    private void UpdatePromptText(string prompt)
    {
        if (interactionPromptText == null)
        {
            return;
        }

        bool hasPrompt = !string.IsNullOrEmpty(prompt);
        interactionPromptText.text = hasPrompt ? prompt : string.Empty;

        if (interactionPromptText.gameObject.activeSelf != hasPrompt)
        {
            interactionPromptText.gameObject.SetActive(hasPrompt);
        }
    }

    private void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void OnDrawGizmosSelected()
    {
        if (cameraTransform == null)
        {
            return;
        }

        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(cameraTransform.position, cameraTransform.forward * interactDistance);
    }
}
