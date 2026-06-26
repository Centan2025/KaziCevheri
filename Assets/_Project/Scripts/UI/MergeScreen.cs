using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Merge;
using KaziCevheri.Core;

namespace KaziCevheri.UI
{
    public class MergeScreen : MonoBehaviour
    {
        [Header("UI Grid Slots")]
        [SerializeField] private Button[] slotButtons = new Button[16];
        [SerializeField] private Text[] slotTexts = new Text[16];
        [SerializeField] private Image[] slotImages = new Image[16];

        [Header("Controls")]
        [SerializeField] private Button buyPartButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameObject warningPanel;
        [SerializeField] private Text warningText;

        [Header("Colors")]
        [SerializeField] private Color emptyColor = new Color(0.25f, 0.25f, 0.25f, 1f);
        [SerializeField] private Color drillColor = new Color(0.15f, 0.45f, 0.85f, 1f); // Blue
        [SerializeField] private Color tntColor = new Color(0.85f, 0.15f, 0.15f, 1f);   // Red
        [SerializeField] private Color magnetColor = new Color(0.15f, 0.75f, 0.15f, 1f); // Green
        [SerializeField] private Color selectedColor = new Color(0.95f, 0.85f, 0.1f, 1f); // Yellow outline/highlight

        private int selectedSlotIdx = -1;
        private Coroutine warningCoroutine;

        private void Start()
        {
            // Set up button listeners
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int index = i;
                if (slotButtons[i] != null)
                {
                    slotButtons[i].onClick.AddListener(() => OnSlotClicked(index));
                }
            }

            if (buyPartButton != null)
            {
                buyPartButton.onClick.AddListener(OnBuyPartPressed);
            }

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(OnClosePressed);
            }

            if (MergeBoard.Instance != null)
            {
                MergeBoard.Instance.OnBoardChanged += RefreshBoard;
                MergeBoard.Instance.OnInventoryFull += ShowInventoryFullWarning;
            }

            if (warningPanel != null) warningPanel.SetActive(false);
            
            RefreshBoard();
        }

        private void OnDestroy()
        {
            if (MergeBoard.Instance != null)
            {
                MergeBoard.Instance.OnBoardChanged -= RefreshBoard;
                MergeBoard.Instance.OnInventoryFull -= ShowInventoryFullWarning;
            }
        }

        private void OnEnable()
        {
            selectedSlotIdx = -1;
            RefreshBoard();
        }

        private void RefreshBoard()
        {
            if (MergeBoard.Instance == null) return;

            MergeItem[] slots = MergeBoard.Instance.Slots;

            for (int i = 0; i < 16; i++)
            {
                if (i >= slots.Length) break;

                MergeItem item = slots[i];

                if (item == null || item.type == MergeItemType.None)
                {
                    if (slotImages[i] != null) slotImages[i].color = (i == selectedSlotIdx) ? selectedColor : emptyColor;
                    if (slotTexts[i] != null) slotTexts[i].text = "Boş";
                }
                else
                {
                    Color typeColor = emptyColor;
                    switch (item.type)
                    {
                        case MergeItemType.Drill: typeColor = drillColor; break;
                        case MergeItemType.TNT: typeColor = tntColor; break;
                        case MergeItemType.Magnet: typeColor = magnetColor; break;
                    }

                    if (slotImages[i] != null) slotImages[i].color = (i == selectedSlotIdx) ? selectedColor : typeColor;
                    if (slotTexts[i] != null)
                    {
                        string tierName = item.tier == 5 ? "MASTER" : $"T{item.tier}";
                        slotTexts[i].text = $"{item.type}\n{tierName}";
                    }
                }
            }
        }

        private void OnSlotClicked(int index)
        {
            if (MergeBoard.Instance == null) return;

            MergeItem[] slots = MergeBoard.Instance.Slots;

            if (selectedSlotIdx == -1)
            {
                // First selection: Must click a non-empty slot
                if (slots[index] != null && slots[index].type != MergeItemType.None)
                {
                    selectedSlotIdx = index;
                    Debug.Log($"Selected slot {index} ({slots[index].type}_T{slots[index].tier})");
                }
            }
            else
            {
                // Second selection: Move or merge
                int src = selectedSlotIdx;
                selectedSlotIdx = -1; // Clear selection
                MergeBoard.Instance.MoveItem(src, index);
            }

            RefreshBoard();
        }

        private void OnBuyPartPressed()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress == null || MergeBoard.Instance == null) return;

            // Spend 50 gems
            if (progress.totalGems >= 50)
            {
                // Verify board space before spending
                if (MergeBoard.Instance.IsFull)
                {
                    ShowInventoryFullWarning();
                    return;
                }

                progress.totalGems -= 50;
                SaveManager.Instance.SaveProgress();

                // Spawn random Tier 1 item
                MergeItemType randType = (MergeItemType)Random.Range(1, 4); // 1: Drill, 2: TNT, 3: Magnet
                MergeItem newItem = new MergeItem(randType, 1);
                
                MergeBoard.Instance.AddItem(newItem);
                Debug.Log($"Bought random part: {newItem.type}_T1");
            }
            else
            {
                ShowWarning("Yetersiz Cevher! En az 50 Cevher gerekiyor.");
            }
        }

        private void OnClosePressed()
        {
            gameObject.SetActive(false);
            
            // Return to Gameplay state
            GameManager.Instance.ChangeState(GameState.Gameplay);
        }

        private void ShowInventoryFullWarning()
        {
            ShowWarning("Envanter Dolu! Yeni parça eklemek için birleştirme yapmalısınız.");
        }

        private void ShowWarning(string message)
        {
            if (warningPanel == null || warningText == null) return;

            warningText.text = message;
            warningPanel.SetActive(true);

            if (warningCoroutine != null) StopCoroutine(warningCoroutine);
            warningCoroutine = StartCoroutine(HideWarningAfterDelay(2.5f));
        }

        private IEnumerator HideWarningAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (warningPanel != null) warningPanel.SetActive(false);
        }
    }
}
