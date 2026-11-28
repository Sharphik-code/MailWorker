using UnityEngine;

[System.Serializable]
public class GameConfig
{
    public OrbitConfig Orbit = new OrbitConfig();
    public ToolConfig Tools = new ToolConfig();
    public BoxConfig Box = new BoxConfig();
    public ShiftConfig Shift = new ShiftConfig();
    public ShippingConfig Shipping = new ShippingConfig();
    public ItemEntry[] Items = new ItemEntry[0];
    public NpcEntry[] NPCs = new NpcEntry[0];
    public LawEntry[] Laws = new LawEntry[0];
}

[System.Serializable]
public class OrbitConfig
{
    public float edgeZone = 0.2f;
    public float maxRotationSpeed = 400f;
    public float speedSmooth = 20f;
    public float snapSmooth = 20f;
    public float alignedTolerance = 5f;
    public int maxRotationsLeft = 1;
    public int maxRotationsRight = 2;
    public float rotationCooldown = 0.6f;
}

[System.Serializable]
public class ToolConfig
{
    public float cutDuration = 0.5f;
    public float moveThresholdPx = 0.5f;
    public float topPortion = 0.6f;
}

[System.Serializable]
public class BoxConfig
{
    public int minItems = 1;
    public int maxItems = 3;
    public float liftThreshold = 0.5f;
    public float requiredLiftTime = 4f;
}

[System.Serializable]
public class ShiftConfig
{
    public float shiftDurationRealMinutes = 10f;
    public int startHour = 8;
    public int endHour = 18;
}

[System.Serializable]
public class ShippingConfig
{
    public float shipTime = 5f;
    public int rewardCorrect = 100;
    public int penaltyIncorrect = 150;
}

[System.Serializable]
public class ItemEntry
{
    public string id = "NewItem";
    public string displayName = "";
    public string prefabResource = "";
    public string spriteFile = "";
}

[System.Serializable]
public class NpcEntry
{
    public string id = "Visitor";
    public string prefabResource = "";
    public string spriteFile = "";
}

[System.Serializable]
public class LawEntry
{
    public string title = "Закон";
    [TextArea(1, 4)] public string description = "";
    public string[] itemsToDiscard = new string[0];
}