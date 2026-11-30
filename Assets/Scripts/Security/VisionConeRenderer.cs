using UnityEngine;

/// <summary>Görüş konisini zemine çizer; duvarda kesilir, alarm durumuna göre renk değiştirir.</summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class VisionConeRenderer : MonoBehaviour
{
    [SerializeField] private VisionSensor sensor;
    [SerializeField, Range(4, 128)] private int segments = 40;
    [SerializeField] private Color calmColor = new Color(0f, 0.9f, 1f, 0.22f);
    [SerializeField] private Color alertColor = new Color(1f, 0.8f, 0f, 0.35f);
    [SerializeField] private Color chaseColor = new Color(1f, 0.1f, 0.15f, 0.4f);

    private IDetector detector;
    private Mesh mesh;
    private Vector3[] vertices;
    private Color[] colors;
    private int[] triangles;

    private void Awake()
    {
        if (sensor == null) sensor = GetComponentInParent<VisionSensor>();
        detector = GetComponentInParent<IDetector>();

        mesh = new Mesh { name = "Vision Cone" };
        mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = mesh;

        vertices = new Vector3[segments + 2];
        colors = new Color[segments + 2];
        triangles = new int[segments * 3];
        for (int i = 0; i < segments; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 2;
            triangles[i * 3 + 2] = i + 1;
        }
    }

    private void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }

    private void LateUpdate()
    {
        if (sensor == null) return;

        Vector2 origin = sensor.Origin;
        float startAngle = sensor.FacingAngle - sensor.ViewAngle * 0.5f;
        float step = sensor.ViewAngle / segments;
        Color color = CurrentColor();

        vertices[0] = transform.InverseTransformPoint(origin);
        colors[0] = color;
        for (int i = 0; i <= segments; i++)
        {
            Vector2 direction = VisionSensor.Direction(startAngle + step * i);
            Vector2 point = origin + direction * sensor.GetVisibleDistance(direction, sensor.ViewDistance);
            vertices[i + 1] = transform.InverseTransformPoint(point);
            colors[i + 1] = color;
        }

        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
    }

    private Color CurrentColor()
    {
        if (detector == null) return calmColor;
        if (detector.IsAlerted) return chaseColor;
        if (detector.IsSearching) return alertColor;
        return Color.Lerp(calmColor, alertColor, detector.Detection);
    }
}
