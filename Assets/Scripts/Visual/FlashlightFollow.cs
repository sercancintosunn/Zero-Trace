using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Muhafızın feneri: görüş konisiyle aynı yöne ve aynı menzile bakan 2D spot ışık.
/// Sakinken sıcak beyaz, şüphelenince sarı, kovalarken kırmızı.
/// </summary>
[RequireComponent(typeof(Light2D))]
public class FlashlightFollow : MonoBehaviour
{
    [SerializeField] private Color calmColor = new Color(1f, 0.93f, 0.78f);
    [SerializeField] private Color alertColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color chaseColor = new Color(1f, 0.25f, 0.2f);
    [SerializeField, Min(0f)] private float extraAngle = 10f;

    private Light2D flashlight;
    private VisionSensor sensor;
    private IDetector detector;

    private void Awake()
    {
        flashlight = GetComponent<Light2D>();
        sensor = GetComponentInParent<VisionSensor>();
        detector = GetComponentInParent<IDetector>();
    }

    private void LateUpdate()
    {
        if (sensor == null) return;

        // Spot ışık transform'un "yukarı" yönüne bakar; açı 0 = sağ olduğu için 90 çıkarılır.
        transform.rotation = Quaternion.Euler(0f, 0f, sensor.FacingAngle - 90f);
        flashlight.pointLightOuterRadius = sensor.ViewDistance;
        flashlight.pointLightOuterAngle = Mathf.Min(360f, sensor.ViewAngle + extraAngle);
        flashlight.pointLightInnerAngle = flashlight.pointLightOuterAngle * 0.5f;

        if (detector == null) return;
        if (detector.IsAlerted) flashlight.color = chaseColor;
        else if (detector.IsSearching) flashlight.color = alertColor;
        else flashlight.color = Color.Lerp(calmColor, alertColor, detector.Detection);
    }
}
