using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    [Tooltip("Имя сцены, которую загружаем (должна быть в Build Settings)")]
    public string sceneName = "GameScene";

    public void LoadGameScene() => SceneManager.LoadScene(sceneName);
}