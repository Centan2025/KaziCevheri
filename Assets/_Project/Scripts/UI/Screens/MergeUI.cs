using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Core;
using KaziCevheri.Merge;

namespace KaziCevheri.UI.Screens
{
    public class MergeUI : MonoBehaviour
    {
        [Header("Merge Screen")]
        [SerializeField] private GameObject[] mergeSlots; // 16 slots
        [SerializeField] private Slider levelProgress;
        [SerializeField] private Button autoMergeButton;

        private void Start()
        {
            if (autoMergeButton != null)
            {
                autoMergeButton.onClick.AddListener(OnAutoMergePressed);
            }
        }

        private void OnEnable()
        {
            UpdateBoardUI();
        }

        private void UpdateBoardUI()
        {
            // Update slots based on inventory state
            var progress = SaveManager.Instance.Progress;
            if (progress != null && mergeSlots != null)
            {
                // Dummy visual initialization for UI presentation
                for (int i = 0; i < mergeSlots.Length; i++)
                {
                    // Handle actual merge item rendering
                }
            }
        }

        private void OnAutoMergePressed()
        {
            if (MergeBoard.Instance != null)
            {
                MergeBoard.Instance.AutoMergeAll();
                UpdateBoardUI();
            }
        }

        public void CloseScreen()
        {
            UIManager.Instance.CloseCurrentScreen();
        }
    }
}
