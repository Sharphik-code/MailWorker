using UnityEngine;

public class Shutter : MonoBehaviour
{
    public Transform shutterTransform;
    public Vector3 closedOffset = new Vector3(0, -3, 0);
    public float speed = 5f;

    [Header("Звуки")]
    public AudioSource audioSource;
    public AudioClip closeSound;

    private Vector3 _openPos;
    private Vector3 _closedPos;
    private Vector3 _targetPos;
    private bool _isMoving = false;
    private System.Action _onReachTarget;

    void Awake()
    {
        audioSource = GameSounds.Resolve(audioSource, this);
    }

    void Start()
    {
        if (shutterTransform == null) shutterTransform = transform;
        _openPos = shutterTransform.position;
        _closedPos = _openPos + closedOffset;
        _targetPos = _openPos;
    }

    void Update()
    {
        if (_isMoving)
        {
            shutterTransform.position = Vector3.MoveTowards(shutterTransform.position, _targetPos, speed * Time.deltaTime);
            if (Vector3.Distance(shutterTransform.position, _targetPos) < 0.05f)
            {
                _isMoving = false;
                var callback = _onReachTarget;
                _onReachTarget = null;
                callback?.Invoke();
            }
        }
    }

    public void Close(System.Action onClosed)
    {
        GameSounds.Play(closeSound, audioSource, transform);
        _targetPos = _closedPos;
        _isMoving = true;
        _onReachTarget = onClosed;
    }
    public void Open(System.Action onOpened) { _targetPos = _openPos; _isMoving = true; _onReachTarget = onOpened; }
}