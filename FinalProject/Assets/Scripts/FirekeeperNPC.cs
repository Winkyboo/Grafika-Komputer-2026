using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interactive Dark Souls 3 Fire Keeper NPC stationed near the Crystal Altar.
/// Features:
/// - Dark Souls styled dialogue panel with lore lines, cute DS3 Twirl/Bow gesture reaction,
///   and runtime Night <-> Dusk atmosphere blessing (with golden ember particle burst + light pulse).
/// - Also automatically reacts with her iconic cute DS3 Twirl & Curtsy whenever the player
///   performs a gesture ([G]) nearby—even outside dialogue!
/// </summary>
public class FirekeeperNPC : MonoBehaviour, IInteractable
{
    public static bool IsAnyDialogOpen { get; private set; }

    [Header("NPC Components")]
    [SerializeField] private FirekeeperAnimator firekeeperAnimator;
    [SerializeField] private LightingAtmosphereController atmosphereController;
    [SerializeField] private ParticleSystem blessingBurstVfx;
    [SerializeField] private Light blessingAuraLight;

    [Header("Dialogue UI References")]
    [SerializeField] private GameObject dialogPanel;
    [SerializeField] private TMP_Text speakerNameText;
    [SerializeField] private TMP_Text dialogBodyText;
    [SerializeField] private Button talkButton;
    [SerializeField] private Button gestureButton;
    [SerializeField] private Button atmosphereButton;
    [SerializeField] private TMP_Text atmosphereButtonLabel;
    [SerializeField] private Button closeButton;

    [Header("Interaction Settings")]
    [SerializeField] private string interactPrompt = "[E] Bicara dengan Fire Keeper";
    [SerializeField] private string closePrompt = "[E] Akhiri Percakapan";
    [SerializeField] private float gestureReactionRange = 6.5f;

    [Header("Aura Light Pulse")]
    [SerializeField] private float baseAuraIntensity = 1.05f;
    [SerializeField] private float burstAuraIntensity = 3.0f;

    [Header("Audio")]
    [SerializeField] private AudioSource npcAudioSource;
    [SerializeField] private AudioClip blessingChimeClip;
    [Range(0f, 1f)] [SerializeField] private float blessingVolume = 0.50f;

    private static readonly string[] LoreDialogLines =
    {
        "\"Selamat datang kembali, Sang Penjaga Abu. Suarakan keinginan hatimu... biarlah bara api ini menuntun langkahmu di Halaman Abu.\"",
        "\"Enam anglo suci menjaga halaman ini dari kegelapan purba. Setiap nyala api adalah ingatan yang tak pernah padam.\"",
        "\"Jika langit terasa terlalu kelam—atau senja terlalu redup—sentuhlah bara api bersamaku, maka suasana langit akan berubah atas restu api.\"",
        "\"Mayst thou thy peace discov'r... Tenanglah, aku akan selalu menanti di sisi Altar Kristal ini.\""
    };

    private static readonly string[] CuteReactionLines =
    {
        "\"Hehe... hormat yang hangat sekali, Ashen One.\"  *(Fire Keeper berputar 360° anggun lalu membungkuk manis)*",
        "\"Ufufu... engkau selalu tahu cara membuat bara api di sini terasa hangat.\"  *(Fire Keeper menutup bibirnya dan terkekeh lembut)*",
        "\"A-ah... Ashen One... engkau membuatku tersipu.\"  *(Fire Keeper menoleh malu-malu sambil mendekap tangannya di dada)*",
        "\"Hormatku selalu menyertaimu, Sang Penjaga Abu.\"  *(Fire Keeper membungkuk anggun penuh hormat)*"
    };

    private int loreLineIndex;
    private int twirlLineIndex;
    private bool isDialogOpen;
    private float auraPulseTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        IsAnyDialogOpen = false;
    }

    private void Awake()
    {
        if (firekeeperAnimator == null)
        {
            firekeeperAnimator = GetComponent<FirekeeperAnimator>();
        }

        if (atmosphereController == null)
        {
            atmosphereController = FindAnyObjectByType<LightingAtmosphereController>();
        }
    }

    private void Start()
    {
        if (talkButton != null) talkButton.onClick.AddListener(OnTalkClicked);
        if (gestureButton != null) gestureButton.onClick.AddListener(OnGestureClicked);
        if (atmosphereButton != null) atmosphereButton.onClick.AddListener(OnToggleAtmosphereClicked);
        if (closeButton != null) closeButton.onClick.AddListener(CloseDialog);

        if (dialogPanel != null)
        {
            dialogPanel.SetActive(false);
        }

        if (blessingAuraLight != null)
        {
            blessingAuraLight.intensity = baseAuraIntensity;
        }
    }

    private void OnDisable()
    {
        if (isDialogOpen)
        {
            isDialogOpen = false;
            IsAnyDialogOpen = false;
        }
    }

    private void Update()
    {
        // Smooth decay of blessing aura light burst
        if (blessingAuraLight != null)
        {
            if (auraPulseTimer > 0f)
            {
                auraPulseTimer = Mathf.Max(0f, auraPulseTimer - Time.deltaTime);
                float t = auraPulseTimer / 1.8f;
                blessingAuraLight.intensity = Mathf.Lerp(baseAuraIntensity, burstAuraIntensity, t * t);
            }
            else
            {
                // Subtle living candle-like flicker
                blessingAuraLight.intensity = baseAuraIntensity + Mathf.Sin(Time.time * 3.1f) * 0.06f;
            }
        }

        // Keyboard shortcuts inside dialogue for effortless Dark Souls feel
        if (isDialogOpen)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                OnTalkClicked();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                OnGestureClicked();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                OnToggleAtmosphereClicked();
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseDialog();
            }
        }
    }

    public void Interact()
    {
        if (isDialogOpen)
        {
            CloseDialog();
            return;
        }

        OpenDialog();
    }

    public string GetPromptText()
    {
        return isDialogOpen ? closePrompt : interactPrompt;
    }

    /// <summary>
    /// Called when the player presses [G] to perform a gesture near the Fire Keeper.
    /// Just like in Dark Souls 3, she responds with her iconic cute spin/twirl!
    /// </summary>
    public bool TryReactToPlayerGesture(Vector3 playerPosition)
    {
        float dist = Vector3.Distance(transform.position, playerPosition);
        if (dist > gestureReactionRange)
        {
            return false;
        }

        PlayNextCuteReaction();
        TriggerEmberAccent(burstCount: 18);
        return true;
    }

    private void OpenDialog()
    {
        isDialogOpen = true;
        IsAnyDialogOpen = true;

        if (speakerNameText != null)
        {
            speakerNameText.text = "FIRE KEEPER  —  PENJAGA API";
        }

        if (dialogBodyText != null)
        {
            dialogBodyText.text = LoreDialogLines[0];
            loreLineIndex = 1;
        }

        RefreshAtmosphereButtonLabel();

        if (dialogPanel != null)
        {
            dialogPanel.SetActive(true);
        }

        if (firekeeperAnimator != null)
        {
            firekeeperAnimator.PlayBow();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CloseDialog()
    {
        if (!isDialogOpen)
        {
            return;
        }

        isDialogOpen = false;
        IsAnyDialogOpen = false;

        if (dialogPanel != null)
        {
            dialogPanel.SetActive(false);
        }

        if (firekeeperAnimator != null)
        {
            firekeeperAnimator.PlayBow(1.8f);
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnTalkClicked()
    {
        if (dialogBodyText != null)
        {
            dialogBodyText.text = LoreDialogLines[loreLineIndex % LoreDialogLines.Length];
            loreLineIndex++;
        }

        if (firekeeperAnimator != null)
        {
            firekeeperAnimator.PlayBow(2.0f);
        }
    }

    private void OnGestureClicked()
    {
        int reactionIdx = PlayNextCuteReaction();
        if (dialogBodyText != null)
        {
            dialogBodyText.text = CuteReactionLines[reactionIdx % CuteReactionLines.Length];
        }

        TriggerEmberAccent(burstCount: 22);
    }

    private int PlayNextCuteReaction()
    {
        int idx = twirlLineIndex % 4;
        twirlLineIndex++;

        if (firekeeperAnimator != null)
        {
            switch (idx)
            {
                case 0:
                    firekeeperAnimator.PlayCuteTwirl();
                    break;
                case 1:
                    firekeeperAnimator.PlayCuteGiggle();
                    break;
                case 2:
                    firekeeperAnimator.PlayShyTurn();
                    break;
                default:
                    firekeeperAnimator.PlayBow();
                    break;
            }
        }

        return idx;
    }

    private void OnToggleAtmosphereClicked()
    {
        if (atmosphereController != null)
        {
            atmosphereController.ToggleAtmosphere();
            RefreshAtmosphereButtonLabel();

            if (dialogBodyText != null)
            {
                string modeLabel = atmosphereController.CurrentModeDisplayName;
                dialogBodyText.text =
                    $"\"Biarlah api menuntun pergantian langit... Suasana Halaman Abu kini beralih menuju {modeLabel}.\"";
            }
        }
        else if (dialogBodyText != null)
        {
            dialogBodyText.text = "\"Bara api berkobar hangat menerangi malam yang sunyi...\"";
        }

        if (firekeeperAnimator != null)
        {
            firekeeperAnimator.PlayBlessing();
        }

        TriggerEmberAccent(burstCount: 45);
    }

    private void RefreshAtmosphereButtonLabel()
    {
        if (atmosphereButtonLabel == null)
        {
            return;
        }

        if (atmosphereController != null)
        {
            atmosphereButtonLabel.text = $"[3] Ubah Suasana -> {atmosphereController.NextModeDisplayName}";
        }
        else
        {
            atmosphereButtonLabel.text = "[3] Ubah Suasana (Malam <-> Senja)";
        }
    }

    private void TriggerEmberAccent(int burstCount)
    {
        auraPulseTimer = 1.8f;

        if (blessingBurstVfx != null)
        {
            blessingBurstVfx.Emit(burstCount);
        }

        if (npcAudioSource != null && blessingChimeClip != null)
        {
            bool isMajorBlessing = burstCount >= 35;
            npcAudioSource.pitch = isMajorBlessing ? 1.0f : Random.Range(1.12f, 1.24f);
            npcAudioSource.PlayOneShot(blessingChimeClip, isMajorBlessing ? blessingVolume : blessingVolume * 0.45f);
        }
    }
}
