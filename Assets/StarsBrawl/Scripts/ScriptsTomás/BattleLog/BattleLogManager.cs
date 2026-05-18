using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class BattleLogManager : MonoBehaviour
{
    [Header("Header")]
    [SerializeField] private Button goBackButton;

    [Header("Matches List")]
    [SerializeField] private Transform matchesContainer;
    [SerializeField] private GameObject matchCardPrefab;

    async void Start()
    {
        goBackButton.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));
        await LoadBattleLog();
    }

    private async System.Threading.Tasks.Task LoadBattleLog()
    {
        string userId = SessionManager.UserID;

        string sql = $@"
            SELECT m.match_id, mt.name AS match_type, mt.modality,
                   mu.result, DATEDIFF(CURDATE(), m.date) AS days_ago
            FROM match_user mu
            JOIN matches m ON mu.match_id = m.match_id
            JOIN match_types mt ON m.match_type_id = mt.match_type_id
            WHERE mu.user_id = '{userId}'
            ORDER BY m.date DESC
            LIMIT 20";

        var results = await DatabaseManager.Instance.QueryAsync(sql);

        foreach (Transform child in matchesContainer)
            Destroy(child.gameObject);

        foreach (var row in results)
        {
            GameObject card = Instantiate(matchCardPrefab, matchesContainer);

            int matchId = int.Parse(row["match_id"].ToString());
            string matchType = row["match_type"].ToString();
            string modality = row["modality"].ToString();
            string result = row["result"].ToString();
            string daysAgo = row["days_ago"].ToString();

            TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>();
            foreach (var text in texts)
            {
                switch (text.gameObject.name.Trim())
                {
                    case "Match Time Ago Text":
                        text.text = daysAgo == "0" ? "Hoy" : $"Hace {daysAgo} días";
                        break;
                    case "Match Type Text":
                        text.text = matchType;
                        break;
                    case "Match Result Text":
                        text.text = result;
                        break;
                    case "Match Modality Text":
                        text.text = modality;
                        break;
                }
            }

            int capturedMatchId = matchId;
            Button btn = card.GetComponentInChildren<Button>();
            if (btn != null)
            {
                btn.onClick.AddListener(() =>
                {
                    SessionManager.SelectedMatchID = capturedMatchId;
                    SceneManager.LoadScene("MatchDetails");
                });
            }
        }
    }
}