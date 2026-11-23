using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    private Rigidbody2D rb;
    private Vector2 moveDirection;
    [SerializeField] private float moveSpeed = 5;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        moveDirection = ReadMoveDirection();
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = moveSpeed * moveDirection;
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
