using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class LoginManager : MonoBehaviour
{
    [SerializeField] private TMP_InputField idInputField;
    [SerializeField] private Button confirmButton;

    void Start()
    {
        confirmButton.onClick.AddListener(OnConfirmClicked);
    }

    private async void OnConfirmClicked()
    {
        string nickname = idInputField.text.Trim();

        if (string.IsNullOrEmpty(nickname))
            return;

        string sql = $"SELECT user_id FROM users WHERE nickname = '{nickname}'";
        var results = await DatabaseManager.Instance.QueryAsync(sql);

        if (results.Count > 0)
        {
            SessionManager.UserID = results[0]["user_id"].ToString();
            SceneManager.LoadScene("MainMenu");
        }
        else
        {
            Debug.LogWarning("Usuario no encontrado: " + nickname);
        }
    }
}