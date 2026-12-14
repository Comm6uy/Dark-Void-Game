using UnityEngine;
using UnityEngine.InputSystem;

public class FlashlightFollow : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Transform flashlightPivot;

    [Header("Настройки")]
    [SerializeField] private float rotationSpeed = 20f;
    [SerializeField] private bool smoothRotation = true;

    private Camera mainCamera;
    private PlayerMovement playerMovement;

    void Start()
    {
        mainCamera = Camera.main;
        if (flashlightPivot == null)
            flashlightPivot = transform;

        playerMovement = GetComponentInParent<PlayerMovement>();
        UpdatePlayerFacing();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        if (!mainCamera || Mouse.current == null) return;

        // 1. Позиция мыши (новый Input System)
        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(mouseScreenPos);

        // 2. Направление от фонаря к мыши
        Vector2 direction = (Vector2)(mouseWorldPos - flashlightPivot.position);

        // Защита от резкого дёргания, когда курсор ровно на центре фонарика
        if (direction.sqrMagnitude < 0.001f) return;

        // 3. Угол
        float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // 4. Поворот
        Quaternion targetRotation = Quaternion.Euler(0, 0, targetAngle - 90f);

        if (smoothRotation)
        {
            flashlightPivot.rotation = Quaternion.Lerp(
                flashlightPivot.rotation,
                targetRotation,
                Time.deltaTime * rotationSpeed
            );
        }
        else
        {
            flashlightPivot.rotation = targetRotation;
        }

        UpdatePlayerFacing();
    }

    private void UpdatePlayerFacing()
    {
        // Берём фактическое направление после сглаживания, даже при выключенном свете.
        if (playerMovement != null)
            playerMovement.SetFacingDirection(flashlightPivot.up);
    }
}
