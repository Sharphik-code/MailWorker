using System;
using UnityEngine;
using UnityEngine.UI;

public class BoxButtonManager : MonoBehaviour
{
    public static BoxButtonManager Instance { get; private set; }

    [Header("UI")]
    public Button flipButton;
    public Text flipButtonText;
    public Text messageText;
    public float messageDuration = 3f;

    private Action _currentAction;
    private BoxController _currentBox;
    private float _messageHideTime;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (flipButton != null)
        {
            flipButton.onClick.AddListener(OnFlipClicked);
            flipButton.gameObject.SetActive(false);
        }
        if (messageText != null) messageText.gameObject.SetActive(false);
    }

    void Update()
    {
        if (messageText != null && messageText.gameObject.activeSelf && Time.time > _messageHideTime)
            messageText.gameObject.SetActive(false);

        if (_currentBox == null) return;
        bool aligned = OrbitCameraController.IsAligned;
        if (flipButton != null && flipButton.gameObject.activeSelf != aligned)
            flipButton.gameObject.SetActive(aligned);
    }

    public void Show(BoxController box, string label, Action onClick)
    {
        _currentBox = box;
        _currentAction = onClick;
        if (flipButtonText != null) flipButtonText.text = label;
        if (flipButton != null) flipButton.gameObject.SetActive(OrbitCameraController.IsAligned);
    }

    public void Hide()
    {
        _currentBox = null;
        _currentAction = null;
        if (flipButton != null) flipButton.gameObject.SetActive(false);
    }

    public void ShowMessage(string msg)
    {
        if (messageText == null) return;
        messageText.text = msg;
        messageText.gameObject.SetActive(true);
        _messageHideTime = Time.time + messageDuration;
    }

    void OnFlipClicked() { _currentAction?.Invoke(); }
}