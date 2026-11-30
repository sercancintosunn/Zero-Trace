using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    private Rigidbody2D rb;
    private Vector2 moveDirection;
    [SerializeField] private float moveSpeed = 5;
    [Tooltip("Shift basılıyken hız bu oranla çarpılır (sessiz yürüme).")]
    [SerializeField, Range(0.1f, 1f)] private float sneakSpeedMultiplier = 0.5f;

    /// <summary>Shift basılı mı (sessiz yürüme).</summary>
    public bool IsSneaking { get; private set; }

    /// <summary>Oyuncu yürümeye çalışıyor mu.</summary>
    public bool IsMoving => moveDirection.sqrMagnitude > 0.01f;

    /// <summary>Saklanırken ya da hack ekranındayken false yapılır.</summary>
    public bool CanMove { get; set; } = true;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        IsSneaking = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        moveDirection = CanMove && GameManager.InputAllowed ? ReadMoveDirection() : Vector2.zero;
    }

    private void FixedUpdate()
    {
        if (!rb.simulated) return;

        float speed = IsSneaking ? moveSpeed * sneakSpeedMultiplier : moveSpeed;
        rb.linearVelocity = speed * moveDirection;
    }

    private Vector2 ReadMoveDirection()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null) return Vector2.zero;

        Vector2 direction = Vector2.zero;

        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) direction.x -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) direction.x += 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) direction.y += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) direction.y -= 1f;

        return direction.normalized;
    }
}
