using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ShiftEndManager : MonoBehaviour
{
    [Header("UI Элементы")]
    public GameObject fadePanel;
    public GameObject resultsPanel;
    public Text textCorrect;
    public Text textIncorrect;
    public Text textMoney;
    public Button menuButton;

    [Header("Ссылки на менеджеры")]
    public ShippingBin shippingBin;
    public CurrencyManager currencyManager;

    [Header("Настройки сцены меню")]
    public string menuSceneName = "MenuScene";

    private void Start()
    {
        if (fadePanel != null) fadePanel.SetActive(false);
        if (resultsPanel != null) resultsPanel.SetActive(false);
        if (menuButton != null) menuButton.gameObject.SetActive(false);

        if (ShiftTimer.Instance != null)
            ShiftTimer.Instance.OnShiftEnd += OnShiftEnd;
    }

    private void OnDestroy()
    {
        if (ShiftTimer.Instance != null)
            ShiftTimer.Instance.OnShiftEnd -= OnShiftEnd;
    }

    private void OnShiftEnd()
    {
        StartCoroutine(EndSequence());
    }

    private IEnumerator EndSequence()
    {
        if (fadePanel != null) fadePanel.SetActive(true);

        yield return new WaitForSeconds(2f);

        if (resultsPanel != null) resultsPanel.SetActive(true);

        int correct = shippingBin != null ? shippingBin.correctBoxes : 0;
        int incorrect = shippingBin != null ? shippingBin.incorrectBoxes : 0;
        int payCorrect = shippingBin != null ? shippingBin.rewardCorrect : 100;
        int penaltyIncorrect = shippingBin != null ? shippingBin.penaltyIncorrect : 150;

        List<int> changes = shippingBin != null ? shippingBin.moneyChanges : null;
        int earnings = 0;
        if (changes != null && changes.Count > 0)
        {
            foreach (int change in changes) earnings += change;
        }
        else
        {
            earnings = (correct * payCorrect) - (incorrect * penaltyIncorrect);
        }

        int startMoney = currencyManager != null ? currencyManager.Currency - earnings : 0;
        string moneyLine = BuildMoneyLine(startMoney, changes);

        if (textCorrect != null) { textCorrect.text = $"Верно запечатано: {correct}"; textCorrect.gameObject.SetActive(false); }
        if (textIncorrect != null) { textIncorrect.text = $"Неверно запечатано: {incorrect}"; textIncorrect.gameObject.SetActive(false); }
        if (textMoney != null) { textMoney.text = moneyLine; textMoney.gameObject.SetActive(false); }

        yield return new WaitForSeconds(1f);
        if (textCorrect != null) textCorrect.gameObject.SetActive(true);

        yield return new WaitForSeconds(1f);
        if (textIncorrect != null) textIncorrect.gameObject.SetActive(true);

        yield return new WaitForSeconds(1f);
        if (textMoney != null) textMoney.gameObject.SetActive(true);

        if (currencyManager != null)
            currencyManager.Add(earnings);

        yield return new WaitForSeconds(1f);

        if (menuButton != null)
        {
            menuButton.gameObject.SetActive(true);
            menuButton.onClick.RemoveAllListeners();
            menuButton.onClick.AddListener(() => SceneManager.LoadScene(menuSceneName));
        }
    }

    static string BuildMoneyLine(int startMoney, List<int> changes)
    {
        var parts = new List<string> { startMoney.ToString() };
        int total = startMoney;

        if (changes != null)
        {
            foreach (int change in changes)
            {
                parts.Add(change >= 0 ? $"+{change}" : change.ToString());
                total += change;
            }
        }

        string line = string.Concat(parts);
        if (changes != null && changes.Count > 0) line += $" = {total}";

        return $"Деньги: {line}$";
    }
}