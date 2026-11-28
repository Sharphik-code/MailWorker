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

    [Header("Ставни")]
    public Shutter shutters;

    public Visitor CurrentVisitor { get; private set; }
    public bool IsShuttersOpen { get; private set; } = true;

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
            if (boxes.Length > 0)
            {
                BoxController randomBox = boxes[Random.Range(0, boxes.Length)];
                requestedBox = randomBox.boxNumber;
            }
            else
            {
                Debug.Log("[VisitorSpawner] На сцене нет коробок. Жду появления...");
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
        CurrentVisitor.ApplySprite(npc == null ? null : ConfigAssetLoader.LoadSprite(npc.spriteFile));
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
