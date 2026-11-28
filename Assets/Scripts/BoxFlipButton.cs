using UnityEngine;
using UnityEngine.UI;

public class BoxFlipButton : MonoBehaviour
{
    public BoxController box;

    [Header("Настройки кнопки")]
    public Image buttonImage;
    public SpriteRenderer buttonRenderer;

    public Sprite flipSprite;
    public Sprite flipBackSprite;

    [Header("Сообщение (опционально)")]
    public Text messageText;
    private float _messageHideTime;

    private Button _uiButton;

    void Awake()
    {
        if (buttonImage == null) buttonImage = GetComponent<Image>();
        if (buttonRenderer == null) buttonRenderer = GetComponent<SpriteRenderer>();
        _uiButton = GetComponent<Button>();

        if (messageText != null) messageText.gameObject.SetActive(false);
    }

    void Start()
    {
        if (_uiButton != null)
        {
            _uiButton.onClick.AddListener(OnClickButton);
        }
    }

    void Update()
    {
        bool show = OrbitCameraController.IsAligned &&
                   (box.State == BoxState.Cut || box.State == BoxState.Flipped);

        if (buttonImage != null)
        {
            buttonImage.enabled = show;
            if (_uiButton != null) _uiButton.interactable = show;
        }

        if (buttonRenderer != null)
        {
            buttonRenderer.enabled = show;
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = show;
        }

        if (show)
        {
            Sprite targetSprite = (box.State == BoxState.Cut) ? flipSprite : flipBackSprite;
            if (buttonImage != null) buttonImage.sprite = targetSprite;
            if (buttonRenderer != null) buttonRenderer.sprite = targetSprite;
        }

        if (messageText != null && messageText.gameObject.activeSelf && Time.time > _messageHideTime)
        {
            messageText.gameObject.SetActive(false);
        }
    }

    void OnMouseDown()
    {
        if (OrbitCameraController.IsAligned && box != null)
            box.ToggleFlip();
    }

    public void OnClickButton()
    {
        if (OrbitCameraController.IsAligned && box != null)
            box.ToggleFlip();
    }

    public void ShowMessage(string msg)
    {
        if (messageText != null)
        {
            messageText.text = msg;
            messageText.gameObject.SetActive(true);
            _messageHideTime = Time.time + 3f;
        }
    }
}