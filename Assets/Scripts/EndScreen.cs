using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class EndScreen : MonoBehaviour
{
    public VisualTreeAsset dieScreen;
    public VisualTreeAsset winScreen;

    UIDocument document;

    public void Awake()
    {
        document = GetComponent<UIDocument>();

        if (SettingsManager.Instance.IsPlayerAlive()) SetupWin();
        else SetupDie();
    }

    public void Start()
    {
        UnityEngine.Cursor.visible = true;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
    }

    public void SetupDie()
    {
        document.visualTreeAsset = dieScreen;

        VisualElement root = document.rootVisualElement;
        Button backMenu = root.Q<Button>("BackMenu");
        Button tryAgain = root.Q<Button>("TryAgain");

        backMenu.clicked += OnBackButtonClicked;
        tryAgain.clicked += OnTryAgainClicked;
    }

    public void SetupWin()
    {
        document.visualTreeAsset = winScreen;

        VisualElement root = document.rootVisualElement;
        Button backMenu = root.Q<Button>("BackMenu");

        backMenu.clicked += OnBackButtonClicked;
    }

    void OnBackButtonClicked()
    {
        SceneManager.LoadScene("Scenes/menu");
    }

    void OnTryAgainClicked()
    {
        SettingsManager.Instance.ResetStage();
        SceneManager.LoadScene("Scenes/gameplay");
    }
}
