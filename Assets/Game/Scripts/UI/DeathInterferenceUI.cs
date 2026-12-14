using UnityEngine;
using UnityEngine.UI;
using YG;

/// <summary>Один семпл текстуры на пиксель; без видео и CPU-генерации шума.</summary>
[RequireComponent(typeof(RawImage))]
public sealed class DeathInterferenceUI : MonoBehaviour
{
    private RawImage image;
    private Material ownedMaterial;
    private Texture2D[] frames;
    private float clock;
    private float framesPerSecond;
    private int previousFrame = -1;
    private static readonly int Phase = Shader.PropertyToID("_Phase");

    public void Initialize(Shader shader, Texture2D[] textures, float fps)
    {
        image = GetComponent<RawImage>();
        frames = textures;
        framesPerSecond = Mathf.Max(1f, fps);
        if (shader != null)
        {
            ownedMaterial = new Material(shader);
            image.material = ownedMaterial;
        }
        ResetAnimation();
    }

    public void ResetAnimation()
    {
        clock = 0f;
        previousFrame = -1;
        UpdateFrame();
    }

    private void Update()
    {
        if (YG2.isPauseGame || YG2.nowAdsShow) return;
        clock += Time.unscaledDeltaTime;
        UpdateFrame();
    }

    private void UpdateFrame()
    {
        if (image == null || frames == null || frames.Length == 0) return;
        int tick = Mathf.FloorToInt(clock * framesPerSecond);
        int index = tick % frames.Length;
        if (previousFrame != index)
        {
            image.texture = frames[index];
            previousFrame = index;
        }
        // Даже один кадр серого шума анимируется изменением координат выборки.
        if (ownedMaterial != null) ownedMaterial.SetFloat(Phase, tick);
    }

    private void OnDestroy()
    {
        if (ownedMaterial != null) Destroy(ownedMaterial);
    }
}
