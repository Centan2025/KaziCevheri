using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Core;

namespace KaziCevheri.UI.Screens
{
    public class DailyRewardUI : MonoBehaviour
    {
        [Header("Daily Reward UI")]
        [SerializeField] private GameObject[] dayCards; // DayCard x7
        [SerializeField] private Slider streakBar;
        [SerializeField] private Button claimButton;

        private void Start()
        {
            if (claimButton != null)
            {
                claimButton.onClick.AddListener(OnClaimPressed);
            }
        }

        private void OnEnable()
        {
            UpdateDailyUIState();
        }

        private void UpdateDailyUIState()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress != null)
            {
                int streak = progress.dailyRewardStreak;
                if (streakBar != null) streakBar.value = (float)streak / 7f;

                for (int i = 0; i < dayCards.Length; i++)
                {
                    // Update visuals for each card
                    bool isClaimed = i < streak;
                    bool isCurrent = i == streak;

                    var glow = dayCards[i].transform.Find("SelectedGlow");
                    if (glow != null) glow.gameObject.SetActive(isCurrent);

                    var lockOverlay = dayCards[i].transform.Find("LockedOverlay");
                    if (lockOverlay != null) lockOverlay.gameObject.SetActive(i > streak);
                }

                if (claimButton != null)
                {
                    claimButton.interactable = streak < 7; // Can claim if streak not complete or pending
                }
            }
        }

        private void OnClaimPressed()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress != null)
            {
                progress.dailyRewardStreak = (progress.dailyRewardStreak % 7) + 1;
                progress.totalGems += 50; // Give gems as base reward
                SaveManager.Instance.SaveProgress();
                UpdateDailyUIState();
            }
        }

        public void CloseScreen()
        {
            UIManager.Instance.CloseCurrentScreen();
        }
    }
}
