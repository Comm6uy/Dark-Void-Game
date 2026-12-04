using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Проверяет попадание врага в луч ОСНОВНОГО фонарика (MainFlashlightLight).
/// Аура игрока и сумеречное зрение урон не наносят.
/// </summary>
public class LightDetector : MonoBehaviour
{
    [Header("Основной фонарик")]
    [Tooltip("Ссылка на Light2D главного фонарика. Если пусто — ищем по тегу Flashlight.")]
    [SerializeField] private Light2D mainFlashlightLight;
    [SerializeField] private string flashlightTag = "Flashlight";
    [Tooltip("Имя объекта фонарика в префабе игрока")]
    [SerializeField] private string flashlightObjectName = "MainFlashlightLight";

    [Header("Параметры луча")]
    [SerializeField] private bool syncWithLight2D = true;
    [SerializeField] private float lightRange = 6f;
    [SerializeField] private float lightAngle = 60f;
    [SerializeField] private LayerMask wallMask;

    private Transform cachedFlashlight;
    private BaseFlashlight cachedBaseFlashlight;
    private static bool warnedOnce;

    private void Start()
    {
        if (mainFlashlightLight == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag(flashlightTag);
            if (go != null &&
                (string.IsNullOrWhiteSpace(flashlightObjectName) || go.name == flashlightObjectName))
            {
                mainFlashlightLight = go.GetComponent<Light2D>();
            }
        }

        if (mainFlashlightLight == null)
        {
            if (!warnedOnce)
            {
                Debug.LogWarning("[LightDetector] MainFlashlightLight не найден — враги не будут реагировать на свет.");
                warnedOnce = true;
            }
            return;
        }

        cachedFlashlight = mainFlashlightLight.transform;
        cachedBaseFlashlight = cachedFlashlight.GetComponentInParent<BaseFlashlight>();
    }

    public bool IsInLight()
    {
        if (mainFlashlightLight == null || cachedFlashlight == null) return false;

        // Фонарик в перезарядке — защиты нет.
        if (cachedBaseFlashlight != null && !cachedBaseFlashlight.IsOn)
            return false;

        if (!mainFlashlightLight.enabled)
            return false;

        float currentRange = syncWithLight2D ? mainFlashlightLight.pointLightOuterRadius : lightRange;
        float currentAngle = syncWithLight2D ? mainFlashlightLight.pointLightOuterAngle : lightAngle;

        Vector2 toTarget = transform.position - cachedFlashlight.position;
        float distance = toTarget.magnitude;
        if (distance > currentRange) return false;

        // Направление берём именно у основного фонарика (он крутится вместе с FlashlightPivot).
        Vector2 forward = cachedFlashlight.up;
        if (Vector2.Angle(forward, toTarget) > currentAngle / 2f) return false;

        // Стены закрывают луч; Рука всё равно игнорирует свет (у неё другая логика).
        RaycastHit2D hit = Physics2D.Raycast(
            cachedFlashlight.position,
            toTarget.normalized,
            distance,
            wallMask
        );

        return hit.collider == null;
    }
}
