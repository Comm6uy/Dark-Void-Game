using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3f;

    private Rigidbody2D rb;
    private Animator animator;
    private Vector2 moveInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        // Animator находится на визуальной части; физика остаётся на корне.
        animator = GetComponentInChildren<Animator>();
    }

    void FixedUpdate()
    {
        rb.linearVelocity = moveInput * moveSpeed;
    }

    void Update()
    {
        // Ходьба зависит от реального движения, а не от направления взгляда.
        animator.SetBool("isWalking", rb.linearVelocity.sqrMagnitude > 0.0001f);
    }

    public void Move(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }

    public void SetFacingDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.001f) return;

        direction.Normalize();
        animator.SetFloat("InputX", direction.x);
        animator.SetFloat("InputY", direction.y);
        // Idle тоже обновляется при наведении стоя и сохраняет последний взгляд.
        animator.SetFloat("LastInputX", direction.x);
        animator.SetFloat("LastInputY", direction.y);
    }
}
