using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenuManager : MonoBehaviour
{
    [Header("Player Data")]
    [SerializeField] private TMP_Text nicknameText;
    [SerializeField] private TMP_Text trophiesAmountText;

    [Header("Resources")]
    [SerializeField] private TMP_Text gemsAmountText;
    [SerializeField] private TMP_Text coinsAmountText;
    [SerializeField] private TMP_Text blingsAmountText;

    [Header("Last Played Brawler")]
    [SerializeField] private TMP_Text lastBrawlerTrophiesText;
    [SerializeField] private TMP_Text lastBrawlerPowerText;

    [Header("Navigation")]
    [SerializeField] private Button nicknameButton;
    [SerializeField] private Button lastBrawlerButton;
    [SerializeField] private Button brawlersButton;
    [SerializeField] private Button battleLogButton;

    async void Start()
    {
        SetupNavigation();
        await LoadUserData();
    }

    private void SetupNavigation()
    {
        nicknameButton.onClick.AddListener(() => SceneManager.LoadScene("UserDetails"));
        lastBrawlerButton.onClick.AddListener(async () =>
        {
            string sql = $@"
                SELECT mu.brawler_id
                FROM match_user mu
                JOIN matches m ON mu.match_id = m.match_id
                WHERE mu.user_id = '{SessionManager.UserID}'
                ORDER BY m.date DESC
                LIMIT 1";

            var results = await DatabaseManager.Instance.QueryAsync(sql);
            if (results.Count > 0)
            {
                SessionManager.SelectedBrawlerID = int.Parse(results[0]["brawler_id"].ToString());
                SceneManager.LoadScene("BrawlerDetails");
            }
        });
        brawlersButton.onClick.AddListener(() => SceneManager.LoadScene("Brawlers"));
        battleLogButton.onClick.AddListener(() => SceneManager.LoadScene("BattleLog"));
    }

    private async System.Threading.Tasks.Task LoadUserData()
    {
        string userId = SessionManager.UserID;

        // Nickname, trofeos totales, coins, gems, bling
        string sqlUser = $@"
            SELECT u.nickname, u.coins, u.gems, u.bling,
                   SUM(ub.trophies) AS total_trophies
            FROM users u
            JOIN user_brawlers ub ON u.user_id = ub.user_id
            WHERE u.user_id = '{userId}'
            GROUP BY u.user_id";

        var userResults = await DatabaseManager.Instance.QueryAsync(sqlUser);
        if (userResults.Count > 0)
        {
            var row = userResults[0];
            nicknameText.text = row["nickname"].ToString();
            trophiesAmountText.text = row["total_trophies"].ToString();
            gemsAmountText.text = row["gems"].ToString();
            coinsAmountText.text = row["coins"].ToString();
            blingsAmountText.text = row["bling"].ToString();
        }

        // Último brawler usado
        string sqlLastBrawler = $@"
            SELECT ub.trophies, ub.level
            FROM match_user mu
            JOIN matches m ON mu.match_id = m.match_id
            JOIN user_brawlers ub ON mu.user_id = ub.user_id 
                AND mu.brawler_id = ub.brawler_id
            WHERE mu.user_id = '{userId}'
            ORDER BY m.date DESC
            LIMIT 1";

        var brawlerResults = await DatabaseManager.Instance.QueryAsync(sqlLastBrawler);
        if (brawlerResults.Count > 0)
        {
            var row = brawlerResults[0];
            lastBrawlerTrophiesText.text = row["trophies"].ToString();
            lastBrawlerPowerText.text = row["level"].ToString();
        }
    }
}