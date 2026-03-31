using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [Header("UI References")]
    public Slider healthSlider;
    public Image fillImage;
    
    [Header("Colors")]
    public Color fullHealthColor = Color.green;
    public Color midHealthColor = Color.yellow;
    public Color lowHealthColor = Color.red;
    public float midHealthThreshold = 0.5f;
    public float lowHealthThreshold = 0.25f;

    [Header("Settings")]
    public bool alwaysFaceCamera = true;
    public Vector3 offset = new Vector3(0, 2.5f, 0);
    public bool hideWhenFull = false;
    public bool hideWhenDead = true;

    private Camera mainCamera;
    private Canvas canvas;
    private CanvasGroup canvasGroup;

    void Awake()
    {
        canvas = GetComponent<Canvas>();
        canvasGroup = GetComponent<CanvasGroup>();
        
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    void Start()
    {
        mainCamera = Camera.main;
        
        if (healthSlider == null)
        {
            healthSlider = GetComponentInChildren<Slider>();
            if (healthSlider == null)
            {
                Debug.LogError($"[HealthBar] Slider not found on {transform.parent.name}");
            }
        }
        
        if (fillImage == null && healthSlider != null)
        {
            Transform fillArea = healthSlider.transform.Find("Fill Area");
            if (fillArea != null)
            {
                Transform fill = fillArea.Find("Fill");
                if (fill != null)
                {
                    fillImage = fill.GetComponent<Image>();
                    if (fillImage != null)
                    {
                        fillImage.color = fullHealthColor;
                    }
                }
            }
            
            if (fillImage == null)
            {
                Debug.LogError($"[HealthBar] Fill Image not found on {transform.parent.name}");
            }
        }
        else if (fillImage != null)
        {
            fillImage.color = fullHealthColor;
        }
    }

    void LateUpdate()
    {
        if (alwaysFaceCamera && mainCamera != null)
        {
            transform.LookAt(transform.position + mainCamera.transform.rotation * Vector3.forward,
                           mainCamera.transform.rotation * Vector3.up);
        }
    }

    public void UpdateHealth(int currentHealth, int maxHealth)
    {
        if (healthSlider == null) return;

        float healthPercent = (float)currentHealth / maxHealth;
        healthSlider.value = healthPercent;

        UpdateColor(healthPercent);

        if (hideWhenFull && currentHealth >= maxHealth)
        {
            SetVisible(false);
        }
        else if (hideWhenDead && currentHealth <= 0)
        {
            SetVisible(false);
        }
        else
        {
            SetVisible(true);
        }
    }

    void UpdateColor(float healthPercent)
    {
        if (fillImage == null) return;

        Color newColor;

        if (healthPercent <= lowHealthThreshold)
        {
            newColor = lowHealthColor;
        }
        else if (healthPercent <= midHealthThreshold)
        {
            float t = (healthPercent - lowHealthThreshold) / (midHealthThreshold - lowHealthThreshold);
            newColor = Color.Lerp(lowHealthColor, midHealthColor, t);
        }
        else
        {
            float t = (healthPercent - midHealthThreshold) / (1f - midHealthThreshold);
            newColor = Color.Lerp(midHealthColor, fullHealthColor, t);
        }

        fillImage.color = newColor;
    }

    public void SetVisible(bool visible)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
        }
    }

    public void SetActive(bool active)
    {
        gameObject.SetActive(active);
    }
}
