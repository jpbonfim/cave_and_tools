using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class Menu : MonoBehaviour
{
    private VisualElement menu;

    private VisualElement mainMenu;
    private VisualElement settings;
    private VisualElement creditsWrapper;

    private Button newGameButton;
    private Button settingsButton;
    private Button creditsButton;
    private Button quitButton;

    private SliderInt brightSlider;
    private SliderInt soundVolumeSlider;
    private DropdownField languageDropdown;
    private Button settingsBackButton;

    private Button creditsBackButton;

    private MenuStates menuState;

    void Start()
    {
        SettingsManager.Instance.ResetStage();

        menu = GetComponent<UIDocument>().rootVisualElement;
        if (menu == null) { Debug.LogError("[Menu] Menu not found!"); return; }

        mainMenu = menu.Q<VisualElement>("MainMenu");
        settings = menu.Q<VisualElement>("Settings");
        creditsWrapper = menu.Q<VisualElement>("CreditsWrapper");

        newGameButton = menu.Q<Button>("NewGame");
        settingsButton = menu.Q<Button>("SettingsButton");
        creditsButton = menu.Q<Button>("Credits");
        quitButton = menu.Q<Button>("Quit");

        brightSlider = menu.Q<SliderInt>("BrightSlider");
        soundVolumeSlider = menu.Q<SliderInt>("SoundSlider");
        languageDropdown = menu.Q<DropdownField>("LanguageDropdown");
        settingsBackButton = menu.Q<Button>("SettingsBack");

        creditsBackButton = menu.Q<Button>("CreditsBack");

        if (mainMenu == null) { Debug.LogError("[Menu] MainMenu not found!"); }
        if (settings == null) { Debug.LogError("[Menu] Settings not found!"); }
        if (creditsWrapper == null) { Debug.LogError("[Menu] CreditsWrapper not found!"); }
        
        if (newGameButton == null) { Debug.LogError("[Menu] NewGame button not found!"); }
        if (settingsButton == null) { Debug.LogError("[Menu] Settings button not found!"); }
        if (creditsButton == null) { Debug.LogError("[Menu] Credits button not found!"); }
        if (quitButton == null) { Debug.LogError("[Menu] Quit button not found!"); }

        if (brightSlider == null) { Debug.LogError("[Menu] Bright slider not found!"); }
        if (soundVolumeSlider == null) { Debug.LogError("[Menu] Sound volume slider not found!"); }
        if (languageDropdown == null) { Debug.LogError("[Menu] Language dropdown not found!"); }
        if (settingsBackButton == null) { Debug.LogError("[Menu] Settings back button not found!"); }
    
        if (creditsBackButton == null) { Debug.LogError("[Menu] Credits back button not found!"); }

        menuState = MenuStates.Main;

        newGameButton.clicked += OnNewGameButtonClicked;
        settingsButton.clicked += OnSettingsButtonClicked;
        creditsButton.clicked += OnCreditsButtonClicked;
        quitButton.clicked += OnQuitButtonClicked;

        settingsBackButton.clicked += OnSettingsBackButtonClicked;
        creditsBackButton.clicked += OnCreditsBackButtonClicked;
    }

    void OnDestroy()
    {
        if (newGameButton != null) newGameButton.clicked -= OnNewGameButtonClicked;
        if (settingsButton != null) settingsButton.clicked -= OnSettingsButtonClicked;
        if (creditsButton != null) creditsButton.clicked -= OnCreditsButtonClicked;
        if (quitButton != null) quitButton.clicked -= OnQuitButtonClicked;

        if (settingsBackButton != null) settingsBackButton.clicked -= OnSettingsBackButtonClicked;
        if (creditsBackButton != null) creditsBackButton.clicked -= OnCreditsBackButtonClicked;
    }

    private void SaveSettings()
    {
        Debug.Log($"[Menu] Save Settings (Sound): {(float)soundVolumeSlider.value / 100}");
        Debug.Log($"[Menu] Save Settings (Bright): {(float)brightSlider.value / 100}");

        SettingsManager.Instance.SetVolume((float)soundVolumeSlider.value / 100);        
        SettingsManager.Instance.SetBrightness((float)brightSlider.value / 100);
        SettingsManager.Instance.ApplyAll();        
    }

    void OnNewGameButtonClicked()
    {
        SettingsManager.Instance.NextStage();
        SceneManager.LoadScene("Scenes/gameplay");
    }

    void OnQuitButtonClicked()
    {
        Application.Quit();
    }

    void OnSettingsButtonClicked()
    {
        menuState = MenuStates.Settings;
        UpdateMenu();
    }

    void OnCreditsButtonClicked()
    {
        menuState = MenuStates.Credits;
        UpdateMenu();
    }

    void OnCreditsBackButtonClicked()
    {
        menuState = MenuStates.Main;
        UpdateMenu();
    }

    void OnSettingsBackButtonClicked()
    {
        menuState = MenuStates.Main;
        SaveSettings();
        UpdateMenu();
    }

    void UpdateMenu()
    {
        switch(menuState)
        {
            case MenuStates.Main:
                mainMenu.style.display = DisplayStyle.Flex;
                settings.style.display = DisplayStyle.None;
                creditsWrapper.style.display = DisplayStyle.None;

                break;
            case MenuStates.Settings:
                mainMenu.style.display = DisplayStyle.None;
                settings.style.display = DisplayStyle.Flex;
                creditsWrapper.style.display = DisplayStyle.None;

                break;
            case MenuStates.Credits:
                mainMenu.style.display = DisplayStyle.None;
                settings.style.display = DisplayStyle.None;
                creditsWrapper.style.display = DisplayStyle.Flex;

                break;
        }
    }

    enum MenuStates
    {
        Main,
        Settings,
        Credits
    }
}
