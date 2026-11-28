using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class ConfigManager : MonoBehaviour
{
    public static ConfigManager Instance { get; private set; }
    public GameConfig Config { get; private set; }

    private string _configPath;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _configPath = Path.Combine(Application.persistentDataPath, "GameConfig.json");
        LoadConfig();
        ConfigAssetLoader.EnsureAssetsDirectory();
        ConfigGuideInstaller.EnsureGuideFile();
    }

    private void LoadConfig()
    {
        if (File.Exists(_configPath))
        {
            try
            {
                string json = File.ReadAllText(_configPath);
                Config = JsonUtility.FromJson<GameConfig>(json);

                if (Config == null) throw new System.Exception("JSON пустой или неверного формата.");

                NormalizeConfig();
                Debug.Log($"[ConfigManager] Конфиг успешно загружен из: {_configPath}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ConfigManager] Ошибка чтения конфига: {e.Message}. Создаю новый.");
                CreateDefaultConfig();
            }
        }
        else
        {
            CreateDefaultConfig();
        }
    }

    private void NormalizeConfig()
    {
        if (Config.Orbit == null) Config.Orbit = new OrbitConfig();
        if (Config.Tools == null) Config.Tools = new ToolConfig();
        if (Config.Box == null) Config.Box = new BoxConfig();
        if (Config.Shift == null) Config.Shift = new ShiftConfig();
        if (Config.Shipping == null) Config.Shipping = new ShippingConfig();
        if (Config.Items == null) Config.Items = new ItemEntry[0];
        if (Config.NPCs == null) Config.NPCs = new NpcEntry[0];
        if (Config.Laws == null) Config.Laws = new LawEntry[0];

        foreach (var law in Config.Laws)
            if (law != null && law.itemsToDiscard == null)
                law.itemsToDiscard = new string[0];
    }

    private void CreateDefaultConfig()
    {
        Config = new GameConfig();
        NormalizeConfig();
        SaveConfig();
        Debug.Log($"[ConfigManager] Создан новый конфиг по пути: {_configPath}");
    }

    public void SaveConfig()
    {
        try
        {
            string json = JsonUtility.ToJson(Config, true); 
            File.WriteAllText(_configPath, json);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ConfigManager] Ошибка сохранения конфига: {e.Message}");
        }
    }
}

public static class ConfigAssetLoader
{
    private const string AssetsFolderName = "ConfigAssets";
    private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

    public static string AssetsRoot => Path.Combine(Application.persistentDataPath, AssetsFolderName);

    public static void EnsureAssetsDirectory()
    {
        try
        {
            Directory.CreateDirectory(AssetsRoot);
        }
        catch (Exception e)
        {
            Debug.LogError($"[ConfigAssetLoader] Не удалось создать папку '{AssetsRoot}': {e.Message}");
        }
    }

    public static GameObject LoadPrefab(string resourcePath)
    {
        if (string.IsNullOrWhiteSpace(resourcePath)) return null;

        GameObject prefab = Resources.Load<GameObject>(resourcePath);
        if (prefab == null)
            Debug.LogWarning($"[ConfigAssetLoader] Префаб Resources/'{resourcePath}' не найден.");
        return prefab;
    }

    public static Sprite LoadSprite(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return null;
        if (SpriteCache.TryGetValue(relativePath, out Sprite cached)) return cached;

        string path = ResolveAssetPath(relativePath);
        if (path == null) return null;

        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(bytes))
            {
                Debug.LogError($"[ConfigAssetLoader] Не удалось прочитать изображение: {path}");
                UnityEngine.Object.Destroy(texture);
                return null;
            }

            texture.name = Path.GetFileNameWithoutExtension(path);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = texture.name;
            SpriteCache[relativePath] = sprite;
            return sprite;
        }
        catch (Exception e)
        {
            Debug.LogError($"[ConfigAssetLoader] Ошибка загрузки '{path}': {e.Message}");
            return null;
        }
    }

    private static string ResolveAssetPath(string relativePath)
    {
        string root = Path.GetFullPath(AssetsRoot);
        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        }
        catch (Exception e)
        {
            Debug.LogError($"[ConfigAssetLoader] Некорректный путь '{relativePath}': {e.Message}");
            return null;
        }

        string rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? root
            : root + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError($"[ConfigAssetLoader] Путь '{relativePath}' выходит за пределы папки конфига.");
            return null;
        }

        if (!File.Exists(fullPath))
        {
            Debug.LogWarning($"[ConfigAssetLoader] Файл не найден: {fullPath}");
            return null;
        }

        return fullPath;
    }
}

public static class ConfigGuideInstaller
{
    private const string GuideFileName = "Гайд_по_конфигу.txt";
    private const string GuideResourceName = "ConfigGuide";

    public static void EnsureGuideFile()
    {
        string path = Path.Combine(Application.persistentDataPath, GuideFileName);
        if (File.Exists(path) && new FileInfo(path).Length > 0) return;

        TextAsset guide = Resources.Load<TextAsset>(GuideResourceName);
        if (guide == null)
        {
            Debug.LogWarning($"[ConfigGuideInstaller] Не найден ресурс '{GuideResourceName}'.");
            return;
        }

        try
        {
            File.WriteAllText(path, guide.text);
            Debug.Log($"[ConfigGuideInstaller] Гайд создан по пути: {path}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[ConfigGuideInstaller] Не удалось создать гайд: {e.Message}");
        }
    }
}
