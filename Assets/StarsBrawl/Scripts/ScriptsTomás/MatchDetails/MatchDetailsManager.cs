using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MatchDetailsManager : MonoBehaviour
{
    [Header("Header")]
    [SerializeField] private TMP_Text resultText;

    [Header("Containers")]
    [SerializeField] private Transform winnersContainer;
    [SerializeField] private Transform losersContainer;
    [SerializeField] private GameObject playerCardPrefab;

    [Header("Footer")]
    [SerializeField] private Button goBackButton;

    private IPortraitProvider portraitProvider;

    async void Start()
    {
        goBackButton.onClick.AddListener(() => SceneManager.LoadScene("BattleLog"));
        portraitProvider = FindAnyObjectByType<PortraitProvider>();
        await LoadMatchDetails();
    }

    private async System.Threading.Tasks.Task LoadMatchDetails()
    {
        int matchId = SessionManager.SelectedMatchID;
        string userId = SessionManager.UserID;

        // Resultado del usuario actual
        string sqlResult = $@"
            SELECT result FROM match_user
            WHERE match_id = {matchId} AND user_id = '{userId}'";

        var resultData = await DatabaseManager.Instance.QueryAsync(sqlResult);
        if (resultData.Count > 0)
            resultText.text = resultData[0]["result"].ToString();

        // Ganadores
        string sqlWinners = $@"
            SELECT u.user_id, u.nickname, b.brawler_id, ub.trophies, ub.level
            FROM match_user mu
            JOIN users u ON mu.user_id = u.user_id
            JOIN brawlers b ON mu.brawler_id = b.brawler_id
            JOIN user_brawlers ub ON mu.user_id = ub.user_id 
                AND mu.brawler_id = ub.brawler_id
            WHERE mu.match_id = {matchId} AND mu.result = 'Victoria'";

        var winners = await DatabaseManager.Instance.QueryAsync(sqlWinners);
        PopulateContainer(winnersContainer, winners);

        // Perdedores
        string sqlLosers = $@"
            SELECT u.user_id, u.nickname, b.brawler_id, ub.trophies, ub.level
            FROM match_user mu
            JOIN users u ON mu.user_id = u.user_id
            JOIN brawlers b ON mu.brawler_id = b.brawler_id
            JOIN user_brawlers ub ON mu.user_id = ub.user_id 
                AND mu.brawler_id = ub.brawler_id
            WHERE mu.match_id = {matchId} AND mu.result = 'Derrota'";

        var losers = await DatabaseManager.Instance.QueryAsync(sqlLosers);
        PopulateContainer(losersContainer, losers);
    }

    private void PopulateContainer(Transform container, System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>> players)
    {
        foreach (Transform child in container)
            Destroy(child.gameObject);

        foreach (var row in players)
        {
            GameObject card = Instantiate(playerCardPrefab, container);

            int brawlerId = int.Parse(row["brawler_id"].ToString());
            string nickname = row["nickname"].ToString();
            string trophies = row["trophies"].ToString();
            string level = row["level"].ToString();
            string playerId = row["user_id"].ToString();

            // Portrait
            Transform brawlerImage = card.transform.Find("Brawler Panel/Brawler Image");
            if (brawlerImage != null)
            {
                Image portrait = brawlerImage.GetComponent<Image>();
                if (portraitProvider.TryGetPortraitByID(brawlerId, out Sprite sprite))
                    portrait.sprite = sprite;
            }

            // Textos
            TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>();
            foreach (var text in texts)
            {
                switch (text.gameObject.name.Trim())
                {
                    case "User Nickname Text":
                        text.text = nickname;
                        break;
                    case "Brawler Trophies Amount":
                        text.text = trophies;
                        break;
                    case "Brawler Level Text":
                        text.text = level;
                        break;
                }
            }

            // Navegación al hacer clic
            string capturedId = playerId;
            Button btn = card.GetComponentInChildren<Button>();
            if (btn != null)
            {
                btn.onClick.AddListener(() =>
                {
                    SessionManager.UserID = capturedId;
                    SceneManager.LoadScene("UserDetails");
                });
            }
        }
    }
}