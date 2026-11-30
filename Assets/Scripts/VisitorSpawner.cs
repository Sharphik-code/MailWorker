using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VisitorSpawner : MonoBehaviour
{
    [Header("Спавн")]
    public GameObject visitorPrefab;
    public Transform spawnPoint;
    public Transform targetPoint;

    [Tooltip("Интервал между попытками найти коробку на сцене")]
    public float searchRetryInterval = 1f;

    [Header("Текстуры посетителей")]
    [Tooltip("Базовый пул спрайтов. Конфиг добавляет к нему свои текстуры.")]
    public Sprite[] visitorSprites = new Sprite[0];

    [Header("Ставни")]
    public Shutter shutters;

    public Visitor CurrentVisitor { get; private set; }
    public bool IsShuttersOpen { get; private set; } = true;

    private static readonly HashSet<string> RejectedBoxNumbers = new HashSet<string>();

    private Coroutine _spawnRoutine;
    private Visitor _leavingVisitor;

    void Start()
    {
        if (shutters == null)
            Debug.LogWarning("[VisitorSpawner] Не назначен объект Shutter! Ставни не будут двигаться.");
        StartSpawnRoutine();
    }

    void OnDestroy()
    {
        if (_spawnRoutine != null) StopCoroutine(_spawnRoutine);
    }

    public void StartSpawnRoutine()
    {
        if (_spawnRoutine != null) StopCoroutine(_spawnRoutine);
        _spawnRoutine = StartCoroutine(SpawnVisitorWhenBoxExists());
    }

    IEnumerator SpawnVisitorWhenBoxExists()
    {
        while (_leavingVisitor != null)
            yield return null;
        _leavingVisitor = null;

        yield return null;

        string requestedBox = null;

        while (string.IsNullOrEmpty(requestedBox))
        {
            BoxController[] boxes = UnityEngine.Object.FindObjectsByType<BoxController>(FindObjectsSortMode.None);
            var availableBoxes = new List<BoxController>();
            foreach (BoxController box in boxes)
            {
                if (box == null || string.IsNullOrEmpty(box.boxNumber)) continue;
                if (RejectedBoxNumbers.Contains(box.boxNumber)) continue;
                availableBoxes.Add(box);
            }

            if (availableBoxes.Count > 0)
            {
                BoxController randomBox = availableBoxes[Random.Range(0, availableBoxes.Count)];
                requestedBox = randomBox.boxNumber;
            }
            else
            {
                Debug.Log("[VisitorSpawner] Нет коробок с подходящим номером. Жду появления...");
                yield return new WaitForSeconds(searchRetryInterval);
            }
        }

        NpcEntry npc = SelectNpc();
        GameObject prefab = visitorPrefab;

        if (npc != null && !string.IsNullOrWhiteSpace(npc.prefabResource))
        {
            GameObject customPrefab = ConfigAssetLoader.LoadPrefab(npc.prefabResource);
            if (customPrefab != null) prefab = customPrefab;
        }

        if (prefab == null) yield break;

        var go = Instantiate(prefab);
        CurrentVisitor = go.GetComponent<Visitor>();
        if (CurrentVisitor == null)
        {
            Debug.LogWarning($"[VisitorSpawner] У префаба '{prefab.name}' нет компонента Visitor.");
            yield break;
        }

        CurrentVisitor.Setup(spawnPoint.position, targetPoint.position, requestedBox);
        CurrentVisitor.ApplySprite(SelectVisitorSprite(npc));
    }

    private Sprite SelectVisitorSprite(NpcEntry npc)
    {
        var sprites = new List<Sprite>();
        var added = new HashSet<Sprite>();

        if (visitorSprites != null)
        {
            foreach (Sprite sprite in visitorSprites)
                if (sprite != null && added.Add(sprite)) sprites.Add(sprite);
        }

        GameConfig config = ConfigManager.Instance != null ? ConfigManager.Instance.Config : null;
        if (config != null)
        {
            if (config.VisitorTextures != null)
            {
                foreach (string path in config.VisitorTextures)
                {
                    Sprite sprite = ConfigAssetLoader.LoadSprite(path);
                    if (sprite != null && added.Add(sprite)) sprites.Add(sprite);
                }
            }

            if (npc != null)
            {
                Sprite legacySprite = ConfigAssetLoader.LoadSprite(npc.spriteFile);
                if (legacySprite != null && added.Add(legacySprite)) sprites.Add(legacySprite);
            }
        }

        if (sprites.Count == 0) return null;
        return sprites[Random.Range(0, sprites.Count)];
    }

    private NpcEntry SelectNpc()
    {
        GameConfig config = ConfigManager.Instance != null ? ConfigManager.Instance.Config : null;
        if (config == null || config.NPCs == null || config.NPCs.Length == 0) return null;

        var candidates = new List<NpcEntry>();
        foreach (NpcEntry entry in config.NPCs)
            if (entry != null && !string.IsNullOrWhiteSpace(entry.id))
                candidates.Add(entry);

        if (candidates.Count == 0) return null;
        return candidates[Random.Range(0, candidates.Count)];
    }

    public void CloseAndLeave()
    {
        IsShuttersOpen = false;

        if (CurrentVisitor != null)
        {
            string rejectedBox = CurrentVisitor.RequestedBoxNumber;
            if (!string.IsNullOrEmpty(rejectedBox))
                RejectedBoxNumbers.Add(rejectedBox);

            CurrentVisitor.Leave();
            CurrentVisitor = null;
        }

        if (shutters != null)
        {
            shutters.Close(null);
        }
    }

    public void Leave()
    {
        if (CurrentVisitor != null)
        {
            CurrentVisitor.Leave();
            CurrentVisitor = null;
        }
    }

    public void LeaveAndSpawnNext()
    {
        _leavingVisitor = CurrentVisitor;
        Leave();
        StartSpawnRoutine();
    }

    public void TakePackageAndSpawnNext(string reason)
    {
        _leavingVisitor = CurrentVisitor;

        if (CurrentVisitor != null)
            CurrentVisitor.TakePackageAndLeave(reason);

        CurrentVisitor = null;
        StartSpawnRoutine();
    }

    public void OpenAndSpawn()
    {
        IsShuttersOpen = true;

        if (shutters != null)
        {
            shutters.Open(null);
        }

        
        StartSpawnRoutine();
    }
}
