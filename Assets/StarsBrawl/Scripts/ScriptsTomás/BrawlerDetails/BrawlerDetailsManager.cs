using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class BrawlerDetailsManager : MonoBehaviour
{
    [Header("Header")]
    [SerializeField] private Button goBackButton;

    [Header("Brawler Info")]
    [SerializeField] private TMP_Text brawlerNameText;
    [SerializeField] private TMP_Text brawlerClaseText;
    [SerializeField] private TMP_Text brawlerRarityText;

    [Header("Trophies")]
    [SerializeField] private TMP_Text trophiesAmountText;

    [Header("Description")]
    [SerializeField] private TMP_Text brawlerDescriptionText;
    [SerializeField] private TMP_Text brawlerAttributeText;

    [Header("Stats")]
    [SerializeField] private TMP_Text powerText;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text attackText;
    [SerializeField] private TMP_Text superText;

    async void Start()
    {
        goBackButton.onClick.AddListener(() => SceneManager.LoadScene("Brawlers"));
        await LoadBrawlerDetails();
    }

    private async System.Threading.Tasks.Task LoadBrawlerDetails()
    {
        string userId = SessionManager.UserID;
        int brawlerId = SessionManager.SelectedBrawlerID;

        string sql = $@"
            SELECT b.name, c.name AS class_name, r.name AS rarity_name,
                   ub.trophies, ub.level, b.description, b.health,
                   a.damage, a.projectiles_per_attack, s.name AS super_name,
                   t.description AS trait_description
            FROM brawlers b
            JOIN classes c ON b.class_id = c.class_id
            JOIN rarities r ON b.rarity_id = r.rarity_id
            JOIN attacks a ON b.attack_id = a.attack_id
            JOIN supers s ON b.super_id = s.super_id
            LEFT JOIN traits t ON b.trait_id = t.trait_id
            JOIN user_brawlers ub ON b.brawler_id = ub.brawler_id 
                AND ub.user_id = '{userId}'
            WHERE b.brawler_id = {brawlerId}";

        var results = await DatabaseManager.Instance.QueryAsync(sql);
        if (results.Count > 0)
        {
            var row = results[0];

            int level = int.Parse(row["level"].ToString());
            float multiplier = Mathf.Pow(1.1f, level - 1);

            int baseHealth = int.Parse(row["health"].ToString());
            int baseDamage = int.Parse(row["damage"].ToString());
            int scaledHealth = Mathf.RoundToInt(baseHealth * multiplier);
            int scaledDamage = Mathf.RoundToInt(baseDamage * multiplier);
            int projectiles = int.Parse(row["projectiles_per_attack"].ToString());

            brawlerNameText.text = row["name"].ToString();
            brawlerClaseText.text = row["class_name"].ToString();
            brawlerRarityText.text = row["rarity_name"].ToString();
            trophiesAmountText.text = row["trophies"].ToString();
            brawlerDescriptionText.text = row["description"].ToString();
            powerText.text = level.ToString();
            healthText.text = scaledHealth.ToString();
            superText.text = row["super_name"].ToString();

            if (projectiles > 1)
                attackText.text = $"{scaledDamage} x{projectiles}";
            else
                attackText.text = scaledDamage.ToString();

            string trait = row["trait_description"].ToString();
            brawlerAttributeText.text = string.IsNullOrEmpty(trait) ? "" : trait;
        }
    }
}