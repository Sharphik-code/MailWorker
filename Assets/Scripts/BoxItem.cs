using UnityEngine;

[System.Serializable]
public class BoxItemType
{
    [Tooltip("Имя предмета — с этим именем сверяются законы")]
    public string itemName = "Item";
    [Tooltip("Префаб предмета (с DraggableObject, Rigidbody, коллайдером)")]
    public GameObject prefab;

    [System.NonSerialized] public string spriteFile;
}

public class BoxItem : MonoBehaviour
{
    [Tooltip("Заполняется автоматически при спавне из коробки")]
    public string ItemName;
    public BoxController SourceBox;
}