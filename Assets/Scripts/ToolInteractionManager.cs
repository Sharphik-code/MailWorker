using UnityEngine;
using UnityEngine.EventSystems;

public class ToolInteractionManager : MonoBehaviour
{
    public static ToolInteractionManager Instance { get; private set; }

    [Header("Нож / Скотч")]
    public float cutDuration = 0.5f;
    public float moveThresholdPx = 0.5f;
    [Range(0.1f, 1f)] public float topPortion = 0.6f;

    [Header("Отладка")]
    public bool debugLogs = false;

    private Vector3 _lastMousePos;
    private float _accumulatedMove;
    private float _cutProgress;
    private BoxController _cutTarget;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (ConfigManager.Instance != null)
        {
            var cfg = ConfigManager.Instance.Config.Tools;
            cutDuration = cfg.cutDuration;
            moveThresholdPx = cfg.moveThresholdPx;
            topPortion = cfg.topPortion;
        }
    }

    void Start() { _lastMousePos = Input.mousePosition; }

    void Update()
    {
        Vector3 delta = Input.mousePosition - _lastMousePos;
        _lastMousePos = Input.mousePosition;
        float moveDist = delta.magnitude;

        var tm = ToolManager.Instance;
        if (tm == null || !tm.IsHoldingTool) { Reset(); return; }

        if (tm.HasTool(ToolType.Knife) || tm.HasTool(ToolType.Tape))
            HandleKnifeTape(moveDist);
        else if (tm.HasTool(ToolType.MagnifyingGlass))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            HandleLupa();
        }
    }

    void HandleLupa()
    {
        if (!Input.GetMouseButtonDown(0)) return;
        var box = RaycastBox(topOnly: false);
        if (box != null) box.ShowNumber();
    }

    void HandleKnifeTape(float moveDist)
    {
        if (!Input.GetMouseButton(0)) { Reset(); return; }

        var box = RaycastBox(topOnly: true);
        if (box == null)
        {
            if (debugLogs && Input.GetMouseButton(0)) Debug.Log("[Tool] Луч не попал в коробку или попал ниже TopPortion.");
            return;
        }

        bool isKnife = ToolManager.Instance.HasTool(ToolType.Knife);
        bool valid = isKnife ? box.CanCut : box.CanTape;

        if (!valid)
        {
            if (debugLogs) Debug.Log($"[Tool] Коробка не подходит для действия. State: {box.State}, isKnife: {isKnife}");
            Reset();
            return;
        }
        if (moveDist <= 0.01f) return;

        _accumulatedMove += moveDist;
        if (_accumulatedMove < moveThresholdPx) return;
        _accumulatedMove = 0f;

        if (_cutTarget != box) { _cutTarget = box; _cutProgress = 0; }
        _cutProgress += Time.deltaTime;

        if (debugLogs) Debug.Log($"[Tool] {box.name} прогресс: {_cutProgress:0.##}/{cutDuration}");

        if (_cutProgress >= cutDuration)
        {
            _cutProgress = 0;
            if (isKnife) box.OnCutCompleted();
            else box.OnTapeCompleted();
            _cutTarget = null;
        }
    }

    void Reset() { _cutProgress = 0; _accumulatedMove = 0f; _cutTarget = null; }

    BoxController RaycastBox(bool topOnly)
    {
        Camera cam = Camera.main;
        if (cam == null) return null;
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out var hit, 200f)) return null;

        var box = hit.collider.GetComponentInParent<BoxController>();
        if (box == null) return null;

        if (topOnly)
        {
            var mainCollider = box.GetComponent<Collider>();
            Bounds b = mainCollider != null ? mainCollider.bounds : hit.collider.bounds;

            float topStart = b.min.y + b.size.y * (1f - topPortion);

            if (hit.point.y < topStart)
            {
                if (debugLogs) Debug.Log($"[Tool] Попадание ниже верхней части. y={hit.point.y:0.##}, topStart={topStart:0.##}");
                return null;
            }
        }
        return box;
    }
}