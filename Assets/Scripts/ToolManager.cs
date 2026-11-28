using UnityEngine;
using UnityEngine.UI;

public class ToolManager : MonoBehaviour
{
    public static ToolManager Instance { get; private set; }

    [Header("Курсор")]
    public float cursorScale = 1f;
    public Vector2 cursorOffset = Vector2.zero;

    private ToolType _currentTool = ToolType.None;
    private ToolPickup _currentPickup;
    private Canvas _canvas;
    private Image _cursorImage;

    public ToolType CurrentTool => _currentTool;
    public bool IsHoldingTool => _currentTool != ToolType.None;
    public bool HasTool(ToolType t) => _currentTool == t;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        CreateCursorUI();
    }

    void CreateCursorUI()
    {
        var go = new GameObject("~ToolCursorCanvas");
        go.transform.SetParent(transform, false);
        _canvas = go.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 9999;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

        var imgGo = new GameObject("Cursor");
        imgGo.transform.SetParent(go.transform, false);
        _cursorImage = imgGo.AddComponent<Image>();
        _cursorImage.raycastTarget = false;
        _cursorImage.preserveAspect = true;
        _cursorImage.enabled = false;
    }

    void Update()
    {
        if (!IsHoldingTool) return;

        _cursorImage.rectTransform.position = (Vector2)Input.mousePosition + cursorOffset;

        if (Input.GetMouseButtonDown(1)) { DropCurrent(); return; }

        if (!OrbitCameraController.IsAligned) { DropCurrent(); }
    }

    public void Pickup(ToolPickup tool, Sprite cursorSprite)
    {
        if (_currentPickup != null && _currentPickup != tool) _currentPickup.OnDropped();

        _currentTool = tool.toolType;
        _currentPickup = tool;

        if (cursorSprite != null)
        {
            _cursorImage.sprite = cursorSprite;
            _cursorImage.enabled = true;
            _cursorImage.rectTransform.sizeDelta = new Vector2(
                cursorSprite.rect.width * cursorScale,
                cursorSprite.rect.height * cursorScale);
            Cursor.visible = false;
        }
    }

    public void DropCurrent()
    {
        if (_currentPickup == null) return;
        var p = _currentPickup;
        _currentPickup = null;
        _currentTool = ToolType.None;
        _cursorImage.enabled = false;
        Cursor.visible = true;
        p.OnDropped();
    }
}