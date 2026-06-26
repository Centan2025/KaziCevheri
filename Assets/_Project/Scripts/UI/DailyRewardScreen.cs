using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Progression;
using KaziCevheri.Core;

namespace KaziCevheri.UI
{
    public class DailyRewardScreen : MonoBehaviour
    {
        [Header("UI Progress Indicators (Day 1-7)")]
        [SerializeField] private Image[] dayIndicators = new Image[7];
        [SerializeField] private Text[] dayTexts = new Text[7];

        [Header("Claim Info")]
        [SerializeField] private Text streakText;
        [SerializeField] private Button claimButton;
        [SerializeField] private Button closeButton;

        [Header("Colors")]
        [SerializeField] private Color claimedColor = new Color(0.2f, 0.8f, 0.2f, 1f); // Green
        [SerializeField] private Color availableColor = new Color(0.9f, 0.8f, 0.1f, 1f); // Gold/Yellow
        [SerializeField] private Color lockedColor = new Color(0.4f, 0.4f, 0.4f, 1f);    // Grey

        private void Start()
        {
            if (claimButton != null)
            {
                claimButton.onClick.AddListener(OnClaimPressed);
            }

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(OnClosePressed);
            }

            // Subscriptions
            DailyRewardManager.OnRewardAvailable += ToggleClaimButton;
            DailyRewardManager.OnRewardClaimed += HandleRewardClaimed;
            DailyRewardManager.OnStreakChanged += UpdateStreakUI;

            RefreshUI();
        }

        private void OnDestroy()
        {
            DailyRewardManager.OnRewardAvailable -= ToggleClaimButton;
            DailyRewardManager.OnRewardClaimed -= HandleRewardClaimed;
            DailyRewardManager.OnStreakChanged -= UpdateStreakUI;
        }

        private void OnEnable()
        {
            RefreshUI();
        }

        private void RefreshUI()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress == null || DailyRewardManager.Instance == null) return;

            int currentDay = progress.dailyRewardDay; // 1 to 7
            bool isAvailable = DailyRewardManager.Instance.IsRewardAvailable();

            // Render day rewards and states
            for (int i = 0; i < 7; i++)
            {
                int dayNum = i + 1;
                if (dayIndicators[i] == null) continue;

                if (dayNum < currentDay)
                {
                    dayIndicators[i].color = claimedColor;
                }
                else if (dayNum == currentDay)
                {
                    dayIndicators[i].color = isAvailable ? availableColor : lockedColor;
                }
                else
                {
                    dayIndicators[i].color = lockedColor;
                }

                // Add day info texts
                if (dayTexts[i] != null)
                {
                    dayTexts[i].text = GetDayRewardName(dayNum);
                }
            }

            if (streakText != null)
            {
                streakText.text = $"Streak: {progress.dailyRewardStreak} Gün";
            }

            if (claimButton != null)
            {
                claimButton.interactable = isAvailable;
            }
        }

        private string GetDayRewardName(int day)
        {
            switch (day)
            {
                case 1: return "Day 1\n50 Gems";
                case 2: return "Day 2\n1 Key";
                case 3: return "Day 3\n100 Gems";
                case 4: return "Day 4\nMerge Pt";
                case 5: return "Day 5\n2 Keys";
                case 6: return "Day 6\n250 Gems";
                case 7: return "Day 7\nCosmetic\n+3 Keys";
                default: return "";
            }
        }

        private void OnClaimPressed()
        {
            if (DailyRewardManager.Instance != null)
            {
                DailyRewardManager.Instance.ClaimDailyReward();
            }
        }

        private void OnClosePressed()
        {
            gameObject.SetActive(false);
            GameManager.Instance.ChangeState(GameState.Gameplay);
        }

        private void ToggleClaimButton(bool isAvailable)
        {
            if (claimButton != null)
            {
                claimButton.interactable = isAvailable;
            }
            RefreshUI();
        }

        private void HandleRewardClaimed(int dayIndex)
        {
            Debug.Log($"<color=green>[Daily Reward UI] Claimed reward for Day {dayIndex + 1}!</color>");
            RefreshUI();
        }

        private void UpdateStreakUI(int streak)
        {
            if (streakText != null)
            {
                streakText.text = $"Streak: {streak} Gün";
            }
        }
    }
}
