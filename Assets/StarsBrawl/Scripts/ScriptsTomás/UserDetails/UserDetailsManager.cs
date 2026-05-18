using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class UserDetailsManager : MonoBehaviour
{
    [Header("Header")]
    [SerializeField] private Button goBackButton;

    [Header("Player Data")]
    [SerializeField] private TMP_Text tagText;
    [SerializeField] private TMP_Text nicknameText;

    [Header("Rank")]
    [SerializeField] private Image rankIcon;
    [SerializeField] private TMP_Text rankNameText;

    [Header("Trophies")]
    [SerializeField] private TMP_Text trophiesAmountText;

    [Header("Wins")]
    [SerializeField] private TMP_Text showdownAmountText;
    [SerializeField] private TMP_Text threeVsThreeAmountText;
    [SerializeField] private TMP_Text streakAmountText;

    [Header("Brawler Stats")]
    [SerializeField] private Image mostPlayedBrawlerIcon;
    [SerializeField] private TMP_Text mostPlayedBrawlerNameText;
    [SerializeField] private Image bestBrawlerIcon;
    [SerializeField] private TMP_Text bestBrawlerNameText;
    [SerializeField] private Image mostPlayedModeIcon;
    [SerializeField] private TMP_Text mostPlayedModeNameText;

    private IRankIconProvider rankIconProvider;
    private IPortraitProvider portraitProvider;

    async void Start()
    {
        goBackButton.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));

        rankIconProvider = FindAnyObjectByType<RankIconProvider>();
        portraitProvider = FindAnyObjectByType<PortraitProvider>();

        await LoadUserDetails();
    }

    private async System.Threading.Tasks.Task LoadUserDetails()
    {
    
        string userId = SessionManager.UserID;
        Debug.Log("UserID recibido: " + userId);

        // Tag, nickname, trofeos totales y rank
        string sqlUser = $@"
            SELECT u.user_id, u.nickname, SUM(ub.trophies) AS total_trophies,
                r.rank_id, r.name AS rank_name
            FROM users u
            JOIN user_brawlers ub ON u.user_id = ub.user_id
            JOIN ranks r ON (
                SELECT SUM(trophies) FROM user_brawlers WHERE user_id = '{userId}'
            ) BETWEEN r.min_trophies AND r.max_trophies
            WHERE u.user_id = '{userId}'
            GROUP BY u.user_id, r.rank_id, r.name";

        var userResults = await DatabaseManager.Instance.QueryAsync(sqlUser);
        if (userResults.Count > 0)
        {
            var row = userResults[0];
            tagText.text = row["user_id"].ToString();
            nicknameText.text = row["nickname"].ToString();
            trophiesAmountText.text = row["total_trophies"].ToString();
            rankNameText.text = row["rank_name"].ToString();

            int rankId = int.Parse(row["rank_id"].ToString());
            if (rankIconProvider.TryGetRankIconByID(rankId, out Sprite sprite))
                rankIcon.sprite = sprite;
        }

        // Victorias en supervivencia
        string sqlShowdown = $@"
            SELECT COUNT(*) AS wins
            FROM match_user mu
            JOIN matches m ON mu.match_id = m.match_id
            JOIN match_types mt ON m.match_type_id = mt.match_type_id
            WHERE mu.user_id = '{userId}'
              AND mu.result = 'Victoria'
              AND mt.modality = 'Arena de supervivencia'";

        var showdownResults = await DatabaseManager.Instance.QueryAsync(sqlShowdown);
        if (showdownResults.Count > 0)
            showdownAmountText.text = showdownResults[0]["wins"].ToString();

        // Victorias 3 contra 3
        string sql3v3 = $@"
            SELECT COUNT(*) AS wins
            FROM match_user mu
            JOIN matches m ON mu.match_id = m.match_id
            JOIN match_types mt ON m.match_type_id = mt.match_type_id
            WHERE mu.user_id = '{userId}'
              AND mu.result = 'Victoria'
              AND mt.modality = '3 contra 3'";

        var threeVsThreeResults = await DatabaseManager.Instance.QueryAsync(sql3v3);
        if (threeVsThreeResults.Count > 0)
            threeVsThreeAmountText.text = threeVsThreeResults[0]["wins"].ToString();

        // Racha actual de victorias
        string sqlStreak = $@"
            SELECT result
            FROM match_user mu
            JOIN matches m ON mu.match_id = m.match_id
            WHERE mu.user_id = '{userId}'
            ORDER BY m.date DESC";

        var streakResults = await DatabaseManager.Instance.QueryAsync(sqlStreak);
        int streak = 0;
        foreach (var row in streakResults)
        {
            if (row["result"].ToString() == "Victoria")
                streak++;
            else
                break;
        }
        streakAmountText.text = streak.ToString();

        // Brawler más jugado
        string sqlMostPlayed = $@"
            SELECT b.brawler_id, b.name, COUNT(*) AS matches
            FROM match_user mu
            JOIN brawlers b ON mu.brawler_id = b.brawler_id
            WHERE mu.user_id = '{userId}'
            GROUP BY mu.brawler_id
            ORDER BY matches DESC
            LIMIT 1";

        var mostPlayedResults = await DatabaseManager.Instance.QueryAsync(sqlMostPlayed);
        if (mostPlayedResults.Count > 0)
        {
            var row = mostPlayedResults[0];
            mostPlayedBrawlerNameText.text = row["name"].ToString();
            int brawlerId = int.Parse(row["brawler_id"].ToString());
            if (portraitProvider.TryGetPortraitByID(brawlerId, out Sprite sprite))
                mostPlayedBrawlerIcon.sprite = sprite;
        }

        // Brawler con mayor índice de victorias
        string sqlBestBrawler = $@"
            SELECT b.brawler_id, b.name,
                   SUM(CASE WHEN mu.result = 'Victoria' THEN 1 ELSE 0 END) / COUNT(*) AS win_rate
            FROM match_user mu
            JOIN brawlers b ON mu.brawler_id = b.brawler_id
            WHERE mu.user_id = '{userId}'
            GROUP BY mu.brawler_id
            ORDER BY win_rate DESC
            LIMIT 1";

        var bestBrawlerResults = await DatabaseManager.Instance.QueryAsync(sqlBestBrawler);
        if (bestBrawlerResults.Count > 0)
        {
            var row = bestBrawlerResults[0];
            bestBrawlerNameText.text = row["name"].ToString();
            int brawlerId = int.Parse(row["brawler_id"].ToString());
            if (portraitProvider.TryGetPortraitByID(brawlerId, out Sprite sprite))
                bestBrawlerIcon.sprite = sprite;
        }

        // Modo más jugado
        string sqlMostPlayedMode = $@"
            SELECT mt.name, COUNT(*) AS total
            FROM match_user mu
            JOIN matches m ON mu.match_id = m.match_id
            JOIN match_types mt ON m.match_type_id = mt.match_type_id
            WHERE mu.user_id = '{userId}'
            GROUP BY m.match_type_id
            ORDER BY total DESC
            LIMIT 1";

        var modeResults = await DatabaseManager.Instance.QueryAsync(sqlMostPlayedMode);
        if (modeResults.Count > 0)
            mostPlayedModeNameText.text = modeResults[0]["name"].ToString();
    }
}