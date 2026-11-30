using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public enum BoxState { Closed, Cut, Flipped, Sealed }

public class BoxController : MonoBehaviour
{
    [Header("Номер коробки")]
    public bool randomizeNumber = true;
    public string[] letterCombinations = { "CN", "RU", "US" };
    public string boxNumber;

    [Header("Текстуры")]
    public Sprite closedSprite;
    public Sprite cutSprite;
    public Sprite flippedSprite;
    public Sprite sealedSprite;
    public SpriteRenderer boxRenderer;

    [Header("Содержимое")]
    public BoxItemType[] itemPool;
    public GameObject defaultItemPrefab;
    public int minItems = 1;
    public int maxItems = 3;

    [Header("Спавн предметов")]
    public Transform[] spawnPoints;
    public Vector3 randomScatter = new Vector3(0.3f, 0.1f, 0f);
    public float liftThreshold = 0.5f;
    public float requiredLiftTime = 4f;

    [Header("Звуки")]
    public AudioSource audioSource;
    public AudioClip flipSound;
    public AudioClip cutSound;
    public AudioClip tapeSound;
    public AudioClip itemsSpawnSound;

    [Header("UI")]
    public GameObject numberDisplayRoot;
    public Text numberDisplayText;
    public float numberDisplayDuration = 3f;
    public BoxFlipButton flipButton;

    public BoxState State { get; private set; } = BoxState.Closed;
    public bool IsValidContents { get; private set; }

    private bool _hasBeenOpenedOnce = false;
    private bool _waitingForLift = false;
    private bool _itemsSpawned = false;
    private Vector3 _cutPosition;
    private float _liftTimer = 0f;

    private readonly List<BoxItemType> _originalContents = new();
    private readonly List<BoxItem> _liveItems = new();
    private readonly Dictionary<string, int> _storedCounts = new();
    private readonly Dictionary<string, int> _trashCounts = new();

    private Coroutine _numberCoroutine;
    private BoxItemType[] _activeItemPool;

    public bool CanCut => State == BoxState.Closed && ToolManager.Instance != null && ToolManager.Instance.HasTool(ToolType.Knife);
    public bool CanTape => State == BoxState.Cut && ToolManager.Instance != null && ToolManager.Instance.HasTool(ToolType.Tape);

    public bool HasItems()
    {
        return _originalContents.Count > 0 || _storedCounts.Values.Sum() > 0 || _liveItems.Count > 0;
    }

    void Awake()
    {
        audioSource = GameSounds.Resolve(audioSource, this);

        if (ConfigManager.Instance != null)
        {
            var cfg = ConfigManager.Instance.Config.Box;
            minItems = cfg.minItems;
            maxItems = cfg.maxItems;
            liftThreshold = cfg.liftThreshold;
            requiredLiftTime = cfg.requiredLiftTime;
        }

        _activeItemPool = ResolveItemPool();

        if (randomizeNumber) GenerateRandomNumber();
        if (numberDisplayRoot != null) numberDisplayRoot.SetActive(false);
    }

    void Start()
    {
        ResolveRenderer();
        SetSprite(closedSprite);
    }

    void ResolveRenderer()
    {
        var drag = GetComponent<DraggableObject>();
        if (drag != null && drag.Visual != null)
            boxRenderer = drag.Visual.GetComponent<SpriteRenderer>();

        if (boxRenderer == null)
        {
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (r.gameObject != gameObject) { boxRenderer = r; break; }
            }
        }
    }

    void SetSprite(Sprite s)
    {
        if (s == null) return;
        if (boxRenderer == null) ResolveRenderer();
        if (boxRenderer != null) boxRenderer.sprite = s;
    }

    void GenerateRandomNumber()
    {
        int digits = Random.Range(0, 1000000000);
        string digitStr = digits.ToString("D9");
        string letters = "CN";
        if (letterCombinations != null && letterCombinations.Length > 0)
            letters = letterCombinations[Random.Range(0, letterCombinations.Length)];
        boxNumber = $"ST{digitStr}{letters}";
    }

    void Update()
    {
        if (numberDisplayRoot != null && numberDisplayRoot.activeSelf && !OrbitCameraController.IsAligned)
            numberDisplayRoot.SetActive(false);

        if (_waitingForLift && !_itemsSpawned)
        {
            if (transform.position.y > _cutPosition.y + liftThreshold)
            {
                _liftTimer += Time.deltaTime;
                if (_liftTimer >= requiredLiftTime)
                {
                    _itemsSpawned = true;
                    _waitingForLift = false;
                    GenerateContents();
                    SpawnItems();
                }
            }
            else
            {
                _liftTimer = 0f;
            }
        }
    }

    public void OnCutCompleted()
    {
        if (State != BoxState.Closed) return;
        State = BoxState.Cut;
        SetSprite(cutSprite);
        GameSounds.Play(cutSound, audioSource, transform);
    }

    public void OnTapeCompleted()
    {
        if (State != BoxState.Cut) return;

        _liveItems.RemoveAll(it => it == null);
        var problems = ValidateContents();

        IsValidContents = (problems.Count == 0);
        State = BoxState.Sealed;
        SetSprite(sealedSprite);
        GameSounds.Play(tapeSound, audioSource, transform);
    }

    public void ToggleFlip()
    {
        if (State != BoxState.Cut && State != BoxState.Flipped) return;

        GameSounds.Play(flipSound, audioSource, transform);
        if (State == BoxState.Cut) FlipOpen();
        else FlipBack();
    }

    void FlipOpen()
    {
        State = BoxState.Flipped;
        SetSprite(flippedSprite);

        if (!_hasBeenOpenedOnce)
        {
            _hasBeenOpenedOnce = true;
            _cutPosition = transform.position;
            _waitingForLift = true;
            _liftTimer = 0f;
            _itemsSpawned = false;
        }
    }

    void FlipBack()
    {
        State = BoxState.Cut;
        SetSprite(cutSprite);
        _waitingForLift = false;
    }

    public bool TryStoreItem(BoxItem item)
    {
        if (State != BoxState.Cut && State != BoxState.Flipped) return false;
        if (item == null || item.SourceBox != this) return false;

        _storedCounts[item.ItemName] = _storedCounts.GetValueOrDefault(item.ItemName, 0) + 1;
        _liveItems.Remove(item);
        Destroy(item.gameObject);
        return true;
    }

    BoxItemType[] ResolveItemPool()
    {
        GameConfig config = ConfigManager.Instance != null ? ConfigManager.Instance.Config : null;
        if (config != null && config.Items != null && config.Items.Length > 0)
        {
            List<BoxItemType> resolved = BuildConfigItemPool(config.Items);
            if (resolved.Count > 0) return resolved.ToArray();
            Debug.LogWarning("[BoxController] Не удалось загрузить предметы из конфига. Использую itemPool из инспектора.");
        }

        return itemPool ?? new BoxItemType[0];
    }

    List<BoxItemType> BuildConfigItemPool(ItemEntry[] entries)
    {
        var result = new List<BoxItemType>();
        foreach (ItemEntry entry in entries)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.id)) continue;

            GameObject prefab = null;
            if (!string.IsNullOrWhiteSpace(entry.prefabResource))
                prefab = ConfigAssetLoader.LoadPrefab(entry.prefabResource);
            if (prefab == null) prefab = GetDefaultItemPrefab();

            if (prefab == null)
            {
                Debug.LogWarning($"[BoxController] Для предмета '{entry.id}' нет префаба.");
                continue;
            }

            result.Add(new BoxItemType
            {
                itemName = entry.id,
                prefab = prefab,
                spriteFile = entry.spriteFile
            });
        }

        return result;
    }

    GameObject GetDefaultItemPrefab()
    {
        if (defaultItemPrefab != null) return defaultItemPrefab;
        if (itemPool == null) return null;

        foreach (BoxItemType type in itemPool)
            if (type != null && type.prefab != null)
                return type.prefab;

        return null;
    }

    void GenerateContents()
    {
        _originalContents.Clear();
        _liveItems.Clear();
        _storedCounts.Clear();
        _trashCounts.Clear();

        if (_activeItemPool == null || _activeItemPool.Length == 0) return;

        int n = Random.Range(minItems, maxItems + 1);
        for (int i = 0; i < n; i++)
            _originalContents.Add(_activeItemPool[Random.Range(0, _activeItemPool.Length)]);
    }

    void SpawnItems()
    {
        Vector3 fallback = transform.position + Vector3.down * 0.5f;

        for (int i = 0; i < _originalContents.Count; i++)
        {
            var type = _originalContents[i];
            if (type == null || type.prefab == null) continue;

            Vector3 pos = (spawnPoints != null && spawnPoints.Length > 0)
                ? spawnPoints[i % spawnPoints.Length].position : fallback;

            Vector3 scatter = new Vector3(
                Random.Range(-randomScatter.x, randomScatter.x),
                Random.Range(-randomScatter.y, randomScatter.y),
                Random.Range(-randomScatter.z, randomScatter.z));

            var go = Instantiate(type.prefab, pos + scatter, Quaternion.identity);
            var item = go.GetComponent<BoxItem>();
            if (item == null) item = go.AddComponent<BoxItem>();
            item.ItemName = type.itemName;
            item.SourceBox = this;
            _liveItems.Add(item);

            Sprite sprite = ConfigAssetLoader.LoadSprite(type.spriteFile);
            if (sprite != null) ApplyItemSprite(go, sprite);
        }

        GameSounds.Play(itemsSpawnSound, audioSource, transform);
    }

    void ApplyItemSprite(GameObject go, Sprite sprite)
    {
        SpriteRenderer renderer = null;

        DraggableObject draggable = go.GetComponent<DraggableObject>();
        if (draggable != null && draggable.Visual != null)
            renderer = draggable.Visual.GetComponent<SpriteRenderer>();

        if (renderer == null) renderer = go.GetComponentInChildren<SpriteRenderer>();
        if (renderer != null) renderer.sprite = sprite;
    }

    public void OnItemTrashed(BoxItem item)
    {
        if (item == null) return;
        _liveItems.Remove(item);
        _trashCounts[item.ItemName] = _trashCounts.GetValueOrDefault(item.ItemName, 0) + 1;
    }

    List<string> ValidateContents()
    {
        var problems = new List<string>();
        if (_originalContents.Count == 0 && _storedCounts.Values.Sum() == 0)
        {
            problems.Add("• Коробка пуста");
            return problems;
        }

        HashSet<string> mustDiscard = new();
        if (LawManager.Instance != null)
            foreach (var n in LawManager.Instance.GetRequiredDiscards()) mustDiscard.Add(n);

        foreach (var group in _originalContents.GroupBy(c => c.itemName))
        {
            string name = group.Key;
            int trash = _trashCounts.GetValueOrDefault(name, 0);
            int inBox = _storedCounts.GetValueOrDefault(name, 0);
            int floor = 0;

            foreach (var it in _liveItems)
                if (it != null && it.ItemName == name) floor++;

            bool mustOut = mustDiscard.Contains(name);
            if (mustOut)
            {
                if (inBox > 0) problems.Add($"• '{name}' выбросить (в коробке: {inBox})");
                if (floor > 0) problems.Add($"• '{name}' выбросить (на полу: {floor})");
            }
            else
            {
                if (floor > 0) problems.Add($"• '{name}' сложить в коробку (на полу: {floor})");
                if (trash > 0) problems.Add($"• '{name}' нельзя выбрасывать (в мусорке: {trash})");
            }
        }
        return problems;
    }

    public void ShowNumber()
    {
        if (numberDisplayRoot == null) return;
        if (numberDisplayText != null) numberDisplayText.text = boxNumber;
        numberDisplayRoot.SetActive(true);
        if (_numberCoroutine != null) StopCoroutine(_numberCoroutine);
        _numberCoroutine = StartCoroutine(HideNumberAfter(numberDisplayDuration));
    }

    IEnumerator HideNumberAfter(float t)
    {
        yield return new WaitForSeconds(t);
        if (numberDisplayRoot != null) numberDisplayRoot.SetActive(false);
        _numberCoroutine = null;
    }
}