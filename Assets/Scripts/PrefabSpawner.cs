using System;
using UnityEngine;

public class PrefabSpawner : MonoBehaviour
{
    [Serializable]
    public class SpawnEntry
    {
        [Tooltip("Префаб, который нужно заспавнить")]
        public GameObject prefab;

        [Tooltip("Точка, где он появится (позиция + поворот)")]
        public Transform spawnPoint;

        [Tooltip("Родитель для заспавненного объекта. Пусто = без родителя.")]
        public Transform parent;
    }

    [Header("Что и куда спавнить")]
    [Tooltip("Каждая запись — свой префаб на своей точке. Порядок любой.")]
    public SpawnEntry[] entries;

    [Header("Старт")]
    public bool spawnOnStart = true;

    void Start()
    {
        if (spawnOnStart) SpawnAll();
    }

    public void SpawnAll()
    {
        if (entries == null) return;

        foreach (var e in entries)
        {
            if (e == null || e.prefab == null) continue;
            if (e.spawnPoint == null)
            {
                Debug.LogWarning($"[PrefabSpawner '{name}'] у префаба '{e.prefab.name}' не задана точка спавна — пропуск.", this);
                continue;
            }

            Instantiate(e.prefab, e.spawnPoint.position, e.spawnPoint.rotation, e.parent);
        }
    }
}