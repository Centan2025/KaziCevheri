using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Progression;
using System.Collections.Generic;

namespace KaziCevheri.UI
{
    public class CodexScreen : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private GameObject contentPanel;
        [SerializeField] private GameObject itemPrefab;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text titleText;

        private List<GameObject> spawnedItems = new List<GameObject>();

        private static readonly Dictionary<string, (string desc, int level)> ItemDetails = new Dictionary<string, (string, int)>
        {
            { "Boulder", ("Yerçekimine göre düşer. Kazarken dikkatli ol!", 2) },
            { "Exit", ("Şaftı bitirmeni sağlar. Bölümün sonundadır.", 10) },
            { "TNT", ("Patlayarak etrafındaki 3x3 alanı temizler.", 11) },
            { "Key", ("Kilitli kapıları açmak için bu anahtarı topla.", 15) },
            { "Ice", ("Normal kazma işe yaramaz. TNT ile yok edilmeli.", 21) },
            { "Crystal", ("Kırıldığında sana 2 adet Diamond kazandırır.", 25) },
            { "Magnet", ("Çevresindeki metalleri ve ağır taşları çeker.", 31) },
            { "Metal Door", ("Manyetik enerji veya taş ağırlığı ile tetiklenir.", 35) },
            { "Lava", ("Her adımda etrafa yayılan tehlikeli lav.", 41) },
            { "Cooling Stone", ("Lavı soğutarak katı taşa dönüştürür.", 44) },
            { "Portal", ("Madenler arası anında teleport olmanı sağlar.", 51) },
            { "Moving Block", ("Yerçekimi her çözüldüğünde yön değiştirerek hareket eder.", 61) },
            { "Gas", ("Zehirli gaz sayacı. 10 hamlede çıkışa ulaşmalısın!", 71) },
            { "Darkness", ("Sadece 1 kare çevreni görebildiğin sisli mağara.", 81) },
            { "Ancient Crystal", ("Madenin derinliklerindeki devasa antik kristal.", 100) }
        };

        private void Start()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(CloseScreen);
            }
        }

        private void OnEnable()
        {
            PopulateCodex();
        }

        private void PopulateCodex()
        {
            // Clear old items
            foreach (var item in spawnedItems)
            {
                Destroy(item);
            }
            spawnedItems.Clear();

            if (contentPanel == null) return;

            foreach (var itemName in CodexManager.AllCodexItems)
            {
                GameObject entry = null;
                if (itemPrefab != null)
                {
                    entry = Instantiate(itemPrefab, contentPanel.transform);
                }
                else
                {
                    // Fallback runtime UI generation if prefab is null
                    entry = new GameObject($"CodexItem_{itemName}");
                    entry.transform.SetParent(contentPanel.transform, false);
                    entry.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.2f);
                    
                    GameObject textGo = new GameObject("Text");
                    textGo.transform.SetParent(entry.transform, false);
                    Text t = textGo.AddComponent<Text>();
                    t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    t.fontSize = 12;
                    t.color = Color.white;
                    RectTransform rt = textGo.GetComponent<RectTransform>();
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.sizeDelta = Vector2.zero;
                }

                if (entry != null)
                {
                    Text itemText = entry.GetComponentInChildren<Text>();
                    if (itemText != null)
                    {
                        bool unlocked = CodexManager.IsUnlocked(itemName);
                        if (unlocked)
                        {
                            var details = ItemDetails.ContainsKey(itemName) ? ItemDetails[itemName] : ("", 0);
                            itemText.text = $"<b>✓ {itemName}</b>\n<color=cyan>{details.Item1}</color>";
                        }
                        else
                        {
                            var details = ItemDetails.ContainsKey(itemName) ? ItemDetails[itemName] : ("", 0);
                            itemText.text = $"<b>? [Locked]</b>\n<color=gray>Unlock at Level {details.Item2}</color>";
                        }
                    }
                    spawnedItems.Add(entry);
                }
            }
        }

        public void CloseScreen()
        {
            gameObject.SetActive(false);
        }
    }
}
