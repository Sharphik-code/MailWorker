using UnityEngine;

public class ToolPickup : MonoBehaviour
{
    public ToolType toolType = ToolType.None;

    [Header("Спрайты")]
    [Tooltip("Обычный вид — предмет лежит на столе")]
    public Sprite normalSprite;
    [Tooltip("Вид после подбора — пустое место (если null, ничего не меняется)")]
    public Sprite emptySprite;
    [Tooltip("Спрайт курсора, когда предмет в руке")]
    public Sprite cursorSprite;

    private SpriteRenderer _sr;
    private bool _isHeld;

    public bool IsHeld => _isHeld;

    void Awake()
    {
        var drag = GetComponent<DraggableObject>();
        if (drag != null && drag.Visual != null)
            _sr = drag.Visual.GetComponent<SpriteRenderer>();
        if (_sr == null) _sr = GetComponentInChildren<SpriteRenderer>();
        if (_sr == null) _sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        if (_sr != null && normalSprite != null) _sr.sprite = normalSprite;
    }

    void OnMouseDown()
    {
        if (DraggableObject.IsDragging) return;
        if (ToolManager.Instance == null) return;
        if (!OrbitCameraController.IsAligned) return;

        if (_isHeld)
        {
            ToolManager.Instance.DropCurrent();
            return;
        }

        _isHeld = true;
        if (_sr != null && emptySprite != null) _sr.sprite = emptySprite;
        ToolManager.Instance.Pickup(this, cursorSprite);
    }

    public void OnDropped()
    {
        _isHeld = false;
        if (_sr != null && normalSprite != null) _sr.sprite = normalSprite;
    }
}