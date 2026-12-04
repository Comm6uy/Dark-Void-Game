using UnityEngine;
using UnityEngine.Rendering.Universal;

public class LightDetector : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Transform flashlight;

    [Header("Параметры света (если Light2D не найден)")]
    [SerializeField] private float lightRange = 6f;
    [SerializeField] private float lightAngle = 60f;
    [SerializeField] private bool syncWithLight2D = true;
    [SerializeField] private LayerMask wallMask;

    private Transform cachedFlashlight;
    private BaseFlashlight cachedBaseFlashlight;
    private Light2D cachedLight2D;

    void Start()
    {
        if (flashlight != null)
        {
            cachedFlashlight = flashlight;
        }
        else
        {
            GameObject fl = GameObject.FindGameObjectWithTag("Flashlight");
            if (fl != null)
                cachedFlashlight = fl.transform;
        }

        // Если тег не назначен — берём первый фонарик в сцене.
        if (cachedFlashlight == null)
        {
            BaseFlashlight flashlight = FindAnyObjectByType<BaseFlashlight>();
            if (flashlight != null) cachedFlashlight = flashlight.transform;
        }

        if (cachedFlashlight != null)
        {
            // Ищем BaseFlashlight на самом объекте или на родителе (FlashlightPivot)
            cachedBaseFlashlight = cachedFlashlight.GetComponentInParent<BaseFlashlight>();
            cachedLight2D = cachedFlashlight.GetComponent<Light2D>();
        }
    }

    public bool IsInLight()
    {
        if (cachedFlashlight == null) return false;

        // 1. Главная проверка: если фонарик в КД (выключен) — свет не защищает от монстров
        if (cachedBaseFlashlight != null && !cachedBaseFlashlight.IsOn)
            return false;

        // Дополнительная страховка по самому компоненту Light2D
        if (cachedLight2D != null && !cachedLight2D.enabled)
            return false;

        // 2. Берём актуальные дальность и угол луча (удобно для разных типов фонариков)
        float currentRange = (syncWithLight2D && cachedLight2D != null)
            ? cachedLight2D.pointLightOuterRadius
            : lightRange;

        float currentAngle = (syncWithLight2D && cachedLight2D != null)
            ? cachedLight2D.pointLightOuterAngle
            : lightAngle;

        Vector2 toTarget = transform.position - cachedFlashlight.position;
        float distance = toTarget.magnitude;

        if (distance > currentRange) return false;

        Vector2 forward = cachedFlashlight.up;
        float angle = Vector2.Angle(forward, toTarget);
        if (angle > currentAngle / 2f) return false;

        RaycastHit2D hit = Physics2D.Raycast(
            cachedFlashlight.position,
            toTarget.normalized,
            distance,
            wallMask
        );

        return hit.collider == null;
    }
}