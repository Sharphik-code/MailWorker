using UnityEngine;
using UnityEngine.UI;

public class InteractiveObject : MonoBehaviour
{
    [Header("Описание")]
    [TextArea(2, 8)] public string description = "Описание объекта";

    public GameObject descriptionPanel;
    public Text descriptionText;

    [Header("Обводка при открытом описании")]
    [Tooltip("Цвет обводки, пока описание открыто")]
    public Color selectedOutlineColor = new Color(0.2f, 0.8f, 1f, 1f);

    [Header("Правила")]
    public bool requireAlignedCamera = true;
    public bool closeOnSecondClick = false;

    [Tooltip("Закрывать описание, когда игрок начинает поворачивать камеру")]
    public bool closeOnCameraRotate = true;

    private static InteractiveObject _currentlyOpen;

    private bool _isOpen;
    private HoverOutline _outline;

    void Awake()
    {
        _outline = GetComponent<HoverOutline>();
        if (_outline == null) _outline = GetComponentInChildren<HoverOutline>();
    }

    void OnDestroy()
    {
        if (_currentlyOpen == this) _currentlyOpen = null;
    }

    void Update()
    {
        if (_isOpen && closeOnCameraRotate && !OrbitCameraController.IsAligned)
            Hide();
    }

    void OnMouseDown()
    {
        if (ToolManager.Instance != null && ToolManager.Instance.IsHoldingTool) return;
        if (DraggableObject.IsDragging) return;
        if (requireAlignedCamera && !OrbitCameraController.IsAligned) return;

        if (closeOnSecondClick && _isOpen) { Hide(); return; }
        Show();
    }

    public void Show()
    {
        if (_currentlyOpen != null && _currentlyOpen != this)
            _currentlyOpen.Hide();
        _currentlyOpen = this;

        if (descriptionPanel != null) descriptionPanel.SetActive(true);
        if (descriptionText != null) descriptionText.text = description;

        _isOpen = true;
        if (_outline != null) _outline.SetSelected(selectedOutlineColor);
    }

    public void Hide()
    {
        if (descriptionPanel != null) descriptionPanel.SetActive(false);
        _isOpen = false;
        if (_outline != null) _outline.ClearSelected();
        if (_currentlyOpen == this) _currentlyOpen = null;
    }

    public void Toggle()
    {
        if (_isOpen) Hide(); else Show();
    }
}