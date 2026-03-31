using UnityEngine;

public class Crystal : MonoBehaviour
{
    [Header("Glow Settings")]
    // [SerializeField] private float minBrightness = 0.3f;
    // [SerializeField] private float maxBrightness = 0.8f;
    [SerializeField] private float emissionIntensity = 1.5f;

    private Material material;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    private static readonly int PulsePhase = Shader.PropertyToID("_PulsePhase");
    private static readonly int PulseSpeed = Shader.PropertyToID("_PulseSpeed");
    private static readonly int IntensityRange = Shader.PropertyToID("_IntensityRange");


    public Light crystalLight;
    private float pulsePhase;
    public bool pulse = true;
    public float pulseSpeed;
    public float maxLightIntensity = 1;
    public float minLightIntensity = 0;
    
    void Start()
    {
        material = GetComponent<Renderer>().material;
        GenerateAttributes();
    }

    void GenerateAttributes()
    {
        Color baseColor = RandomColorExcludingHueRange();

        Color.RGBToHSV(baseColor, out float h, out float s, out float v);
        Color emissionColor = Color.HSVToRGB(h, s * 0.8f, Mathf.Min(v * emissionIntensity, 1f));
        string seed = emissionColor.ToString() + Time.time.ToString() + transform.position.ToString();
		System.Random prng = new System.Random(seed.GetHashCode());
        pulsePhase = prng.Next(-1000, 1000) / 100f;
        float scale = prng.Next(50, 300) / 100f;
        transform.localScale *= scale;
        pulseSpeed *= scale;
        if (!pulse) pulseSpeed = 0;

        material.SetColor(BaseColor, baseColor);
        material.SetColor(EmissionColor, emissionColor);
        material.SetFloat(PulsePhase, pulsePhase);
        material.SetFloat(PulseSpeed, pulseSpeed);
        material.SetVector(IntensityRange, new Vector2(minLightIntensity, maxLightIntensity));

        material.EnableKeyword("_EMISSION");

        crystalLight.color = emissionColor;

    }

    public static Color RandomColorExcludingHueRange(
        float excludedStartDeg = 15f, float excludedEndDeg = 70f,
        float minS = 0.4f, float maxS = 1f,
        float minV = 0.4f, float maxV = 1f, float alpha = 1f
    ) {
        excludedStartDeg = Mathf.Repeat(excludedStartDeg, 360f);
        excludedEndDeg = Mathf.Repeat(excludedEndDeg, 360f);

        float excludedLength;
        if (excludedStartDeg <= excludedEndDeg)
            excludedLength = excludedEndDeg - excludedStartDeg;
        else
            excludedLength = (360f - excludedStartDeg) + excludedEndDeg;

        float allowedLength = 360f - excludedLength;
        if (allowedLength <= 0f)
        {
            Debug.LogWarning("Intervalo excluído cobre todo o círculo — retornando branco.");
            return new Color(1f, 1f, 1f, alpha);
        }

        float r = Random.value * allowedLength;

        float deg;
        if (excludedStartDeg <= excludedEndDeg)
        {
            if (r < excludedStartDeg)
                deg = r;
            else
                deg = r + excludedLength;
        }
        else
        {
            deg = r + excludedEndDeg;
            deg = Mathf.Repeat(deg, 360f);
        }

        float h = deg / 360f;
        float s = Mathf.Clamp01(Random.Range(minS, maxS));
        float v = Mathf.Clamp01(Random.Range(minV, maxV));

        Color col = Color.HSVToRGB(h, s, v);
        col.a = alpha;
        return col;
    }

    void Update()
    {
        if (pulse) crystalLight.intensity = minLightIntensity + (maxLightIntensity - minLightIntensity ) * (Mathf.Sin((Time.time + pulsePhase) * pulseSpeed) + 1) / 2;        
    }
}
