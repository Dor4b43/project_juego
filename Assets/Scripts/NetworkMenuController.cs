using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class NetworkMenuController : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject clientPanel;

    [Header("Client Panel")]
    public InputField ipInputField;

    [Header("Config")]
    public string gameSceneName = "New Scene"; // Nombre de la escena principal en este proyecto

    public const string PREFS_IP_KEY = "NetworkIP";
    public const string PREFS_MODE_KEY = "NetworkMode";

    void Start()
    {
        if (mainPanel != null)   mainPanel.SetActive(true);
        if (clientPanel != null) clientPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
    }

    public void OnHostPressed()
    {
        PlayerPrefs.SetString(PREFS_MODE_KEY, "host");
        PlayerPrefs.SetString(PREFS_IP_KEY, "localhost");
        PlayerPrefs.Save();

        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnJoinPressed()
    {
        if (mainPanel != null)   mainPanel.SetActive(false);
        if (clientPanel != null) clientPanel.SetActive(true);

        if (ipInputField != null)
        {
            ipInputField.text = PlayerPrefs.GetString(PREFS_IP_KEY, "127.0.0.1");
        }
    }

    public void OnConfirmJoinPressed()
    {
        string ip = (ipInputField != null && !string.IsNullOrEmpty(ipInputField.text))
                    ? ipInputField.text.Trim()
                    : "127.0.0.1";

        PlayerPrefs.SetString(PREFS_MODE_KEY, "client");
        PlayerPrefs.SetString(PREFS_IP_KEY, ip);
        PlayerPrefs.Save();

        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnBackPressed()
    {
        if (mainPanel != null)   mainPanel.SetActive(true);
        if (clientPanel != null) clientPanel.SetActive(false);
    }

    public void OnQuitPressed()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
