using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class PlayerResources : MonoBehaviour, IDamageable
{
    [Header("Resources")]
    [SerializeField] private float maxHealth;
    [SerializeField] private float maxStamina;

    [Header("Stamina Management")]
    [SerializeField] private float staminaCost = 10f;
    [SerializeField] private float minStaminaToSprint = 10f;
    [SerializeField] private bool isSprinting = false;
    private bool isTired = false;

    [Header("Regeneration")]
    [SerializeField] private float healthRegeneration = 2f;
    [SerializeField] private float staminaRegeneration = 15f;
    [SerializeField] private float healthRegenDelay = 5f; // Delay after taking damage

    [Header("God Mode")]
    [SerializeField] private bool godMode = false;

    private float health;
    private float stamina;
    private float lastDamageTime = -999f;

    private PauseState pause = PauseState.NoPause;
    private PauseState lastPauseState = PauseState.NoPause; 

    private VisualElement hud;
    private ProgressBar healthBar;
    private ProgressBar staminaBar;

    private VisualElement pauseScreen;

    private VisualElement pauseButtonsWrapper;
    private Button continueButton;
    private Button settingsButton;
    private Button quitButton;

    private VisualElement settingsWrapper;
    private SliderInt brightSlider;
    private SliderInt soundVolumeSlider;
    private DropdownField languageDropdown;
    private Button backButton;

    private PlayerLook playerLook;

    void Awake()
    {
        health = maxHealth;
        stamina = maxStamina;

        playerLook = GetComponent<PlayerLook>();   
        if (playerLook == null) { Debug.LogError("[PlayerResources] Player look not found!"); }
    }

    void Start()
    {
        hud = GameObject.Find("HUD")?.GetComponent<UIDocument>().rootVisualElement;
        pauseScreen = GameObject.Find("Pause")?.GetComponent<UIDocument>().rootVisualElement;

        if (hud == null) { Debug.LogError("[PlayerResources] Hud not found!"); }
        if (pauseScreen == null) { Debug.LogError("[PlayerResources] Pause not found!"); }

        healthBar = hud.Q<ProgressBar>("HealthBar");
        staminaBar = hud.Q<ProgressBar>("StaminaBar");

        if (healthBar == null) { Debug.LogError("[PlayerResources] HealthBar not found!"); }
        if (staminaBar == null) { Debug.LogError("[PlayerResources] StaminaBar not found!"); }

        healthBar.value = (int)(100 * ((float)health / maxHealth));
        staminaBar.value = (int)(100 * ((float)stamina / maxStamina));
    
        pauseButtonsWrapper = pauseScreen.Q<VisualElement>("ButtonsWrapper");
        continueButton = pauseScreen.Q<Button>("ContinueButton");
        settingsButton = pauseScreen.Q<Button>("SettingsButton");
        quitButton = pauseScreen.Q<Button>("QuitButton");

        settingsWrapper = pauseScreen.Q<VisualElement>("SettingsWrapper");
        brightSlider = pauseScreen.Q<SliderInt>("BrightSlider");
        soundVolumeSlider = pauseScreen.Q<SliderInt>("SoundSlider");
        languageDropdown = pauseScreen.Q<DropdownField>("LanguageDropdown");
        backButton = pauseScreen.Q<Button>("Back");

        if (continueButton == null) { Debug.LogError("[PlayerResources]  Continue button not found!"); }
        if (quitButton == null) { Debug.LogError("[PlayerResources]  Quit button not found!"); }
        if (settingsButton == null) { Debug.LogError("[PlayerResources]  Settings button not found!"); }
        if (pauseButtonsWrapper == null) { Debug.LogError("[PlayerResources]  Pause Buttons Wrapper not found!"); }
        if (settingsWrapper == null) { Debug.LogError("[PlayerResources]  Settings Wrapper not found!"); }
        if (brightSlider == null) { Debug.LogError("[PlayerResources]  Bright Slider not found!"); }
        if (soundVolumeSlider == null) { Debug.LogError("[PlayerResources]  Sound Volume Slider not found!"); }
        if (languageDropdown == null) { Debug.LogError("[PlayerResources]  Language Dropdown not found!"); }
        if (backButton == null) { Debug.LogError("[PlayerResources]  Back button not found!"); }

        pauseScreen.style.display = DisplayStyle.None;
        settingsWrapper.style.display = DisplayStyle.None;
        pauseButtonsWrapper.style.display = DisplayStyle.None;

        soundVolumeSlider.value = (int)Mathf.Round(100 * SettingsManager.Instance.GetVolume());
        brightSlider.value = (int)Mathf.Round(100 * SettingsManager.Instance.GetBrightness());

        continueButton.clicked -= OnContinueClicked;
        quitButton.clicked -= OnQuitClicked;
        settingsButton.clicked -= OnSettingsClicked;
        backButton.clicked -= OnBackButtonClicked;

        continueButton.clicked += OnContinueClicked;
        quitButton.clicked += OnQuitClicked;
        settingsButton.clicked += OnSettingsClicked;
        backButton.clicked += OnBackButtonClicked;
    
        if (pauseButtonsWrapper != null)
        {
            pauseButtonsWrapper.RegisterCallback<UnityEngine.UIElements.PointerDownEvent>(evt =>
            {
                evt.StopImmediatePropagation();
            });

            pauseButtonsWrapper.RegisterCallback<UnityEngine.UIElements.PointerUpEvent>(evt =>
            {
                evt.StopImmediatePropagation();
            });
        }

        if (pauseScreen != null)
        {
            pauseScreen.RegisterCallback<UnityEngine.UIElements.PointerDownEvent>(evt =>
            {
                evt.StopImmediatePropagation();
            });

            pauseScreen.RegisterCallback<UnityEngine.UIElements.PointerUpEvent>(evt =>
            {
                evt.StopImmediatePropagation();
            });
            
            pauseScreen.RegisterCallback<UnityEngine.UIElements.ClickEvent>(evt =>
            {
                evt.StopImmediatePropagation();
            });
        }

    }

    void Update()
    {
        // Handle stamina consumption and regeneration
        if (isSprinting && !isTired)
        {
            // Consume stamina while sprinting
            if (!godMode)
            {
                DecreaseStamina(staminaCost * Time.deltaTime);
            }
            
            // Check if became tired
            if (stamina <= 0)
            {
                isTired = true;
            }
        }
        else
        {
            // Regenerate stamina when not sprinting
            if (stamina < maxStamina)
            {
                IncreaseStamina(staminaRegeneration * Time.deltaTime);
            }
            
            // Recover from tired state
            if (isTired && stamina >= minStaminaToSprint)
            {
                isTired = false;
            }
        }

        // Regenerate health after delay
        if (health < maxHealth && Time.time >= lastDamageTime + healthRegenDelay)
        {
            IncreaseHealth(healthRegeneration * Time.deltaTime);
        }
    }

    public void SetHealth(float value)
    {
        health = value;

        healthBar.value = (int)(100 * ((float)health / maxHealth));
    }

    public void SetStamina(float value)
    {
        stamina = value;

        staminaBar.value = (int)(100 * ((float)stamina / maxStamina));
    }

    public void DecreaseHealth(float value)
    {
        health -= value;

        if (health < 0) health = 0;

        healthBar.value = (int)(100 * ((float)health / maxHealth));
    }

    public void IncreaseHealth(float value)
    {
        health += value;

        if (health > maxHealth) health = maxHealth;

        healthBar.value = (int)(100 * ((float)health / maxHealth));
    }
    
    public void DecreaseStamina(float value)
    {
        if (godMode) return; // God Mode doesn't consume stamina

        stamina -= value;

        if (stamina < 0) stamina = 0;

        staminaBar.value = (int)(100 * ((float)stamina / maxStamina));
    }

    public void IncreaseStamina(float value)
    {
        stamina += value;

        if (stamina > maxStamina) stamina = maxStamina;

        staminaBar.value = (int)(100 * ((float)stamina / maxStamina));
    }

    public float GetHealth()
    {
        return health;
    }

    public float GetStamina()
    {
        return stamina;
    }

    // IDamageable implementation
    public void TakeDamage(int amount)
    {
        if (godMode)
        {
            Debug.Log("[PlayerResources] God Mode is active - no damage taken");
            return; // God Mode doesn't take damage
        }

        lastDamageTime = Time.time;
        DecreaseHealth(amount);
        
        Debug.Log($"[PlayerResources] Player took {amount} damage. Health: {health}/{maxHealth}");
        
        if (health <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        Debug.Log("[PlayerResources] Player died!");
        
        // Disable player controls
        PlayerMovement movement = GetComponent<PlayerMovement>();
        if (movement != null) movement.enabled = false;

        if (playerLook != null) playerLook.enabled = false;

        PlayerCombat combat = GetComponent<PlayerCombat>();
        if (combat != null) combat.enabled = false;

        // TODO: Add death screen, respawn logic, etc.
        // For now, just reload the scene after a delay
        SettingsManager.Instance.SetPlayerDead();
        SceneManager.LoadScene("Scenes/end_screen");
        // Invoke(nameof(RespawnPlayer), 3f);
    }

    private void RespawnPlayer()
    {
        // Reload current scene
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void SetGodMode(bool enabled)
    {
        godMode = enabled;
        Debug.Log($"[PlayerResources] God Mode {(enabled ? "enabled" : "disabled")}");
    }

    public bool IsGodModeActive()
    {
        return godMode;
    }

    // Stamina management methods
    public void SetSprinting(bool sprinting)
    {
        isSprinting = sprinting;
    }

    public bool IsTired()
    {
        return isTired;
    }

    public bool CanSprint()
    {
        return !isTired && stamina > 0;
    }

    public float GetStaminaCost()
    {
        return staminaCost;
    }

    public float GetMinStaminaToSprint()
    {
        return minStaminaToSprint;
    }

    void OnDestroy()
    {
        Debug.Log("[PlayerResource] Destroy");

        if (continueButton != null) continueButton.clicked -= OnContinueClicked;
        if (quitButton != null) quitButton.clicked -= OnQuitClicked;
        if (settingsButton != null) settingsButton.clicked -= OnSettingsClicked;
        if (backButton != null) backButton.clicked -= OnBackButtonClicked;
    }

    private void OnQuitClicked()
    {
        Debug.Log("[Pause] Quit button Pressed");

        SceneManager.LoadScene("Scenes/menu");
    } 

    private void OnContinueClicked()
    {
        Debug.Log("[Pause] Continue button Pressed");
        Debug.Log($"[Pause] Current State: {pause} | Last State = {lastPauseState}");

        pause = PauseState.NoPause;
        UpdatePauseState();
    } 

    private void OnSettingsClicked()
    {
        Debug.Log("[Pause] Settings button Pressed");

        pause = PauseState.Settings;
        UpdatePauseState();
    }

    private void OnBackButtonClicked()
    {
        Debug.Log("[Pause] Back button Pressed");

        pause = PauseState.Pause;
        SaveSettings();
        UpdatePauseState();
    }

    public void OnESCPressed()
    {
        Debug.Log("[Pause] Esc Pressed");

        switch(pause)
        {
            case PauseState.NoPause:
                pause = PauseState.Pause;
                break;
            case PauseState.Pause:
                pause = PauseState.NoPause;
                break;
            case PauseState.Settings:
                pause = PauseState.Pause;
                SaveSettings();
                break;
        }

        UpdatePauseState();
    }

    private void UpdatePauseState()
    {
        // if (pause == lastPauseState) return;

        Debug.Log($"[Pause] Updating Pause State -> {pause}");

        switch(pause) {
            case PauseState.NoPause:
                UnityEngine.Cursor.visible = false;
                UnityEngine.Cursor.lockState = CursorLockMode.Locked;

                Time.timeScale = 1f;
                playerLook.SetPause(false);

                pauseScreen.style.display = DisplayStyle.None;
                pauseButtonsWrapper.style.display = DisplayStyle.None;
                settingsWrapper.style.display = DisplayStyle.None;

                break;
            case PauseState.Pause:
                UnityEngine.Cursor.visible = true;
                UnityEngine.Cursor.lockState = CursorLockMode.None;

                Time.timeScale = 0f;
                playerLook.SetPause(true);

                pauseScreen.style.display = DisplayStyle.Flex;
                pauseButtonsWrapper.style.display = DisplayStyle.Flex;
                settingsWrapper.style.display = DisplayStyle.None;

                if (continueButton != null) continueButton.Focus();
                else pauseButtonsWrapper.Focus();

                break;
            case PauseState.Settings:
                UnityEngine.Cursor.visible = true;
                UnityEngine.Cursor.lockState = CursorLockMode.None;

                Time.timeScale = 0f;
                playerLook.SetPause(true);

                pauseScreen.style.display = DisplayStyle.Flex;
                pauseButtonsWrapper.style.display = DisplayStyle.None;
                settingsWrapper.style.display = DisplayStyle.Flex;
                
                break;
        }

        lastPauseState = pause;
    }

    private void SaveSettings()
    {
        Debug.Log($"[Player Resources] Save Settings (Sound): {(float)soundVolumeSlider.value / 100}");
        Debug.Log($"[Player Resources] Save Settings (Bright): {(float)brightSlider.value / 100}");

        SettingsManager.Instance.SetVolume((float)soundVolumeSlider.value / 100);        
        SettingsManager.Instance.SetBrightness((float)brightSlider.value / 100);
        SettingsManager.Instance.ApplyAll();        
    }

    enum PauseState
    {
        NoPause,
        Pause,
        Settings
    }
}
