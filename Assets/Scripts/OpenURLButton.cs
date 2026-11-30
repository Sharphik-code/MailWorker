using UnityEngine;

public class OpenURLButton : MonoBehaviour
{
    [SerializeField] private string url = "https://example.com/";
    public void OpenLink()
    {
        Application.OpenURL(url);
    }
}