using System.Collections;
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

        int earnings = (correct * payCorrect) - (incorrect * penaltyIncorrect);

        if (textCorrect != null) { textCorrect.text = $"Верно запечатано: {correct}"; textCorrect.gameObject.SetActive(false); }
        if (textIncorrect != null) { textIncorrect.text = $"Неверно запечатано: {incorrect}"; textIncorrect.gameObject.SetActive(false); }
        if (textMoney != null) { textMoney.text = $"Зарплата: {earnings}$"; textMoney.gameObject.SetActive(false); }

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
}