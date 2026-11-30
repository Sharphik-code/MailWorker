using UnityEngine;

[DisallowMultipleComponent]
public class BoxItemDescription : MonoBehaviour
{
    [Header("Описание")]
    [Tooltip("Если пусто, берётся displayName из Items по ItemName, затем ItemName")]
    [TextArea(2, 8)] public string description = "";

    [Header("Обводка при открытом описании")]
    public Color selectedOutlineColor = new Color(0.2f, 0.8f, 1f, 1f);

    [Header("Правила")]
    public bool requireAlignedCamera = true;
    public bool closeOnSecondClick = true;

    [Tooltip("Закрывать описание, когда игрок начинает поворачивать камеру")]
    public bool closeOnCameraRotate = true;

    private static BoxItemDescription _currentlyOpen;

    private bool _isOpen;
    private HoverOutline _outline;

    void Awake()
    {
        _outline = GetComponent<HoverOutline>();
        if (_outline == null) _outline = GetComponentInChildren<HoverOutline>();
    }

    void OnDestroy()
    {
        if (_currentlyOpen == this) Hide();
    }

    void Update()
    {
        if (_isOpen && closeOnCameraRotate && !OrbitCameraController.IsAligned)
            Hide();

        if (!Input.GetMouseButtonDown(1)) return;
        if (ToolManager.Instance != null && ToolManager.Instance.IsHoldingTool) return;
        if (DraggableObject.IsDragging) return;
        if (requireAlignedCamera && !OrbitCameraController.IsAligned) return;
        if (!IsMouseOverThisObject()) return;

        if (closeOnSecondClick && _isOpen) Hide();
        else Show();
    }

    bool IsMouseOverThisObject()
    {
        Camera cam = Camera.main;
        if (cam == null) return false;

        Vector2 point2D = cam.ScreenToWorldPoint(Input.mousePosition);
        Collider2D hit2D = Physics2D.OverlapPoint(point2D);
        if (hit2D != null)
            return hit2D.GetComponentInParent<BoxItemDescription>() == this;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out var hit, 200f)) return false;

        return hit.collider.GetComponentInParent<BoxItemDescription>() == this;
    }

    public void Show()
    {
        if (_currentlyOpen != null && _currentlyOpen != this)
            _currentlyOpen.Hide();
        InteractiveObject.HideCurrent();

        _currentlyOpen = this;

        ItemDescriptionUI.EnsureInstance();
        if (ItemDescriptionUI.Instance != null)
            ItemDescriptionUI.Instance.Show(GetDescriptionText());

        _isOpen = true;
        if (_outline != null) _outline.SetSelected(selectedOutlineColor);
    }

    public void Hide()
    {
        if (_currentlyOpen == this)
        {
            if (ItemDescriptionUI.Instance != null)
                ItemDescriptionUI.Instance.Hide();
            _currentlyOpen = null;
        }
        _isOpen = false;
        if (_outline != null) _outline.ClearSelected();
    }

    public void Toggle()
    {
        if (_isOpen) Hide(); else Show();
    }

    public static void HideCurrent()
    {
        if (_currentlyOpen != null) _currentlyOpen.Hide();
    }

    string GetDescriptionText()
    {
        if (!string.IsNullOrWhiteSpace(description)) return description;

        BoxItem boxItem = GetComponent<BoxItem>();
        if (boxItem != null)
        {
            string id = boxItem.ItemName;
            GameConfig config = ConfigManager.Instance != null ? ConfigManager.Instance.Config : null;

            if (config != null && config.Items != null && !string.IsNullOrWhiteSpace(id))
            {
                foreach (ItemEntry entry in config.Items)
                {
                    if (entry != null && entry.id == id && !string.IsNullOrWhiteSpace(entry.displayName))
                        return entry.displayName;
                }
            }

            if (!string.IsNullOrWhiteSpace(id)) return id;
        }

        return name;
    }
}
