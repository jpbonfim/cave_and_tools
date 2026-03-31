using UnityEngine;
using UnityEngine.SceneManagement;

public class Goal : MonoBehaviour
{
    void OnTriggerEnter(Collider collider)
    {
        if (SettingsManager.Instance.GetStage() == 3)
        {
            SceneManager.LoadScene("Scenes/end_screen");    
        }else
        {
            SettingsManager.Instance.NextStage();
            SceneManager.LoadScene("Scenes/gameplay");
        }
    }
}
