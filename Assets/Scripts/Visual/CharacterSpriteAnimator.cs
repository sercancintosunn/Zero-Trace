using System;
using UnityEngine;

/// <summary>
/// 4 yönlü piksel karakter animasyonu: bekleme, yürüme ve (varsa) koşma.
/// Yönü hareketten alır; durunca son yöne bakar. Muhafızlarda bakış yönü görüş sensöründen,
/// koşma da kovalama durumundan gelir. Animator kurmaya gerek kalmadan kareleri sırayla gösterir.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class CharacterSpriteAnimator : MonoBehaviour
{
    [Serializable]
    public class DirectionalFrames
    {
        public Sprite[] south = Array.Empty<Sprite>();
        public Sprite[] north = Array.Empty<Sprite>();
        public Sprite[] east = Array.Empty<Sprite>();
        public Sprite[] west = Array.Empty<Sprite>();

        public Sprite[] Get(Direction d)
        {
            switch (d)
            {
                case Direction.North: return north;
                case Direction.East: return east;
                case Direction.West: return west;
                default: return south;
            }
        }

        public bool IsEmpty => south.Length == 0;
    }

    public enum Direction { South, North, East, West }

    [SerializeField] private DirectionalFrames idle = new DirectionalFrames();
    [SerializeField] private DirectionalFrames walk = new DirectionalFrames();
    [SerializeField] private DirectionalFrames run = new DirectionalFrames();
    [SerializeField, Min(1f)] private float idleFps = 5f;
    [SerializeField, Min(1f)] private float walkFps = 10f;
    [SerializeField, Min(1f)] private float runFps = 14f;
    [SerializeField, Min(0f)] private float moveThreshold = 0.15f;

    private SpriteRenderer spriteRenderer;
    private Rigidbody2D body;
    private VisionSensor sensor;
    private GuardAI guard;
    private PlayerController player;
    private Direction direction = Direction.South;
    private DirectionalFrames current;
    private float time;

    public Direction Facing => direction;

    /// <summary>Ara sahnelerde (asansör girişi/çıkışı) fizik dışı yürüme animasyonunu sürer.</summary>
    public Vector2? ScriptedVelocity { get; set; }

    public void SetFacing(Direction dir) => direction = dir;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        sensor = GetComponent<VisionSensor>();
        guard = GetComponent<GuardAI>();
        player = GetComponent<PlayerController>();
    }

    private void LateUpdate()
    {
        Vector2 velocity = ScriptedVelocity ?? (body != null ? body.linearVelocity : Vector2.zero);
        bool moving = velocity.magnitude > moveThreshold;

        // Bakış yönü: muhafızda görüş konisinin yönü (koni ile görünüş uyuşsun), oyuncuda hareket yönü.
        if (sensor != null) direction = FromAngle(sensor.FacingAngle);
        else if (moving) direction = FromVector(velocity);

        DirectionalFrames set = idle;
        float fps = idleFps;
        if (moving)
        {
            bool running = guard != null && guard.IsAlerted && !run.IsEmpty;
            set = running ? run : walk;
            fps = running ? runFps : walkFps;
            // Sessiz yürürken animasyon da yavaşlasın.
            if (player != null && player.IsSneaking) fps *= 0.6f;
        }
        if (set.IsEmpty) set = idle;

        if (set != current) { current = set; time = 0f; }
        time += Time.deltaTime;

        Sprite[] frames = set.Get(direction);
        if (frames == null || frames.Length == 0) return;
        int index = Mathf.FloorToInt(time * fps) % frames.Length;
        spriteRenderer.sprite = frames[index];
    }

    public static Direction FromVector(Vector2 v)
    {
        if (Mathf.Abs(v.x) > Mathf.Abs(v.y)) return v.x > 0f ? Direction.East : Direction.West;
        return v.y > 0f ? Direction.North : Direction.South;
    }

    public static Direction FromAngle(float angle)
    {
        float a = Mathf.Repeat(angle + 45f, 360f);
        if (a < 90f) return Direction.East;
        if (a < 180f) return Direction.North;
        if (a < 270f) return Direction.West;
        return Direction.South;
    }
}
