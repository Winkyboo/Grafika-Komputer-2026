using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// High-craft Dark Souls III Fire Keeper animation controller driving her authentic 136-bone skeleton.
///
/// Animation craftsmanship features:
/// - Per-bone frame-rate-independent quaternion smoothing so every state transition and interruption
///   crossfades like silk with ZERO sudden snaps.
/// - Authentic Firelink Shrine Idle: serene contrapposto hip/spine balance, staggered chest & shoulder
///   breathing, hands delicately clasped in front of her lower waist with softly curled fingers,
///   gentle look-at tracking, and living bonfire-draft sway on her long silver braid and black cape.
/// - Iconic Cute DS3 360° Twirl & Curtsy:
///   (1) Delicate plié anticipation dip & counter-wind,
///   (2) Silky 360° ballet pirouette with authentic dancer "head spotting" (head lags, then snaps
///       gracefully back to face you before the body finishes turning!), curved dress-holding arms,
///       and 2nd-order spring-damped skirt/cape/braid flare with overshoot settle,
///   (3) Adorable feminine curtsy with sweet head tilt and staggered hand-clasping settle.
/// - Iconic Cute DS3 Giggle: right hand floats smoothly in an arc near her lips/chin while shoulders
///   and head perform 3 soft, uneven laughing sighs.
/// - Iconic Serene DS3 Polite Bow: overlapping head -> upper chest -> lower spine wave down, serene
///   hold, then lower spine -> chest -> head wave back up while hands stay softly folded.
/// - Iconic Bashful Shy Turn-Away: hands lift softly toward her heart while head & shoulders turn
///   shyly aside with a gentle chin tuck before peeking back.
/// - Serene Blessing / Tend the Flame: lifts both hands gracefully toward the sky & Altar.
/// </summary>
public class FirekeeperAnimator : MonoBehaviour
{
    public enum PoseState
    {
        Idle,
        Bow,
        Twirl,
        Giggle,
        ShyTurn,
        Blessing
    }

    [Header("References")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Transform lookTarget;
    [SerializeField] private Animator mocapAnimator;

    [Header("Look-At Settings")]
    [SerializeField] private float lookAtDistance = 8.0f;
    [SerializeField] private float maxHeadYaw = 34f;
    [SerializeField] private float maxHeadPitch = 14f;
    [SerializeField] private float lookAtSmoothSpeed = 3.8f;

    [Header("Idle & Cloth/Hair Breeze")]
    [SerializeField] private float breathingSpeed = 1.42f;
    [SerializeField] private float windStrength = 0.85f;

    [Header("Motion Smoothing")]
    [Tooltip("Per-bone slerp damping for body joints (lower = silkier crossfades, higher = snappier).")]
    [SerializeField] private float bodySmoothSpeed = 10.5f;
    [Tooltip("Slower secondary follow speed for silver braid, cape, sleeves, and skirt inertia.")]
    [SerializeField] private float clothSmoothSpeed = 6.2f;

    private struct TrackedBone
    {
        public Transform Transform;
        public Quaternion RestLocalRotation;
        public Quaternion SmoothedLocalRotation;
        public float SmoothSpeed;
    }

    private readonly List<TrackedBone> trackedBones = new List<TrackedBone>();

    // Core skeleton
    private Transform pelvis;
    private Transform spine;
    private Transform spine1;
    private Transform spine2;
    private Transform neck;
    private Transform head;

    private Transform lClavicle;
    private Transform lUpperArm;
    private Transform lForearm;
    private Transform lHand;
    private Transform lMiddleFinger;

    private Transform rClavicle;
    private Transform rUpperArm;
    private Transform rForearm;
    private Transform rHand;
    private Transform rMiddleFinger;

    private Transform lThigh;
    private Transform lCalf;
    private Transform rThigh;
    private Transform rCalf;

    // Skirt, cape, sleeves, silver hair & fingers
    private Transform lSkirtThigh;
    private Transform rSkirtThigh;
    private Transform lSkirtKnee;
    private Transform rSkirtKnee;
    private Transform lSkirtCalf;
    private Transform rSkirtCalf;

    private readonly List<Transform> hairBraid = new List<Transform>();
    private readonly List<Transform> hairFront = new List<Transform>();
    private readonly List<Transform> capeLeft = new List<Transform>();
    private readonly List<Transform> capeRight = new List<Transform>();
    private readonly List<Transform> sleeveLeft = new List<Transform>();
    private readonly List<Transform> sleeveRight = new List<Transform>();
    private readonly List<Transform> leftFingers = new List<Transform>();
    private readonly List<Transform> rightFingers = new List<Transform>();

    private Quaternion visualRestLocalRotation;
    private Vector3 visualRestLocalPosition;

    private PoseState currentState = PoseState.Idle;
    private float stateTimer;
    private float stateDuration = 1f;

    // Damped continuous motion channels
    private float currentLookYaw;
    private float currentLookPitch;
    private float currentSpinY;
    private float currentVerticalBob;
    private float currentLateralShift;
    private float lastSpinAngle;

    // 2nd-order spring state for dramatic yet velvety cape/braid whip & settle during Twirl
    private float clothFlarePos;
    private float clothFlareVel;
    private float clothTwistPos;
    private float clothTwistVel;

    private float timeSeed;
    private float leftSideSign = -1f;
    private bool initialized;
    private bool hasFirstPoseFrame;

    public PoseState CurrentState => currentState;
    public bool IsPlayingReaction => currentState != PoseState.Idle;

    private void Start()
    {
        InitializeSkeleton();
    }

    public void InitializeSkeleton()
    {
        if (initialized) return;

        if (visualRoot == null)
        {
            visualRoot = transform.childCount > 0 ? transform.GetChild(0) : transform;
        }

        visualRestLocalRotation = visualRoot.localRotation;
        visualRestLocalPosition = visualRoot.localPosition;
        timeSeed = Random.Range(0f, 10f);

        if (mocapAnimator == null)
        {
            mocapAnimator = GetComponentInChildren<Animator>();
        }
        if (mocapAnimator != null)
        {
            mocapAnimator.enabled = false;
        }

        if (lookTarget == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) lookTarget = playerObj.transform;
        }

        Transform searchRoot = visualRoot;

        // Register bones strictly parent-before-child!
        pelvis = RegisterBone(FindBone(searchRoot, "Pelvis"), bodySmoothSpeed);
        spine = RegisterBone(FindBone(searchRoot, "Spine"), bodySmoothSpeed);
        spine1 = RegisterBone(FindBone(searchRoot, "Spine1"), bodySmoothSpeed);
        spine2 = RegisterBone(FindBone(searchRoot, "Spine2"), bodySmoothSpeed);
        neck = RegisterBone(FindBone(searchRoot, "Neck"), bodySmoothSpeed * 1.1f);
        head = RegisterBone(FindBone(searchRoot, "Head"), bodySmoothSpeed * 1.15f);

        lClavicle = RegisterBone(FindBone(searchRoot, "L_Clavicle"), bodySmoothSpeed);
        lUpperArm = RegisterBone(FindBone(searchRoot, "L_UpperArm"), bodySmoothSpeed);
        lForearm = RegisterBone(FindBone(searchRoot, "L_Forearm"), bodySmoothSpeed);
        lHand = RegisterBone(FindBone(searchRoot, "L_Hand_") ?? FindBone(searchRoot, "L_Hand"), bodySmoothSpeed);
        lMiddleFinger = FindBone(searchRoot, "L_Finger2");

        rClavicle = RegisterBone(FindBone(searchRoot, "R_Clavicle"), bodySmoothSpeed);
        rUpperArm = RegisterBone(FindBone(searchRoot, "R_UpperArm"), bodySmoothSpeed);
        rForearm = RegisterBone(FindBone(searchRoot, "R_Forearm"), bodySmoothSpeed);
        rHand = RegisterBone(FindBone(searchRoot, "R_Hand") ?? FindBone(searchRoot, "R_Hand_"), bodySmoothSpeed);
        rMiddleFinger = FindBone(searchRoot, "R_Finger2");

        // Natural delicate finger curl across all fingers so hands look soft & feminine (never stiff paddles!)
        RegisterChain(searchRoot, leftFingers, new[]
        {
            "L_Finger1", "L_Finger11", "L_Finger12",
            "L_Finger2", "L_Finger21", "L_Finger22",
            "L_Finger3", "L_Finger31", "L_Finger32",
            "L_Finger4", "L_Finger41", "L_Finger42"
        }, bodySmoothSpeed);
        RegisterChain(searchRoot, rightFingers, new[]
        {
            "R_Finger1", "R_Finger11", "R_Finger12",
            "R_Finger2", "R_Finger21", "R_Finger22",
            "R_Finger3", "R_Finger31", "R_Finger32",
            "R_Finger4", "R_Finger41", "R_Finger42"
        }, bodySmoothSpeed);

        lThigh = RegisterBone(FindBone(searchRoot, "L_Thigh"), bodySmoothSpeed);
        lCalf = RegisterBone(FindBone(searchRoot, "L_Calf"), bodySmoothSpeed);
        rThigh = RegisterBone(FindBone(searchRoot, "R_Thigh"), bodySmoothSpeed);
        rCalf = RegisterBone(FindBone(searchRoot, "R_Calf"), bodySmoothSpeed);

        lSkirtThigh = RegisterBone(FindBone(searchRoot, "L_Thigh_Skirt"), clothSmoothSpeed);
        rSkirtThigh = RegisterBone(FindBone(searchRoot, "R_Thigh_Skirt"), clothSmoothSpeed);
        lSkirtKnee = RegisterBone(FindBone(searchRoot, "L_Knee_Skirt"), clothSmoothSpeed);
        rSkirtKnee = RegisterBone(FindBone(searchRoot, "R_Knee_Skirt"), clothSmoothSpeed);
        lSkirtCalf = RegisterBone(FindBone(searchRoot, "L_Calf_Skirt"), clothSmoothSpeed);
        rSkirtCalf = RegisterBone(FindBone(searchRoot, "R_Calf_Skirt"), clothSmoothSpeed);

        if (lUpperArm != null && spine2 != null)
        {
            float dot = Vector3.Dot(lUpperArm.position - spine2.position, transform.right);
            if (Mathf.Abs(dot) > 0.01f) leftSideSign = Mathf.Sign(dot);
        }

        RegisterChain(searchRoot, hairBraid, new[]
        {
            "hair braid a", "hair braid b", "hair braid c", "hair braid d",
            "hair braid e", "hair braid f", "hair braid g", "hair braid h"
        }, clothSmoothSpeed);
        RegisterChain(searchRoot, hairFront, new[]
        {
            "hair front a", "hair front b", "hair front c",
            "hair front d", "hair front e", "hair front g"
        }, clothSmoothSpeed);
        RegisterChain(searchRoot, capeLeft, new[] { "cape left a", "cape left b", "cape left c", "cape left d" }, clothSmoothSpeed);
        RegisterChain(searchRoot, capeRight, new[] { "cape right a", "cape right b", "cape right c", "cape right d" }, clothSmoothSpeed);
        RegisterChain(searchRoot, sleeveLeft, new[] { "sleeve left a", "sleeve left b" }, clothSmoothSpeed);
        RegisterChain(searchRoot, sleeveRight, new[] { "sleeve right a", "sleeve right b" }, clothSmoothSpeed);

        initialized = true;
    }

    public void PlayBow(float duration = 3.0f) => StartPose(PoseState.Bow, duration);
    public void PlayCuteTwirl(float duration = 3.35f) => StartPose(PoseState.Twirl, duration);
    public void PlayCuteGiggle(float duration = 3.1f) => StartPose(PoseState.Giggle, duration);
    public void PlayShyTurn(float duration = 3.1f) => StartPose(PoseState.ShyTurn, duration);
    public void PlayBlessing(float duration = 3.0f) => StartPose(PoseState.Blessing, duration);

    private void StartPose(PoseState state, float duration)
    {
        currentState = state;
        stateTimer = 0f;
        stateDuration = Mathf.Max(1.4f, duration);
        if (state == PoseState.Twirl)
        {
            currentSpinY = Mathf.Repeat(currentSpinY, 360f);
            if (currentSpinY > 180f) currentSpinY -= 360f;
            lastSpinAngle = currentSpinY;
        }
    }

    private void LateUpdate()
    {
        if (!initialized) InitializeSkeleton();

        float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);
        float t = Time.time + timeSeed;

        // 1. Temporarily reset tracked bones to FBX bind pose to compute clean target pose
        for (int i = 0; i < trackedBones.Count; i++)
        {
            if (trackedBones[i].Transform != null)
            {
                trackedBones[i].Transform.localRotation = trackedBones[i].RestLocalRotation;
            }
        }

        // Advance active one-shot reaction
        float u = 0f;
        if (currentState != PoseState.Idle)
        {
            stateTimer += dt;
            u = Mathf.Clamp01(stateTimer / stateDuration);
            if (stateTimer >= stateDuration)
            {
                currentState = PoseState.Idle;
                stateTimer = 0f;
                u = 0f;
                currentSpinY = 0f;
                lastSpinAngle = 0f;
            }
        }

        // 2. Evaluate choreography curves (with authentic overlapping timing!)
        float bowTorsoW = 0f;
        float bowHeadW = 0f;
        float twirlArmsW = 0f;
        float giggleW = 0f;
        float shyTorsoW = 0f;
        float shyHeadW = 0f;
        float blessingW = 0f;

        float targetSpinY = 0f;
        float targetVertBob = 0f;
        float targetLatShift = 0f;
        float extraHeadTilt = 0f;
        float extraHeadYaw = 0f;
        float extraTorsoRoll = 0f;
        float gigglePulse = 0f;

        switch (currentState)
        {
            case PoseState.Bow:
                // Classic DS3 Firelink Bow: head dips ahead of spine, holds serenely, rises last
                bowHeadW = BellCurve(u, 0.22f, 0.74f);
                bowTorsoW = BellCurve(u, 0.30f, 0.64f);
                targetVertBob = -0.038f * bowTorsoW;
                break;

            case PoseState.Twirl:
                // Iconic DS3 Fire Keeper Cute Pirouette & Curtsy:
                // 0.00-0.15: Delicate plié anticipation dip + gentle counter-wind (-15°)
                // 0.15-0.63: Silky ballet 360° spin with authentic dancer HEAD SPOTTING!
                // 0.63-1.00: Adorable feminine curtsy dip + shy side head tilt + serene settle
                if (u < 0.15f)
                {
                    float a = SmoothStep01(u / 0.15f);
                    targetSpinY = -15f * Mathf.Sin(a * Mathf.PI * 0.5f);
                    targetVertBob = -0.036f * a;
                    twirlArmsW = a * 0.75f;
                    extraHeadYaw = 15f * a; // Spotting: eyes stay locked gently on player during wind-up
                    extraHeadTilt = -6f * a;
                }
                else if (u < 0.63f)
                {
                    float s = (u - 0.15f) / 0.48f;
                    float eased = EaseInOutQuint(s);
                    targetSpinY = Mathf.Lerp(-15f, 360f, eased);
                    float arc = Mathf.Sin(s * Mathf.PI);
                    targetVertBob = Mathf.Lerp(-0.036f, 0.042f, arc);
                    twirlArmsW = Mathf.Lerp(0.75f, 1.0f, arc);
                    extraTorsoRoll = 5.5f * arc;
                    extraHeadTilt = 11f * arc;

                    // Authentic ballet head spotting: head trails behind during first half, then leads back to player!
                    if (s < 0.42f)
                    {
                        float lag = SmoothStep01(s / 0.42f);
                        extraHeadYaw = Mathf.Lerp(15f, -32f, lag);
                    }
                    else
                    {
                        float snapBack = SmoothStep01((s - 0.42f) / 0.58f);
                        extraHeadYaw = Mathf.Lerp(32f, 0f, snapBack);
                    }
                }
                else
                {
                    float c = (u - 0.63f) / 0.37f;
                    float curtsyEnv = BellCurve(c, 0.32f, 0.62f);
                    targetSpinY = 360f;
                    bowTorsoW = curtsyEnv * 0.62f;
                    bowHeadW = BellCurve(c, 0.25f, 0.72f) * 0.78f;
                    twirlArmsW = (1f - SmoothStep01(c * 1.15f)) * 0.65f;
                    targetVertBob = -0.068f * curtsyEnv;
                    extraHeadTilt = -14f * curtsyEnv;
                    extraTorsoRoll = -4.5f * curtsyEnv;
                }
                break;

            case PoseState.Giggle:
                // Iconic DS3 Cute Bashful Giggle: dainty right hand to lips + 3 uneven soft giggling sighs
                giggleW = BellCurve(u, 0.22f, 0.76f);
                float gp = Mathf.Clamp01((u - 0.20f) / 0.56f);
                // 3 gentle decaying pulses (natural human chuckle, never robotic!)
                float decay = Mathf.Lerp(1.0f, 0.45f, gp);
                gigglePulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(gp * Mathf.PI * 3f)), 1.5f) * decay * giggleW;
                extraHeadTilt = (12f + gigglePulse * 7f) * giggleW;
                extraHeadYaw = Mathf.Sin(gp * Mathf.PI * 1.5f) * 8f * giggleW;
                targetVertBob = gigglePulse * 0.015f;
                targetLatShift = 0.022f * giggleW;
                break;

            case PoseState.ShyTurn:
                // Iconic DS3 Shy Turn-Away: head turns shyly first, torso follows softly
                shyHeadW = BellCurve(u, 0.20f, 0.78f);
                shyTorsoW = BellCurve(u, 0.28f, 0.68f);
                extraHeadYaw = -36f * shyHeadW;
                extraHeadTilt = 11f * shyHeadW;
                targetLatShift = -0.020f * shyTorsoW;
                break;

            case PoseState.Blessing:
                blessingW = BellCurve(u, 0.26f, 0.72f);
                targetVertBob = 0.026f * blessingW;
                break;
        }

        // Smooth visual root channels
        float rootLerp = 1f - Mathf.Exp(-14f * dt);
        currentSpinY = currentState == PoseState.Twirl ? targetSpinY : Mathf.Lerp(currentSpinY, targetSpinY, rootLerp);
        currentVerticalBob = Mathf.Lerp(currentVerticalBob, targetVertBob, rootLerp);
        currentLateralShift = Mathf.Lerp(currentLateralShift, targetLatShift, rootLerp);

        // 2nd-order underdamped spring for cloth/braid flare & trailing whip (gives authentic momentum & settle!)
        float instSpinRate = (currentSpinY - lastSpinAngle) / dt;
        lastSpinAngle = currentSpinY;
        float spinInput = Mathf.Clamp(instSpinRate / 480f, -1.3f, 1.5f);

        StepSpring(ref clothFlarePos, ref clothFlareVel, Mathf.Abs(spinInput), stiffness: 38f, damping: 6.8f, dt);
        StepSpring(ref clothTwistPos, ref clothTwistVel, spinInput, stiffness: 32f, damping: 5.8f, dt);

        float spinFlare = Mathf.Clamp01(clothFlarePos);

        // Serene Firelink contrapposto sway + staggered chest/shoulder breathing
        float idleWeightSway = Mathf.Sin(t * 0.48f);
        float breath = Mathf.Sin(t * breathingSpeed);
        float breathDelayed = Mathf.Sin(t * breathingSpeed - 0.55f);

        if (visualRoot != null && visualRoot != transform)
        {
            visualRoot.localRotation = Quaternion.Euler(0f, currentSpinY, 0f) * visualRestLocalRotation;
            visualRoot.localPosition = visualRestLocalPosition + new Vector3(
                currentLateralShift + idleWeightSway * 0.014f,
                currentVerticalBob,
                0f);
        }

        Vector3 charRight = transform.right;
        Vector3 charUp = transform.up;
        Vector3 charForward = transform.forward;
        if (Mathf.Abs(currentSpinY) > 0.01f)
        {
            Quaternion spinQ = Quaternion.AngleAxis(currentSpinY, charUp);
            charRight = spinQ * charRight;
            charForward = spinQ * charForward;
        }

        Vector3 leftDir = charRight * leftSideSign;
        Vector3 rightDir = -leftDir;

        // 3. Organic Pelvis & S-Curve Spine
        float hipRoll = idleWeightSway * 2.1f + (giggleW * 2.8f);
        RotateCharSpace(pelvis, charRight, charUp, charForward, bowTorsoW * 5f, -6f * shyTorsoW, hipRoll);

        float spinePitch = (breath * 0.7f) + (bowTorsoW * 8.5f) + (gigglePulse * 2.6f) - (blessingW * 3.5f);
        float spine1Pitch = (breath * 1.0f) + (bowTorsoW * 11.5f) + (gigglePulse * 3.0f) - (blessingW * 4.5f);
        float spine2Pitch = (breathDelayed * 1.3f) + (bowTorsoW * 10.5f) + (gigglePulse * 3.4f) - (blessingW * 5.5f);
        float spineYaw = -16f * shyTorsoW + idleWeightSway * 1.8f;
        float spineCounterRoll = -hipRoll * 0.75f + extraTorsoRoll + (giggleW * 3.2f);

        RotateCharSpace(spine, charRight, charUp, charForward, spinePitch, spineYaw * 0.35f, spineCounterRoll * 0.4f);
        RotateCharSpace(spine1, charRight, charUp, charForward, spine1Pitch, spineYaw * 0.35f, spineCounterRoll * 0.5f);
        RotateCharSpace(spine2, charRight, charUp, charForward, spine2Pitch, spineYaw * 0.30f, spineCounterRoll * 0.6f);

        // Soft clavicles rise slightly with breath, giggle & blessing
        RotateCharSpace(lClavicle, charRight, charUp, charForward, 0f, 0f, (breathDelayed * 1.0f + gigglePulse * 4.5f + blessingW * 7f) * -leftSideSign);
        RotateCharSpace(rClavicle, charRight, charUp, charForward, 0f, 0f, (breathDelayed * 1.0f + gigglePulse * 4.5f + blessingW * 7f) * leftSideSign);

        // Graceful knee flex during curtsy / anticipation / bow
        float kneeFlex = Mathf.Clamp01(bowTorsoW * 0.85f + Mathf.Max(0f, -currentVerticalBob * 13f));
        if (kneeFlex > 0.001f)
        {
            float bend = kneeFlex * 14f;
            RotateCharSpace(lThigh, charRight, charUp, charForward, -bend * 0.48f, 0f, 0f);
            RotateCharSpace(lCalf, charRight, charUp, charForward, bend, 0f, 0f);
            RotateCharSpace(rThigh, charRight, charUp, charForward, -bend * 0.48f, 0f, 0f);
            RotateCharSpace(rCalf, charRight, charUp, charForward, bend, 0f, 0f);
        }

        // Skirt billow during pirouette & curtsy
        if (spinFlare > 0.005f || kneeFlex > 0.01f)
        {
            float skirtOut = spinFlare * 16f + kneeFlex * 4f;
            float skirtBack = -spinFlare * 7f;
            RotateCharSpace(lSkirtThigh, charRight, charUp, charForward, skirtBack, 0f, skirtOut * leftSideSign);
            RotateCharSpace(rSkirtThigh, charRight, charUp, charForward, skirtBack, 0f, -skirtOut * leftSideSign);
            RotateCharSpace(lSkirtKnee, charRight, charUp, charForward, skirtBack * 1.2f, 0f, skirtOut * 0.85f * leftSideSign);
            RotateCharSpace(rSkirtKnee, charRight, charUp, charForward, skirtBack * 1.2f, 0f, -skirtOut * 0.85f * leftSideSign);
            RotateCharSpace(lSkirtCalf, charRight, charUp, charForward, skirtBack * 1.3f, 0f, skirtOut * 0.65f * leftSideSign);
            RotateCharSpace(rSkirtCalf, charRight, charUp, charForward, skirtBack * 1.3f, 0f, -skirtOut * 0.65f * leftSideSign);
        }

        // 4. Serene Head, Look-At & Ballet Spotting
        float lookSuppress = Mathf.Clamp01((currentState == PoseState.Twirl ? 1f : 0f) + shyHeadW);
        UpdateLookAtAngles(dt, lookSuppress);

        float idleHeadTilt = 3.5f + Mathf.Sin(t * 0.42f + 1.1f) * 2.2f;
        float neckPitch = (bowHeadW * 8f) + (shyHeadW * 5f) - (blessingW * 7f) + currentLookPitch * 0.45f;
        float headPitch = (breathDelayed * -1.1f) + (bowHeadW * 12f) + (shyHeadW * 8f) + (gigglePulse * 4.5f) - (blessingW * 11f) + currentLookPitch * 0.55f;
        float headYaw = (currentLookYaw * 0.65f) + extraHeadYaw + (Mathf.Sin(t * 0.36f) * 2.6f * (1f - lookSuppress));
        float headRoll = idleHeadTilt * (1f - spinFlare) + extraHeadTilt;

        RotateCharSpace(neck, charRight, charUp, charForward, neckPitch, currentLookYaw * 0.35f + extraHeadYaw * 0.30f, headRoll * 0.30f);
        RotateCharSpace(head, charRight, charUp, charForward, headPitch, headYaw, headRoll * 0.70f);

        // 5. Analytic 2-Bone Graceful Arm Solver + Delicate Finger Curl
        PoseArmsAndFingers(
            charRight, charUp, charForward, leftDir, rightDir,
            breathDelayed, twirlArmsW, giggleW, shyTorsoW, blessingW, bowTorsoW, gigglePulse);

        // 6. Spring-Damped Secondary Silver Braid, Front Hair, Flowing Black Cape & Sleeves
        float breeze1 = Mathf.Sin(t * 1.65f) * windStrength;
        float breeze2 = Mathf.Sin(t * 2.25f + 0.85f) * windStrength;

        for (int i = 0; i < hairBraid.Count; i++)
        {
            float seg = (i + 1f) / hairBraid.Count;
            float phase = i * 0.46f;
            float pitch = Mathf.Sin(t * 1.85f - phase) * (2.2f + seg * 3.4f) * windStrength
                        - (spinFlare * (11f + seg * 20f))
                        - (bowHeadW * seg * 5.0f);
            float roll = Mathf.Cos(t * 1.40f - phase) * (1.8f + seg * 2.8f) * windStrength
                       + (clothTwistPos * (12f + seg * 16f));
            RotateCharSpace(hairBraid[i], charRight, charUp, charForward, pitch, 0f, roll);
        }

        for (int i = 0; i < hairFront.Count; i++)
        {
            float pitch = breeze1 * 2.0f - (spinFlare * 6f);
            float roll = breeze2 * 2.2f + (clothTwistPos * 9f);
            RotateCharSpace(hairFront[i], charRight, charUp, charForward, pitch, 0f, roll);
        }

        for (int i = 0; i < capeLeft.Count; i++)
        {
            float seg = (i + 1f) / capeLeft.Count;
            float wave = Mathf.Sin(t * 1.80f - i * 0.65f) * (2.5f + seg * 3.8f) * windStrength;
            float flareBack = -(spinFlare * (13f + seg * 22f)) - (blessingW * seg * 5f);
            float flareOut = (spinFlare * (9f + seg * 14f)) * leftSideSign;
            RotateCharSpace(capeLeft[i], charRight, charUp, charForward, wave + flareBack, 0f, flareOut + breeze2 * 1.5f);
        }

        for (int i = 0; i < capeRight.Count; i++)
        {
            float seg = (i + 1f) / capeRight.Count;
            float wave = Mathf.Sin(t * 1.80f - i * 0.65f + 0.55f) * (2.5f + seg * 3.8f) * windStrength;
            float flareBack = -(spinFlare * (13f + seg * 22f)) - (blessingW * seg * 5f);
            float flareOut = -(spinFlare * (9f + seg * 14f)) * leftSideSign;
            RotateCharSpace(capeRight[i], charRight, charUp, charForward, wave + flareBack, 0f, flareOut - breeze2 * 1.5f);
        }

        for (int i = 0; i < sleeveLeft.Count; i++)
        {
            RotateCharSpace(sleeveLeft[i], charRight, charUp, charForward, breeze1 * 2.5f, 0f, clothTwistPos * 14f);
        }

        for (int i = 0; i < sleeveRight.Count; i++)
        {
            RotateCharSpace(sleeveRight[i], charRight, charUp, charForward, breeze2 * 2.5f, 0f, -clothTwistPos * 14f);
        }

        // 7. Apply per-bone silky quaternion smoothing! (Guarantees zero snaps across any state transition)
        for (int i = 0; i < trackedBones.Count; i++)
        {
            TrackedBone tb = trackedBones[i];
            if (tb.Transform == null) continue;

            Quaternion targetLocal = tb.Transform.localRotation;
            if (!hasFirstPoseFrame)
            {
                tb.SmoothedLocalRotation = targetLocal;
            }
            else
            {
                float alpha = 1f - Mathf.Exp(-tb.SmoothSpeed * dt);
                tb.SmoothedLocalRotation = Quaternion.Slerp(tb.SmoothedLocalRotation, targetLocal, alpha);
            }

            tb.Transform.localRotation = tb.SmoothedLocalRotation;
            trackedBones[i] = tb;
        }

        hasFirstPoseFrame = true;
    }

    private void PoseArmsAndFingers(
        Vector3 charRight,
        Vector3 charUp,
        Vector3 charForward,
        Vector3 leftDir,
        Vector3 rightDir,
        float breath,
        float twirlWeight,
        float giggleWeight,
        float shyWeight,
        float blessingWeight,
        float bowWeight,
        float gigglePulse)
    {
        if (lUpperArm == null || lForearm == null || lHand == null ||
            rUpperArm == null || rForearm == null || rHand == null)
        {
            return;
        }

        Vector3 chestCenter = spine2 != null ? spine2.position : transform.position + charUp * 1.32f;
        Vector3 waistCenter = spine != null ? spine.position : transform.position + charUp * 1.00f;
        Vector3 chinAnchor = head != null
            ? head.position - charUp * 0.055f + charForward * 0.145f
            : chestCenter + charUp * 0.24f + charForward * 0.14f;

        // 1) Firelink Shrine Idle: relaxed elbows gently near ribs, hands clasped delicately in front of lower waist
        Vector3 lUpperIdleDir = (leftDir * 0.12f - charUp * 0.96f + charForward * (0.24f + bowWeight * 0.12f)).normalized;
        Vector3 rUpperIdleDir = (rightDir * 0.12f - charUp * 0.96f + charForward * (0.24f + bowWeight * 0.12f)).normalized;

        Vector3 idleClaspTarget = waistCenter + charForward * (0.195f + breath * 0.010f) + charUp * (0.015f + bowWeight * 0.045f);
        Vector3 lHandTargetIdle = idleClaspTarget + leftDir * 0.020f;
        Vector3 rHandTargetIdle = idleClaspTarget + rightDir * 0.010f + charForward * 0.016f;

        // 2) Graceful Twirl: curved, delicate gown-holding arms near hips (NOT stiff airplane arms!)
        Vector3 lUpperTwirlDir = (leftDir * 0.42f - charUp * 0.84f + charForward * 0.34f).normalized;
        Vector3 rUpperTwirlDir = (rightDir * 0.42f - charUp * 0.84f + charForward * 0.34f).normalized;
        Vector3 lHandTargetTwirl = waistCenter + leftDir * 0.34f + charForward * 0.24f + charUp * 0.06f;
        Vector3 rHandTargetTwirl = waistCenter + rightDir * 0.34f + charForward * 0.24f + charUp * 0.06f;

        // 3) Cute Bashful Giggle: dainty right hand arcs softly to lips/chin, left hand cradles softly over lower chest
        Vector3 lUpperGiggleDir = (leftDir * 0.12f - charUp * 0.90f + charForward * 0.40f).normalized;
        Vector3 rUpperGiggleDir = (rightDir * 0.16f - charUp * 0.46f + charForward * 0.87f).normalized;
        Vector3 lHandTargetGiggle = chestCenter + charForward * 0.185f - charUp * 0.11f;
        Vector3 rHandTargetGiggle = chinAnchor + rightDir * 0.030f + charUp * (gigglePulse * 0.020f);

        // 4) Shy Turn-Away: both hands softly lifted together near her heart
        Vector3 lUpperShyDir = (leftDir * 0.11f - charUp * 0.85f + charForward * 0.51f).normalized;
        Vector3 rUpperShyDir = (rightDir * 0.11f - charUp * 0.85f + charForward * 0.51f).normalized;
        Vector3 shyClaspTarget = chestCenter + charForward * 0.20f - charUp * 0.07f;
        Vector3 lHandTargetShy = shyClaspTarget + leftDir * 0.016f;
        Vector3 rHandTargetShy = shyClaspTarget + rightDir * 0.016f + charForward * 0.015f;

        // 5) Serene Blessing: graceful offering upward toward the sky & Altar
        Vector3 lUpperBlessDir = (leftDir * 0.24f + charUp * 0.16f + charForward * 0.95f).normalized;
        Vector3 rUpperBlessDir = (rightDir * 0.24f + charUp * 0.16f + charForward * 0.95f).normalized;
        Vector3 lHandTargetBless = chestCenter + leftDir * 0.18f + charForward * 0.46f + charUp * 0.24f;
        Vector3 rHandTargetBless = chestCenter + rightDir * 0.18f + charForward * 0.46f + charUp * 0.24f;

        Vector3 lUpperFinal = lUpperIdleDir;
        Vector3 rUpperFinal = rUpperIdleDir;
        Vector3 lHandTarget = lHandTargetIdle;
        Vector3 rHandTarget = rHandTargetIdle;

        if (twirlWeight > 0.001f)
        {
            lUpperFinal = Vector3.Slerp(lUpperFinal, lUpperTwirlDir, twirlWeight);
            rUpperFinal = Vector3.Slerp(rUpperFinal, rUpperTwirlDir, twirlWeight);
            lHandTarget = Vector3.Lerp(lHandTarget, lHandTargetTwirl, twirlWeight);
            rHandTarget = Vector3.Lerp(rHandTarget, rHandTargetTwirl, twirlWeight);
        }
        if (giggleWeight > 0.001f)
        {
            lUpperFinal = Vector3.Slerp(lUpperFinal, lUpperGiggleDir, giggleWeight);
            rUpperFinal = Vector3.Slerp(rUpperFinal, rUpperGiggleDir, giggleWeight);
            lHandTarget = Vector3.Lerp(lHandTarget, lHandTargetGiggle, giggleWeight);
            rHandTarget = Vector3.Lerp(rHandTarget, rHandTargetGiggle, giggleWeight);
        }
        if (shyWeight > 0.001f)
        {
            lUpperFinal = Vector3.Slerp(lUpperFinal, lUpperShyDir, shyWeight);
            rUpperFinal = Vector3.Slerp(rUpperFinal, rUpperShyDir, shyWeight);
            lHandTarget = Vector3.Lerp(lHandTarget, lHandTargetShy, shyWeight);
            rHandTarget = Vector3.Lerp(rHandTarget, rHandTargetShy, shyWeight);
        }
        if (blessingWeight > 0.001f)
        {
            lUpperFinal = Vector3.Slerp(lUpperFinal, lUpperBlessDir, blessingWeight);
            rUpperFinal = Vector3.Slerp(rUpperFinal, rUpperBlessDir, blessingWeight);
            lHandTarget = Vector3.Lerp(lHandTarget, lHandTargetBless, blessingWeight);
            rHandTarget = Vector3.Lerp(rHandTarget, rHandTargetBless, blessingWeight);
        }

        AimBoneDirection(lUpperArm, lForearm, lUpperFinal);
        AimBoneAtPoint(lForearm, lHand, lHandTarget);

        AimBoneDirection(rUpperArm, rForearm, rUpperFinal);
        AimBoneAtPoint(rForearm, rHand, rHandTarget);

        if (lMiddleFinger != null)
        {
            Vector3 lForeDir = (lHand.position - lForearm.position).normalized;
            AimBoneDirection(lHand, lMiddleFinger, (lForeDir + charForward * 0.18f - charUp * 0.12f).normalized, 0.55f);
        }
        if (rMiddleFinger != null)
        {
            Vector3 rForeDir = (rHand.position - rForearm.position).normalized;
            AimBoneDirection(rHand, rMiddleFinger, (rForeDir + charForward * 0.18f - charUp * 0.12f).normalized, 0.55f);
        }

        // Soft feminine finger curl (relaxed graceful hands instead of stiff straight bind-pose fingers)
        float curlAmt = Mathf.Lerp(18f, 8f, blessingWeight);
        for (int i = 0; i < leftFingers.Count; i++)
        {
            RotateCharSpace(leftFingers[i], charRight, charUp, charForward, curlAmt * 0.45f, -curlAmt * 0.5f * leftSideSign, 0f);
        }
        for (int i = 0; i < rightFingers.Count; i++)
        {
            RotateCharSpace(rightFingers[i], charRight, charUp, charForward, curlAmt * 0.45f, curlAmt * 0.5f * leftSideSign, 0f);
        }
    }

    private static void StepSpring(ref float pos, ref float vel, float target, float stiffness, float damping, float dt)
    {
        float force = (target - pos) * stiffness - vel * damping;
        vel += force * dt;
        pos += vel * dt;
    }

    private static void AimBoneDirection(Transform bone, Transform child, Vector3 desiredWorldDir, float weight = 1f)
    {
        if (bone == null || child == null || desiredWorldDir.sqrMagnitude < 0.0001f) return;
        Vector3 currentDir = child.position - bone.position;
        if (currentDir.sqrMagnitude < 0.00001f) return;

        Quaternion delta = Quaternion.FromToRotation(currentDir.normalized, desiredWorldDir.normalized);
        if (weight < 0.999f) delta = Quaternion.Slerp(Quaternion.identity, delta, weight);
        bone.rotation = delta * bone.rotation;
    }

    private static void AimBoneAtPoint(Transform bone, Transform child, Vector3 worldTargetPoint)
    {
        if (bone == null || child == null) return;
        AimBoneDirection(bone, child, worldTargetPoint - bone.position, 1f);
    }

    private void UpdateLookAtAngles(float dt, float suppressFactor)
    {
        float targetYaw = 0f;
        float targetPitch = 0f;

        if (lookTarget != null && suppressFactor < 0.35f)
        {
            Vector3 eyeOrigin = head != null ? head.position : transform.position + Vector3.up * 1.55f;
            Vector3 targetPos = lookTarget.position + Vector3.up * 1.45f;
            Vector3 toTarget = targetPos - eyeOrigin;
            float dist = toTarget.magnitude;

            if (dist > 0.2f && dist <= lookAtDistance)
            {
                Vector3 localDir = transform.InverseTransformDirection(toTarget.normalized);
                if (localDir.z > 0.1f)
                {
                    targetYaw = Mathf.Clamp(Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg, -maxHeadYaw, maxHeadYaw);
                    targetPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -1f, 1f)) * Mathf.Rad2Deg, -maxHeadPitch, maxHeadPitch);
                }
            }
        }

        float weight = 1f - suppressFactor;
        float lerp = 1f - Mathf.Exp(-lookAtSmoothSpeed * dt);
        currentLookYaw = Mathf.Lerp(currentLookYaw, targetYaw * weight, lerp);
        currentLookPitch = Mathf.Lerp(currentLookPitch, targetPitch * weight, lerp);
    }

    private static void RotateCharSpace(
        Transform bone,
        Vector3 charRight,
        Vector3 charUp,
        Vector3 charForward,
        float pitchDeg,
        float yawDeg,
        float rollDeg)
    {
        if (bone == null) return;
        if (Mathf.Abs(pitchDeg) < 0.001f && Mathf.Abs(yawDeg) < 0.001f && Mathf.Abs(rollDeg) < 0.001f) return;

        Quaternion delta = Quaternion.AngleAxis(yawDeg, charUp)
                         * Quaternion.AngleAxis(pitchDeg, charRight)
                         * Quaternion.AngleAxis(rollDeg, charForward);

        bone.rotation = delta * bone.rotation;
    }

    private Transform RegisterBone(Transform t, float smoothSpeed)
    {
        if (t != null)
        {
            trackedBones.Add(new TrackedBone
            {
                Transform = t,
                RestLocalRotation = t.localRotation,
                SmoothedLocalRotation = t.localRotation,
                SmoothSpeed = smoothSpeed
            });
        }
        return t;
    }

    private void RegisterChain(Transform searchRoot, List<Transform> list, string[] boneNames, float smoothSpeed)
    {
        list.Clear();
        for (int i = 0; i < boneNames.Length; i++)
        {
            Transform found = FindBone(searchRoot, boneNames[i]);
            if (found != null)
            {
                RegisterBone(found, smoothSpeed);
                list.Add(found);
            }
        }
    }

    private static Transform FindBone(Transform root, string exactName)
    {
        if (root == null) return null;
        if (root.name.Equals(exactName, System.StringComparison.OrdinalIgnoreCase)) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindBone(root.GetChild(i), exactName);
            if (found != null) return found;
        }
        return null;
    }

    private static float SmoothStep01(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    private static float EaseInOutQuint(float x)
    {
        x = Mathf.Clamp01(x);
        return x < 0.5f ? 16f * x * x * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 5f) / 2f;
    }

    private static float BellCurve(float u, float riseEnd, float fallStart)
    {
        if (u <= 0f || u >= 1f) return 0f;
        if (u < riseEnd) return SmoothStep01(u / riseEnd);
        if (u > fallStart) return SmoothStep01((1f - u) / (1f - fallStart));
        return 1f;
    }
}
