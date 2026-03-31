using UnityEngine;

public class GlobalVolume : MonoBehaviour
{
    public static GlobalVolume Instance { get; private set; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        };
    }
}
