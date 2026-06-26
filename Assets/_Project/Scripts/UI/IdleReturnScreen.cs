using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Core;
using KaziCevheri.Monetization;

namespace KaziCevheri.UI
{
    public class IdleReturnScreen : MonoBehaviour
    {
        [Header("UI Text References")]
        [SerializeField] private Text elapsedMinutesText;
        [SerializeField] private Text gemsEarnedText;

        [Header("Buttons")]
        [SerializeField] private Button collectButton;
        [SerializeField] private Button collectDoubleButton;

        private int baseGemsEarned = 0;

        private void Start()
        {
            if (collectButton != null)
            {
                collectButton.onClick.AddListener(OnCollectPressed);
            }

            if (collectDoubleButton != null)
            {
                collectDoubleButton.onClick.AddListener(OnCollectDoublePressed);
            }
        }

        public void SetupScreen(float elapsedMinutes, int gemsEarned)
        {
            baseGemsEarned = gemsEarned;

            if (elapsedMinutesText != null)
            {
                int hours = Mathf.FloorToInt(elapsedMinutes / 60f);
                int minutes = Mathf.FloorToInt(elapsedMinutes % 60f);
                elapsedMinutesText.text = $"Uzakta Kaldığın Süre:\n{hours} saat {minutes} dakika";
            }

            if (gemsEarnedText != null)
            {
                gemsEarnedText.text = $"{gemsEarned} Cevher Kazandın!";
            }

            gameObject.SetActive(true);
        }

        private void OnCollectPressed()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress != null)
            {
                progress.totalGems += baseGemsEarned;
                SaveManager.Instance.SaveProgress();
                Debug.Log($"Collected offline reward: {baseGemsEarned} gems.");
            }
            gameObject.SetActive(false);
        }

        private void OnCollectDoublePressed()
        {
            if (AdManager.Instance != null)
            {
                AdManager.Instance.ShowRewardedAd(AdPlacement.RewardedIdleDouble, () =>
                {
                    int doubleReward = baseGemsEarned * 2;
                    var progress = SaveManager.Instance.Progress;
                    if (progress != null)
                    {
                        progress.totalGems += doubleReward;
                        SaveManager.Instance.SaveProgress();
                        Debug.Log($"Collected double offline reward: {doubleReward} gems (Rewarded video success).");
                    }
                    gameObject.SetActive(false);
                });
            }
            else
            {
                // Fallback simulation
                int doubleReward = baseGemsEarned * 2;
                var progress = SaveManager.Instance.Progress;
                if (progress != null)
                {
                    progress.totalGems += doubleReward;
                    SaveManager.Instance.SaveProgress();
                    Debug.Log($"Collected double offline reward: {doubleReward} gems (Fallback).");
                }
                gameObject.SetActive(false);
            }
        }
    }
}
