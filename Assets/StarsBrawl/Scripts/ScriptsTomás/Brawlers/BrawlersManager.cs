using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class BrawlersManager : MonoBehaviour
{
    [Header("Header")]
    [SerializeField] private Button goBackButton;
    [SerializeField] private TMP_Text brawlersAmountText;

    [Header("Brawlers List")]
    [SerializeField] private Transform brawlersContainer;
    [SerializeField] private GameObject brawlerCardPrefab;

    private IPortraitProvider portraitProvider;

    async void Start()
    {
        goBackButton.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));
        portraitProvider = FindAnyObjectByType<PortraitProvider>();
        await LoadBrawlers();
    }

    private async System.Threading.Tasks.Task LoadBrawlers()
    {
        string userId = SessionManager.UserID;

        // Total de brawlers desbloqueados vs total en BD
        string sqlCount = $@"
            SELECT 
                (SELECT COUNT(*) FROM user_brawlers WHERE user_id = '{userId}') AS unlocked,
                (SELECT COUNT(*) FROM brawlers) AS total";

        var countResults = await DatabaseManager.Instance.QueryAsync(sqlCount);
        if (countResults.Count > 0)
        {
            var row = countResults[0];
            brawlersAmountText.text = $"{row["unlocked"]}/{row["total"]}";
        }

        // Lista de brawlers desbloqueados
        string sqlBrawlers = $@"
            SELECT b.brawler_id, b.name, ub.trophies, ub.level
            FROM user_brawlers ub
            JOIN brawlers b ON ub.brawler_id = b.brawler_id
            WHERE ub.user_id = '{userId}'
            ORDER BY ub.trophies DESC";

        var brawlerResults = await DatabaseManager.Instance.QueryAsync(sqlBrawlers);

        foreach (var row in brawlerResults)
        {
            GameObject card = Instantiate(brawlerCardPrefab, brawlersContainer);

            int brawlerId = int.Parse(row["brawler_id"].ToString());
            string brawlerName = row["name"].ToString();
            string trophies = row["trophies"].ToString();
            string level = row["level"].ToString();

            // Imagen
            Transform brawlerImageTransform = card.transform.Find("Brawler Panel/Brawler Image");
            if (brawlerImageTransform != null)
            {
                Image portrait = brawlerImageTransform.GetComponent<Image>();
                if (portraitProvider.TryGetPortraitByID(brawlerId, out Sprite sprite))
                    portrait.sprite = sprite;
            }

            // Textos
            TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>();
            foreach (var text in texts)
            {
                if (text.gameObject.name == "Brawler Name")
                    text.text = brawlerName;
                else if (text.gameObject.name == "Trophies Amount")
                    text.text = trophies;
                else if (text.name == "Text (TMP)")
                    text.text = level;
            }

            // Navegación al hacer clic
            int capturedId = brawlerId;
            Button btn = card.GetComponentInChildren<Button>();
            if (btn != null)
            {
                btn.onClick.AddListener(() =>
                {
                    SessionManager.SelectedBrawlerID = capturedId;
                    SceneManager.LoadScene("BrawlerDetails");
                });
            }
        }
    }
}