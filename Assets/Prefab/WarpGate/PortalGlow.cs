using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class PortalGlow : MonoBehaviour
{
    private static readonly int GlowColor = Shader.PropertyToID("_GlowColor");
    private static readonly int Intensity = Shader.PropertyToID("_Intensity");
    private static readonly int Width = Shader.PropertyToID("_Width");
    private static readonly int PulsePeriod = Shader.PropertyToID("_PulsePeriod");
    private static readonly int MinimumBrightness = Shader.PropertyToID("_MinimumBrightness");

    [SerializeField] private MeshRenderer glowRenderer;
    [SerializeField, ColorUsage(false, false)] private Color color = new Color(1f, 0.34f, 0.82f);
    [SerializeField, Range(0f, 3f)] private float intensity = 1.1f;
    [SerializeField, Range(0.05f, 0.28f)] private float width = 0.27f;
    [SerializeField, Min(0.1f)] private float pulsePeriod = 1.8f;
    [SerializeField, Range(0f, 1f)] private float minimumBrightness = 0.65f;

    private MaterialPropertyBlock properties;
    private bool needsRefresh;

    private void OnEnable()
    {
        ApplySettings();
    }

    private void OnValidate()
    {
        needsRefresh = true;
    }

    private void Update()
    {
        if (needsRefresh)
        {
            ApplySettings();
        }
    }

    private void ApplySettings()
    {
        needsRefresh = false;
        if (glowRenderer == null)
        {
            return;
        }

        properties ??= new MaterialPropertyBlock();
        glowRenderer.GetPropertyBlock(properties);
        properties.SetColor(GlowColor, color);
        properties.SetFloat(Intensity, intensity);
        properties.SetFloat(Width, width);
        properties.SetFloat(PulsePeriod, pulsePeriod);
        properties.SetFloat(MinimumBrightness, minimumBrightness);
        glowRenderer.SetPropertyBlock(properties);
    }
}
