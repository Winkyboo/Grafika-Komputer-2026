using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Dark Souls inspired Third-Person / First-Person player controller using CharacterController.
/// Features:
/// - Smooth Third-Person orbit camera with wall-collision SphereCast + [V] toggle to First-Person.
/// - Camera-relative WASD movement, Shift sprint, Space jump, gravity, and smooth character turning.
/// - Safe Animator parameter driving (Speed, IsGrounded, Jump, Emote) ready for Dark Fantasy Knight.
/// - [E] Interaction (center-raycast + TPS front-proximity assist) & [G] Gesture that triggers
///   the Fire Keeper's cute DS3 twirl reaction when nearby.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public enum CameraPerspective
    {
        ThirdPerson = 0,
        FirstPerson = 1
    }

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 3.2f;
    [SerializeField] private float sprintSpeed = 6.2f;
    [SerializeField] private float jumpHeight = 1.45f;
    [SerializeField] private float gravity = -18f;
    [SerializeField] private float characterTurnSpeed = 12f;

    [Header("Camera & Perspective ([V] Toggle)")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private CameraPerspective perspective = CameraPerspective.ThirdPerson;
    [SerializeField] private float mouseSensitivity = 2.2f;
    [SerializeField] private float minPitchTps = -35f;
    [SerializeField] private float maxPitchTps = 68f;
    [SerializeField] private float maxPitchFps = 82f;

    [Header("Third-Person Orbit")]
    [SerializeField] private Vector3 tpsPivotOffset = new Vector3(0.32f, 1.55f, 0f);
    [SerializeField] private float tpsCameraDistance = 3.4f;
    [SerializeField] private float tpsCameraCollisionRadius = 0.22f;
    [SerializeField] private LayerMask cameraCollisionMask = ~0;

    [Header("First-Person Eye")]
    [SerializeField] private Vector3 fpsEyeOffset = new Vector3(0f, 1.62f, 0.06f);

    [Header("Character Visual & Animation")]
    [Tooltip("Child GameObject holding the Dark Fantasy Knight (or fallback) mesh.")]
    [SerializeField] private Transform characterVisualRoot;
    [SerializeField] private Animator characterAnimator;

    [Header("Interaction & Gesture")]
    [SerializeField] private float interactDistance = 3.8f;
    [SerializeField] private float tpsProximityInteractRadius = 2.75f;
    [SerializeField] private LayerMask interactLayerMask = ~0;
    [SerializeField] private TMP_Text interactionPromptText;

    [Header("Audio (Footsteps & Jump Landing)")]
    [SerializeField] private AudioSource sfxAudioSource;
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private AudioClip jumpLandClip;
    [SerializeField] private float walkStepDistance = 1.55f;
    [SerializeField] private float runStepDistance = 1.95f;
    [Range(0f, 1f)] [SerializeField] private float walkStepVolume = 0.46f;
    [Range(0f, 1f)] [SerializeField] private float runStepVolume = 0.62f;
    [Range(0f, 1f)] [SerializeField] private float jumpLandVolume = 0.72f;

    private CharacterController characterController;
    private Camera playerCamera;
    private float verticalVelocity;
    private float cameraYaw;
    private float cameraPitch = 14f;
    private float currentCameraDistance;
    private IInteractable currentInteractable;
    private bool wasGrounded = true;
    private float airTime;
    private float peakFallSpeed;
    private float stepDistanceAccum;
    private int lastFootstepIndex = -1;

    private readonly HashSet<int> animatorParamHashes = new HashSet<int>();
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int EmoteHash = Animator.StringToHash("Emote");

    public CameraPerspective CurrentPerspective => perspective;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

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

        if (characterVisualRoot == null)
        {
            Transform foundVisual = transform.Find("PlayerVisual");
            if (foundVisual != null)
            {
                characterVisualRoot = foundVisual;
            }
        }

        if (characterAnimator == null && characterVisualRoot != null)
        {
            characterAnimator = characterVisualRoot.GetComponentInChildren<Animator>();
        }

        if (sfxAudioSource == null)
        {
            sfxAudioSource = GetComponent<AudioSource>();
        }

        CacheAnimatorParameters();
    }

    private void Start()
    {
        if (sfxAudioSource == null)
        {
            sfxAudioSource = GetComponent<AudioSource>();
        }

        CacheAnimatorParameters();

        cameraYaw = transform.eulerAngles.y;
        cameraPitch = perspective == CameraPerspective.ThirdPerson ? 14f : 0f;
        currentCameraDistance = tpsCameraDistance;

        ApplyPerspectiveVisibility();
        UpdateCameraTransform(immediate: true);
        SetCursorLocked(true);
        UpdatePromptText(null);
    }

    private void Update()
    {
        HandleCursorLock();
        HandlePerspectiveToggle();
        HandleMouseLook();
        HandleMovement();
        HandleGesture();
        HandleInteraction();
    }

    private void LateUpdate()
    {
        UpdateCameraTransform(immediate: false);
    }

    private void HandleCursorLock()
    {
        if (FirekeeperNPC.IsAnyDialogOpen)
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                SetCursorLocked(false);
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SetCursorLocked(false);
        }
        else if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
        {
            SetCursorLocked(true);
        }
    }

    private void HandlePerspectiveToggle()
    {
        if (FirekeeperNPC.IsAnyDialogOpen || ShowcaseCameraManager.IsShowcaseCameraActive)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.V))
        {
            perspective = perspective == CameraPerspective.ThirdPerson
                ? CameraPerspective.FirstPerson
                : CameraPerspective.ThirdPerson;

            if (perspective == CameraPerspective.FirstPerson)
            {
                // Align player body yaw with camera yaw when entering FPS
                transform.rotation = Quaternion.Euler(0f, cameraYaw, 0f);
                if (characterVisualRoot != null)
                {
                    characterVisualRoot.localRotation = Quaternion.identity;
                }
                cameraPitch = Mathf.Clamp(cameraPitch, -maxPitchFps, maxPitchFps);
            }
            else
            {
                cameraPitch = Mathf.Clamp(cameraPitch, minPitchTps, maxPitchTps);
            }

            ApplyPerspectiveVisibility();
        }
    }

    private void ApplyPerspectiveVisibility()
    {
        if (characterVisualRoot == null)
        {
            return;
        }

        bool showBody = perspective == CameraPerspective.ThirdPerson;
        characterVisualRoot.gameObject.SetActive(showBody);
    }

    private void HandleMouseLook()
    {
        if (!CanControlMovement() || cameraTransform == null)
        {
            return;
        }

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        cameraYaw += mouseX;
        cameraPitch -= mouseY;

        if (perspective == CameraPerspective.FirstPerson)
        {
            cameraPitch = Mathf.Clamp(cameraPitch, -maxPitchFps, maxPitchFps);
            transform.rotation = Quaternion.Euler(0f, cameraYaw, 0f);
        }
        else
        {
            cameraPitch = Mathf.Clamp(cameraPitch, minPitchTps, maxPitchTps);
        }
    }

    private void HandleMovement()
    {
        bool isGrounded = characterController.isGrounded;

        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        Vector3 moveDirection = Vector3.zero;
        float targetSpeed = 0f;
        float animSpeedParam = 0f;
        bool isSprinting = false;
        bool jumpedThisFrame = false;

        if (CanControlMovement())
        {
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");
            Vector3 inputDir = new Vector3(horizontal, 0f, vertical);

            if (inputDir.sqrMagnitude > 0.001f)
            {
                inputDir = Vector3.ClampMagnitude(inputDir, 1f);
                Quaternion yawRotation = Quaternion.Euler(0f, cameraYaw, 0f);
                moveDirection = yawRotation * inputDir;
                moveDirection.y = 0f;
                moveDirection.Normalize();

                isSprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                float inputMag = inputDir.magnitude;
                targetSpeed = (isSprinting ? sprintSpeed : walkSpeed) * inputMag;
                // Drive BlendTree cleanly: 0 = Idle, 0.5 = 100% pure Walk, 1.0 = 100% pure Run
                animSpeedParam = (isSprinting ? 1.0f : 0.5f) * inputMag;

                if (perspective == CameraPerspective.ThirdPerson && characterVisualRoot != null)
                {
                    Quaternion targetVisualRot = Quaternion.LookRotation(moveDirection, Vector3.up);
                    float rotLerp = 1f - Mathf.Exp(-characterTurnSpeed * Time.deltaTime);
                    characterVisualRoot.rotation = Quaternion.Slerp(characterVisualRoot.rotation, targetVisualRot, rotLerp);
                }
            }

            if (isGrounded && Input.GetKeyDown(KeyCode.Space) && jumpHeight > 0f && gravity < 0f)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                jumpedThisFrame = true;
                PlayFootstepSound(isSprinting: false, volumeScale: 0.65f);
            }
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 preMovePos = transform.position;
        Vector3 finalVelocity = (moveDirection * targetSpeed) + (Vector3.up * verticalVelocity);
        characterController.Move(finalVelocity * Time.deltaTime);

        bool nowGrounded = characterController.isGrounded;
        HandleMovementAudio(preMovePos, nowGrounded, isSprinting, jumpedThisFrame);

        UpdateAnimator(animSpeedParam, nowGrounded, jumpedThisFrame);
    }

    private void HandleMovementAudio(Vector3 preMovePos, bool nowGrounded, bool isSprinting, bool jumpedThisFrame)
    {
        if (!nowGrounded)
        {
            airTime += Time.deltaTime;
            if (verticalVelocity < 0f)
            {
                peakFallSpeed = Mathf.Max(peakFallSpeed, -verticalVelocity);
            }
            stepDistanceAccum = 0f;
        }
        else
        {
            // Trigger heavy armored landing thud when touching down from a jump/fall
            if (!wasGrounded && airTime > 0.16f && !jumpedThisFrame)
            {
                PlayJumpLandSound(peakFallSpeed);
                stepDistanceAccum = 0f;
            }
            else
            {
                Vector3 horizDelta = transform.position - preMovePos;
                horizDelta.y = 0f;
                float moved = horizDelta.magnitude;

                if (moved > 0.002f)
                {
                    stepDistanceAccum += moved;
                    float strideLen = isSprinting ? runStepDistance : walkStepDistance;
                    if (stepDistanceAccum >= strideLen)
                    {
                        stepDistanceAccum -= strideLen;
                        PlayFootstepSound(isSprinting, 1f);
                    }
                }
                else
                {
                    stepDistanceAccum = Mathf.Min(stepDistanceAccum, walkStepDistance * 0.55f);
                }
            }

            airTime = 0f;
            peakFallSpeed = 0f;
        }

        wasGrounded = nowGrounded;
    }

    private void PlayFootstepSound(bool isSprinting, float volumeScale)
    {
        if (sfxAudioSource == null || footstepClips == null || footstepClips.Length == 0)
        {
            return;
        }

        int idx = 0;
        if (footstepClips.Length > 1)
        {
            idx = Random.Range(0, footstepClips.Length);
            if (idx == lastFootstepIndex)
            {
                idx = (idx + 1) % footstepClips.Length;
            }
        }
        lastFootstepIndex = idx;

        AudioClip clip = footstepClips[idx];
        if (clip == null) return;

        sfxAudioSource.pitch = isSprinting ? Random.Range(0.98f, 1.12f) : Random.Range(0.92f, 1.06f);
        float vol = (isSprinting ? runStepVolume : walkStepVolume) * volumeScale;
        sfxAudioSource.PlayOneShot(clip, vol);
    }

    private void PlayJumpLandSound(float fallSpeed)
    {
        if (sfxAudioSource == null || jumpLandClip == null)
        {
            return;
        }

        float impactScale = Mathf.Clamp(fallSpeed / 9.0f, 0.65f, 1.15f);
        sfxAudioSource.pitch = Random.Range(0.93f, 1.05f);
        sfxAudioSource.PlayOneShot(jumpLandClip, Mathf.Clamp01(jumpLandVolume * impactScale));
    }

    private void HandleGesture()
    {
        if (!CanControlMovement())
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.G))
        {
            if (characterAnimator != null && animatorParamHashes.Contains(EmoteHash))
            {
                characterAnimator.SetTrigger(EmoteHash);
            }

            // Notify nearby Fire Keeper NPC(s) so she responds with her iconic cute DS3 twirl!
            FirekeeperNPC[] keepers = FindObjectsByType<FirekeeperNPC>();
            for (int i = 0; i < keepers.Length; i++)
            {
                keepers[i].TryReactToPlayerGesture(transform.position);
            }
        }
    }

    private void UpdateCameraTransform(bool immediate)
    {
        if (cameraTransform == null)
        {
            return;
        }

        if (perspective == CameraPerspective.FirstPerson)
        {
            cameraTransform.position = transform.TransformPoint(fpsEyeOffset);
            cameraTransform.rotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
            return;
        }

        // Third-Person orbit pivot around player shoulder
        Quaternion orbitRot = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
        Quaternion yawOnly = Quaternion.Euler(0f, cameraYaw, 0f);
        Vector3 pivotWorldPos = transform.position + (yawOnly * new Vector3(tpsPivotOffset.x, 0f, tpsPivotOffset.z)) + Vector3.up * tpsPivotOffset.y;

        Vector3 backDir = orbitRot * Vector3.back;
        float desiredDist = tpsCameraDistance;

        // Prevent camera clipping through courtyard walls, pillars, and trees
        if (Physics.SphereCast(
                pivotWorldPos,
                tpsCameraCollisionRadius,
                backDir,
                out RaycastHit hit,
                tpsCameraDistance,
                cameraCollisionMask,
                QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(transform) && hit.collider.transform != transform)
            {
                desiredDist = Mathf.Clamp(hit.distance - 0.12f, 0.65f, tpsCameraDistance);
            }
        }

        if (immediate)
        {
            currentCameraDistance = desiredDist;
        }
        else
        {
            float distLerp = 1f - Mathf.Exp(-14f * Time.deltaTime);
            currentCameraDistance = Mathf.Lerp(currentCameraDistance, desiredDist, distLerp);
        }

        cameraTransform.position = pivotWorldPos + backDir * currentCameraDistance;
        cameraTransform.rotation = orbitRot;
    }

    private void UpdateAnimator(float normalizedSpeed, bool isGrounded, bool jumped)
    {
        if (characterAnimator == null || characterAnimator.runtimeAnimatorController == null)
        {
            return;
        }

        if (animatorParamHashes.Contains(SpeedHash))
        {
            characterAnimator.SetFloat(SpeedHash, normalizedSpeed, 0.14f, Time.deltaTime);
        }

        if (animatorParamHashes.Contains(IsGroundedHash))
        {
            characterAnimator.SetBool(IsGroundedHash, isGrounded);
        }

        if (jumped && animatorParamHashes.Contains(JumpHash))
        {
            characterAnimator.SetTrigger(JumpHash);
        }
    }

    private void CacheAnimatorParameters()
    {
        animatorParamHashes.Clear();
        if (characterAnimator == null || characterAnimator.runtimeAnimatorController == null)
        {
            return;
        }

        AnimatorControllerParameter[] parameters = characterAnimator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            animatorParamHashes.Add(parameters[i].nameHash);
        }
    }

    private bool CanControlMovement()
    {
        if (FirekeeperNPC.IsAnyDialogOpen)
        {
            return false;
        }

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

    private void HandleInteraction()
    {
        if (ShowcaseCameraManager.IsShowcaseCameraActive || (playerCamera != null && !playerCamera.enabled))
        {
            currentInteractable = null;
            UpdatePromptText(null);
            return;
        }

        // If Fire Keeper dialogue is open, pressing [E] closes it cleanly
        if (FirekeeperNPC.IsAnyDialogOpen)
        {
            if (currentInteractable != null && Input.GetKeyDown(KeyCode.E))
            {
                currentInteractable.Interact();
            }
            UpdatePromptText(null);
            return;
        }

        currentInteractable = FindBestInteractable();

        if (currentInteractable != null)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                currentInteractable.Interact();
            }

            UpdatePromptText(FirekeeperNPC.IsAnyDialogOpen ? null : currentInteractable.GetPromptText());
        }
        else
        {
            UpdatePromptText(null);
        }
    }

    private IInteractable FindBestInteractable()
    {
        // 1. Primary: camera center raycast (with extra reach in TPS to account for camera offset)
        if (cameraTransform != null)
        {
            float rayRange = perspective == CameraPerspective.ThirdPerson
                ? interactDistance + currentCameraDistance
                : interactDistance;

            Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
            RaycastHit[] hits = Physics.RaycastAll(ray, rayRange, interactLayerMask, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < hits.Length; i++)
            {
                Transform hitTransform = hits[i].collider.transform;
                if (hitTransform == transform || hitTransform.IsChildOf(transform))
                {
                    continue;
                }

                IInteractable candidate = hits[i].collider.GetComponentInParent<IInteractable>();
                if (candidate != null)
                {
                    // Ensure the player character itself isn't too far away in TPS
                    float playerDist = Vector3.Distance(transform.position + Vector3.up, hits[i].point);
                    if (playerDist <= interactDistance + 1.2f)
                    {
                        return candidate;
                    }
                }
            }
        }

        // 2. Fallback in TPS: check nearby interactables right in front of the player
        if (perspective == CameraPerspective.ThirdPerson)
        {
            Vector3 probeCenter = transform.position + Vector3.up * 1.1f;
            Collider[] nearby = Physics.OverlapSphere(probeCenter, tpsProximityInteractRadius, interactLayerMask, QueryTriggerInteraction.Collide);
            IInteractable best = null;
            float bestScore = float.MaxValue;
            Vector3 forwardDir = characterVisualRoot != null ? characterVisualRoot.forward : transform.forward;

            for (int i = 0; i < nearby.Length; i++)
            {
                if (nearby[i].transform == transform || nearby[i].transform.IsChildOf(transform))
                {
                    continue;
                }

                IInteractable candidate = nearby[i].GetComponentInParent<IInteractable>();
                if (candidate == null)
                {
                    continue;
                }

                Vector3 toObj = nearby[i].bounds.center - probeCenter;
                float dist = toObj.magnitude;
                float dot = dist > 0.01f ? Vector3.Dot(forwardDir, toObj.normalized) : 1f;
                if (dot < -0.15f)
                {
                    continue;
                }

                float score = dist - dot * 0.6f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        return null;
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
