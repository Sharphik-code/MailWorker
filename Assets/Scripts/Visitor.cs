using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Visitor : MonoBehaviour
{
    public GameObject descriptionPanel;
    public Text descriptionText;
    public float moveSpeed = 2f;

    [Header("Реакция")]
    public float rejectionMessageDuration = 3f;

    [Header("Звуки")]
    public AudioSource audioSource;
    public AudioClip footstepSound;
    public float footstepVolume = 1f;

    [HideInInspector] public string RequestedBoxNumber;

    private Vector3 _spawnPos;
    private Vector3 _targetPos;
    private bool _isLeaving = false;
    private bool _hasArrived = false;
    private bool _showingResultMessage = false;
    private Coroutine _takePackageRoutine;

    void Awake()
    {
        audioSource = GameSounds.Resolve(audioSource, this);
    }

    public void Setup(Vector3 spawn, Vector3 target, string requestedBox)
    {
        _spawnPos = spawn;
        _targetPos = target;
        RequestedBoxNumber = requestedBox;
        transform.position = spawn;

        PlayFootstep();
        if (descriptionPanel != null) descriptionPanel.SetActive(false);
    }

    public void ApplySprite(Sprite sprite)
    {
        if (sprite == null) return;

        SpriteRenderer renderer = GetComponent<SpriteRenderer>();
        if (renderer == null) renderer = GetComponentInChildren<SpriteRenderer>();
        if (renderer != null) renderer.sprite = sprite;
    }

    void Update()
    {
        if (!_hasArrived)
        {
            transform.position = Vector3.MoveTowards(transform.position, _targetPos, moveSpeed * Time.deltaTime);
            if (Vector3.Distance(transform.position, _targetPos) < 0.05f)
            {
                _hasArrived = true;
                if (descriptionPanel != null) descriptionPanel.SetActive(true);
                if (descriptionText != null && !_showingResultMessage)
                    descriptionText.text = $"Здравствуйте! Мне нужна посылка {RequestedBoxNumber}.";
            }
        }
        else if (_isLeaving)
        {
            transform.position = Vector3.MoveTowards(transform.position, _spawnPos, moveSpeed * Time.deltaTime);
            if (Vector3.Distance(transform.position, _spawnPos) < 0.05f)
            {
                Destroy(gameObject);
            }
        }
    }

    private void PlayFootstep()
    {
        if (footstepSound == null) return;
        GameSounds.Play(footstepSound, audioSource, transform, footstepVolume);
    }

    public void Leave()
    {
        if (_takePackageRoutine != null)
        {
            StopCoroutine(_takePackageRoutine);
            _takePackageRoutine = null;
        }

        if (_isLeaving) return;
        _isLeaving = true;
        PlayFootstep();
        if (descriptionPanel != null) descriptionPanel.SetActive(false);
    }

    public void TakePackageAndLeave(string reason)
    {
        if (_isLeaving) return;

        CancelInvoke(nameof(RestoreRequest));
        _showingResultMessage = true;

        if (descriptionPanel != null) descriptionPanel.SetActive(true);
        if (descriptionText != null) descriptionText.text = reason;

        if (_takePackageRoutine != null) StopCoroutine(_takePackageRoutine);
        _takePackageRoutine = StartCoroutine(LeaveAfterMessage());
    }

    IEnumerator LeaveAfterMessage()
    {
        yield return new WaitForSeconds(rejectionMessageDuration);
        _takePackageRoutine = null;
        _showingResultMessage = false;
        Leave();
    }

    public void RejectPackage(string reason)
    {
        if (descriptionText != null)
        {
            descriptionText.text = reason;
        }
        CancelInvoke(nameof(RestoreRequest));
        Invoke(nameof(RestoreRequest), 3f);
    }

    private void RestoreRequest()
    {
        if (!_isLeaving && !_showingResultMessage && descriptionText != null)
        {
            descriptionText.text = $"Здравствуйте! Мне нужна посылка {RequestedBoxNumber}.";
        }
    }
}