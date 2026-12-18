using TMPro;
using UnityEngine;

public class ComboCounter : MonoBehaviour
{
    public TextMeshProUGUI player1ComboText;
    public TextMeshProUGUI player2ComboText;
    public TextMeshProUGUI player1HealthText;
    public TextMeshProUGUI player2HealthText;
    public Player player1;
    public Player player2;

    private void Update()
    {
        int player1Combo = 0;
        int player2Combo = 0;

        if (player1 != null)
        {
            player1Combo = player1.changebleStats.Combo;
            if (player1HealthText != null)
                player1HealthText.text = player1.changebleStats.Health.ToString();
        }
        if (player2 != null)
        {
            player2Combo = player2.changebleStats.Combo;
            if (player2HealthText != null)
                player2HealthText.text = player2.changebleStats.Health.ToString();
        }
        if (player1Combo > 0)
        {
            if (player1ComboText != null)
                player1ComboText.text = player1Combo.ToString();
        }
        else
        {
            if (player1ComboText != null)
                player1ComboText.text = "";
        }
        if (player2Combo > 0)
        {
            if (player2ComboText != null)
                player2ComboText.text = player2Combo.ToString();
        }
        else
        {
            if (player2ComboText != null)
                player2ComboText.text = "";
        }
    }
}
