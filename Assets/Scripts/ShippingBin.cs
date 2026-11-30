using System.Collections.Generic;
using UnityEngine;

public class ShippingBin : MonoBehaviour
{
    [Header("Ссылки")]
    public VisitorSpawner visitorSpawner;

    [Header("Настройки (переопределяются конфигом)")]
    public float shipTime = 5f;
    public int rewardCorrect = 100;
    public int penaltyIncorrect = 150;

    [Header("Статистика")]
    public int correctBoxes = 0;
    public int incorrectBoxes = 0;

    public List<int> moneyChanges = new();

    private BoxController _boxInZone;
    private float _timer = 0f;

    void Awake()
    {
        moneyChanges.Clear();

        if (ConfigManager.Instance != null)
        {
            var cfg = ConfigManager.Instance.Config.Shipping;
            shipTime = cfg.shipTime;
            rewardCorrect = cfg.rewardCorrect;
            penaltyIncorrect = cfg.penaltyIncorrect;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        var box = other.GetComponentInParent<BoxController>();
        if (box != null) _boxInZone = box;
    }

    private void OnTriggerExit(Collider other)
    {
        var box = other.GetComponentInParent<BoxController>();
        if (box != null && box == _boxInZone) _boxInZone = null;
    }

    private void Update()
    {
        if (_boxInZone != null && _boxInZone.State == BoxState.Sealed &&
            visitorSpawner.IsShuttersOpen &&
            visitorSpawner.CurrentVisitor != null)
        {
            _timer += Time.deltaTime;
            if (_timer >= shipTime)
            {
                bool isRightBox = (_boxInZone.boxNumber == visitorSpawner.CurrentVisitor.RequestedBoxNumber);
                bool isValid = _boxInZone.IsValidContents;

                if (isRightBox && isValid)
                {
                    correctBoxes++;
                    moneyChanges.Add(rewardCorrect);
                    Debug.Log("Успех: Верная посылка отправлена.");
                    Destroy(_boxInZone.gameObject);
                    _boxInZone = null;
                    _timer = 0f;
                    visitorSpawner.LeaveAndSpawnNext();
                }
                else
                {
                    incorrectBoxes++;
                    moneyChanges.Add(-penaltyIncorrect);
                    Debug.Log("Ошибка: посетитель забрал неверную посылку.");
                    Destroy(_boxInZone.gameObject);
                    _boxInZone = null;
                    _timer = 0f;
                    visitorSpawner.TakePackageAndSpawnNext("Что-то здесь не так...");
                }
            }
        }
        else
        {
            _timer = 0f;
        }
    }

    public void ToggleShutters()
    {
        if (visitorSpawner.IsShuttersOpen)
        {
            if (_boxInZone != null && visitorSpawner.CurrentVisitor != null)
            {
                bool isRightBox = (_boxInZone.boxNumber == visitorSpawner.CurrentVisitor.RequestedBoxNumber);
                bool isValid = _boxInZone.IsValidContents;

                if (isRightBox && isValid)
                {
                    incorrectBoxes++;
                    moneyChanges.Add(-penaltyIncorrect);
                    Debug.Log("Штраф: Выброшена хорошая посылка!");
                }
                else
                {
                    correctBoxes++;
                    moneyChanges.Add(rewardCorrect);
                    Debug.Log("Успех: Выброшена плохая/чужая посылка.");
                }

                Destroy(_boxInZone.gameObject);
                _boxInZone = null;
            }
            visitorSpawner.CloseAndLeave();
        }
        else
        {
            visitorSpawner.OpenAndSpawn();
        }
    }
}