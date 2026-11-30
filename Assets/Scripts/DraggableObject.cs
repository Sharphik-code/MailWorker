using UnityEngine;

public class DraggableObject : MonoBehaviour
{
    [Header("Правила перетаскивания")]
    public bool forbidBetweenRotations = false;
    public bool cancelDragWhenRotating = false;

    [Header("Правила отпускания")]
    public bool forbidDropBetweenRotations = false;

    [Header("Ориентация")]
    public bool faceCamera = true;

    [Header("Внешний вид")]
    public float visualScale = 1f;

    [Header("Физика")]
    public bool disablePhysicsWhileDragging = true;
    public bool lockTumbling = true;

    [Header("Звуки")]
    public AudioSource audioSource;
    public AudioClip pickupSound;
    public AudioClip dropSound;
    public float dropImpactSpeed = 1.5f;
    public float dropSoundCooldown = 0.15f;

    public static bool IsDragging { get; private set; }
    public bool IsBeingDragged => _isDragging;
    public Transform Visual => _visual;

    private bool _isDragging;
    private bool _pendingRelease;
    private Vector3 _camLocalPos;
    private Vector3 _lastMouseScreenPos;
    private Rigidbody _rb;
    private Transform _visual;
    private Vector3 _visualOffset;

    private bool _trueOrigIsKinematic;
    private bool _trueOrigUseGravity;
    private bool _trueOrigDetectCollisions;
    private float _lastDropSoundTime = -100f;

    void Awake()
    {
        audioSource = GameSounds.Resolve(audioSource, this);

        _rb = GetComponent<Rigidbody>();
        if (_rb == null)
        {
            Debug.LogError($"[DraggableObject '{name}'] нужен Rigidbody.", this);
            enabled = false;
            return;
        }

        _trueOrigIsKinematic = _rb.isKinematic;
        _trueOrigUseGravity = _rb.useGravity;
        _trueOrigDetectCollisions = _rb.detectCollisions;

        if (lockTumbling)
            _rb.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        _visual = CreateOrFindVisual();
        if (_visual == null)
        {
            Debug.LogError($"[DraggableObject '{name}'] не найден SpriteRenderer.", this);
            enabled = false;
            return;
        }
        if (_visual != transform)
        {
            _visualOffset = _visual.position - transform.position;
            _visual.SetParent(null, true);
            _visual.localScale = Vector3.one * visualScale;
        }
    }

    void OnMouseDown()
    {
        if (ToolManager.Instance != null && ToolManager.Instance.IsHoldingTool) return;
        if (forbidBetweenRotations && !OrbitCameraController.IsAligned) return;

        _isDragging = true;
        _pendingRelease = false;
        IsDragging = true;

        GameSounds.Play(pickupSound, audioSource, transform);

        Camera cam = Camera.main;
        if (cam != null)
        {
            _camLocalPos = cam.transform.InverseTransformPoint(transform.position);
            _lastMouseScreenPos = Input.mousePosition;
        }

        if (disablePhysicsWhileDragging)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;

            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.detectCollisions = false;
        }
    }

    void OnMouseDrag()
    {
        if (!_isDragging || _pendingRelease) return;

        if (cancelDragWhenRotating && !OrbitCameraController.IsAligned)
        {
            BeginPendingRelease();
            return;
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 currentMouse = Input.mousePosition;
        float depth = _camLocalPos.z;

        Vector3 curWorld = cam.ScreenToWorldPoint(new Vector3(currentMouse.x, currentMouse.y, depth));
        Vector3 prevWorld = cam.ScreenToWorldPoint(new Vector3(_lastMouseScreenPos.x, _lastMouseScreenPos.y, depth));

        _camLocalPos += cam.transform.InverseTransformVector(curWorld - prevWorld);
        _lastMouseScreenPos = currentMouse;
    }

    void OnMouseUp()
    {
        if (!_isDragging || _pendingRelease) return;

        if (OrbitCameraController.IsAligned)
        {
            var boxItem = GetComponent<BoxItem>();
            if (boxItem != null)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Ray ray = cam.ScreenPointToRay(Input.mousePosition);
                    if (Physics.Raycast(ray, out var hit, 200f))
                    {
                        var trash = hit.collider.GetComponentInParent<TrashBin>();
                        if (trash != null)
                        {
                            if (boxItem.SourceBox != null)
                                boxItem.SourceBox.OnItemTrashed(boxItem);

                            Destroy(gameObject);
                            _isDragging = false;
                            _pendingRelease = false;
                            IsDragging = false;
                            return;
                        }

                        var box = hit.collider.GetComponentInParent<BoxController>();
                        if (box != null && box.TryStoreItem(boxItem))
                        {
                            _isDragging = false;
                            _pendingRelease = false;
                            IsDragging = false;
                            return;
                        }
                    }
                }
            }
        }

        if (forbidDropBetweenRotations && !OrbitCameraController.IsAligned)
        {
            BeginPendingRelease();
            return;
        }
        ReleaseDrag();
    }

    void OnCollisionEnter(Collision collision)
    {
        if (_isDragging || dropSound == null) return;
        if (collision.relativeVelocity.magnitude < dropImpactSpeed) return;
        if (Time.time - _lastDropSoundTime < dropSoundCooldown) return;

        _lastDropSoundTime = Time.time;
        GameSounds.Play(dropSound, audioSource, transform);
    }

    void BeginPendingRelease()
    {
        _pendingRelease = true;
        if (_rb != null && !_rb.isKinematic)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
        OrbitCameraController.ForceSnapRequested = true;
    }

    void Update()
    {
        if (_pendingRelease && _isDragging && OrbitCameraController.IsAligned)
            ReleaseDrag();
    }

    void FixedUpdate()
    {
        if (_rb == null || !_isDragging || _pendingRelease) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 target = cam.transform.TransformPoint(_camLocalPos);
        _rb.MovePosition(target);
    }

    void LateUpdate()
    {
        if (_visual == null || _visual == transform) return;
        _visual.position = transform.position + _visualOffset;

        if (faceCamera)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 toCamera = cam.transform.position - _visual.position;
            if (toCamera.sqrMagnitude < 0.000001f) return;
            _visual.rotation = Quaternion.LookRotation(toCamera, cam.transform.up);
        }
    }

    void ReleaseDrag()
    {
        if (!_isDragging) return;
        _isDragging = false;
        _pendingRelease = false;
        IsDragging = false;
        OrbitCameraController.ForceSnapRequested = false;

        if (disablePhysicsWhileDragging)
        {
            _rb.isKinematic = _trueOrigIsKinematic;
            _rb.useGravity = _trueOrigUseGravity;
            _rb.detectCollisions = _trueOrigDetectCollisions;
        }

        if (!_rb.isKinematic)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
    }

    Transform CreateOrFindVisual()
    {
        Transform existing = transform.Find("Visual");
        if (existing != null && existing.GetComponent<SpriteRenderer>() != null)
            return existing;

        foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
            if (sr.transform != transform) return sr.transform;

        SpriteRenderer selfSR = GetComponent<SpriteRenderer>();
        if (selfSR != null)
        {
            GameObject visualGO = new GameObject("Visual");
            visualGO.transform.SetParent(transform, false);
            SpriteRenderer newSR = visualGO.AddComponent<SpriteRenderer>();
            newSR.sprite = selfSR.sprite;
            newSR.color = selfSR.color;
            newSR.flipX = selfSR.flipX;
            newSR.flipY = selfSR.flipY;
            newSR.sortingLayerID = selfSR.sortingLayerID;
            newSR.sortingOrder = selfSR.sortingOrder;
            newSR.sharedMaterial = selfSR.sharedMaterial;
            selfSR.enabled = false;
            return visualGO.transform;
        }
        return null;
    }

    void OnDestroy()
    {
        if (_visual != null && _visual != transform) Destroy(_visual.gameObject);
    }
}