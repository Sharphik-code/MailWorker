using UnityEngine;

public class OrbitCameraController : MonoBehaviour
{
    [Header("Мёртвая зона у краёв")]
    [Range(0.05f, 0.45f)] public float edgeZone = 0.2f;

    [Header("Вращение")]
    public float maxRotationSpeed = 400f;
    public float speedSmooth = 6f;

    [Header("Задержка между поворотами")]
    public float rotationCooldown = 0.6f;

    [Header("Доводка до стороны")]
    public bool snapToSides = true;
    public float snapSmooth = 20f;

    [Header("Выравнивание")]
    public float alignedTolerance = 5f;

    [Header("Ограничение поворотов (1 шаг = 90°)")]
    public int maxRotationsLeft = 1;
    public int maxRotationsRight = 2;

    public static bool IsAligned { get; private set; }
    public static bool ForceSnapRequested { get; set; }

    private float _currentYRotation;
    private float _currentSpeed;
    private float _minAngle;
    private float _maxAngle;
    private float _cooldownTimer = 0f;
    private bool _wasAligned = true;

    void Awake()
    {
        if (ConfigManager.Instance != null)
        {
            var cfg = ConfigManager.Instance.Config.Orbit;
            edgeZone = cfg.edgeZone;
            maxRotationSpeed = cfg.maxRotationSpeed;
            speedSmooth = cfg.speedSmooth;
            snapSmooth = cfg.snapSmooth;
            alignedTolerance = cfg.alignedTolerance;
            maxRotationsLeft = cfg.maxRotationsLeft;
            maxRotationsRight = cfg.maxRotationsRight;
            rotationCooldown = cfg.rotationCooldown;
        }
    }

    void Start()
    {
        _currentYRotation = transform.eulerAngles.y;
        if (_currentYRotation > 180f) _currentYRotation -= 360f;

        _minAngle = _currentYRotation - maxRotationsLeft * 90f;
        _maxAngle = _currentYRotation + maxRotationsRight * 90f;
        IsAligned = true;
        _wasAligned = true;
    }

    void Update()
    {
        if (ForceSnapRequested)
        {
            float nearest = Mathf.Round(_currentYRotation / 90f) * 90f;
            _currentYRotation = Mathf.LerpAngle(_currentYRotation, nearest, Time.deltaTime * snapSmooth * 2f);
            _currentYRotation = Mathf.Clamp(_currentYRotation, _minAngle, _maxAngle);
            transform.rotation = Quaternion.Euler(0f, _currentYRotation, 0f);

            float ns = Mathf.Round(_currentYRotation / 90f) * 90f;
            IsAligned = Mathf.Abs(Mathf.DeltaAngle(_currentYRotation, ns)) < alignedTolerance;
            return;
        }

        if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;

        float mouseX = Input.mousePosition.x / Screen.width;
        float direction = 0f;

        if (_cooldownTimer <= 0f)
        {
            if (mouseX < edgeZone) direction = -Mathf.InverseLerp(edgeZone, 0f, mouseX);
            else if (mouseX > 1f - edgeZone) direction = Mathf.InverseLerp(1f - edgeZone, 1f, mouseX);
        }

        if (direction != 0f)
        {
            _currentSpeed = Mathf.Lerp(_currentSpeed, direction * maxRotationSpeed, Time.deltaTime * speedSmooth);
            _currentYRotation += _currentSpeed * Time.deltaTime;
        }
        else
        {
            _currentSpeed = 0f;
            if (snapToSides)
            {
                float nearest = Mathf.Round(_currentYRotation / 90f) * 90f;
                _currentYRotation = Mathf.LerpAngle(_currentYRotation, nearest, Time.deltaTime * snapSmooth);
            }
        }

        _currentYRotation = Mathf.Clamp(_currentYRotation, _minAngle, _maxAngle);
        transform.rotation = Quaternion.Euler(0f, _currentYRotation, 0f);

        float nearestSide = Mathf.Round(_currentYRotation / 90f) * 90f;
        IsAligned = Mathf.Abs(Mathf.DeltaAngle(_currentYRotation, nearestSide)) < alignedTolerance;

        if (IsAligned && !_wasAligned && direction != 0f)
        {
            _cooldownTimer = rotationCooldown;
            _currentSpeed = 0f;
        }
        _wasAligned = IsAligned;
    }
}