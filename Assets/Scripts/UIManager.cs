using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [SerializeField] private TextMeshProUGUI topSpeedText;
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private TextMeshProUGUI gearText;
    [SerializeField] private TextMeshProUGUI speedText;
    [SerializeField] private Image fillImage;

    [SerializeField] private GameObject endPanel;
    public void Start()
    {
        Instance = this;
    }

    public void ShowEndPage(float time, float speed)
    {
        endPanel.SetActive(true);
        topSpeedText.text = $"Top Speed: {speed}";
        timeText.text = $"Time: {time}";
    }

    public void SetGear(int gear)
    {
        gearText.text = $"Gear: {gear + 1}";
    }
    
    public void SetSpeed(float speed)
    {
        speedText.text = $"Speed: {(int)speed} m/s";
    }

    public void UpdateFill(float fill)
    {
        fillImage.fillAmount = fill;
    }

    public float GetCurrentFilledImage()
    {
        return fillImage.fillAmount;
    }
}
