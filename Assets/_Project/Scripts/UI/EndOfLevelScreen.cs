using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Core;
using KaziCevheri.Progression;
using KaziCevheri.Grid;

namespace KaziCevheri.UI
{
    public class EndOfLevelScreen : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Text gemsEarnedText;
        [SerializeField] private Button continueButton;
        [SerializeField] private Image previewPlaceholder; // Dynamic grayscale next shaft preview

        private void Start()
        {
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(OnContinuePressed);
            }
        }

        public void SetupScreen(int gemsEarned, int stars, int collected, int total, FogPreviewData previewData)
        {
            if (gemsEarnedText != null)
            {
                string starDisplay = $"YILDIZ: {stars}/3";
                gemsEarnedText.text = $"LEVEL COMPLETE!\n{starDisplay}\nGems Earned: {gemsEarned}\nDiamonds: {collected}/{total}";
            }

            if (previewPlaceholder != null && previewData != null)
            {
                previewPlaceholder.sprite = GeneratePreviewSprite(previewData);
                previewPlaceholder.color = Color.white; // Keep sprite's internal alpha/colors
            }
            else if (previewPlaceholder != null)
            {
                // Fallback flat grey
                previewPlaceholder.sprite = null;
                previewPlaceholder.color = new Color(0.3f, 0.3f, 0.3f, 0.3f);
            }
            
            gameObject.SetActive(true);
        }

        private void OnContinuePressed()
        {
            gameObject.SetActive(false);
            
            // Advance to next level
            var progress = SaveManager.Instance.Progress;
            progress.currentShaftIndex += 1;
            SaveManager.Instance.SaveProgress();

            // Only change state — HandleStateChanged(Gameplay) already calls GenerateNewShaft
            GameManager.Instance.ChangeState(GameState.Gameplay);
        }

        // Generate 3x3 grayscale, 30% opacity monochrome sprite representing next level cells
        private Sprite GeneratePreviewSprite(FogPreviewData data)
        {
            Texture2D tex = new Texture2D(48, 48);
            tex.filterMode = FilterMode.Point;

            // Clear texture with transparent pixels first
            for (int y = 0; y < 48; y++)
            {
                for (int x = 0; x < 48; x++)
                {
                    tex.SetPixel(x, y, Color.clear);
                }
            }

            // data.previewCells is 3x3
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    CellType type = data.previewCells[r, c];
                    
                    int startX = c * 16;
                    int startY = (2 - r) * 16; // align Y coordinates

                    for (int y = 0; y < 16; y++)
                    {
                        for (int x = 0; x < 16; x++)
                        {
                            int px = startX + x;
                            int py = startY + y;

                            Color colorToSet = Color.clear;

                            if (type.IsDirt())
                            {
                                // Dirt -> dark grey, 30% alpha
                                colorToSet = new Color(0.3f, 0.3f, 0.3f, 0.3f);
                            }
                            else if (type.IsBoulder())
                            {
                                // Boulder -> circle shape, medium grey, 30% alpha
                                float dx = x - 7.5f;
                                float dy = y - 7.5f;
                                if (dx * dx + dy * dy <= 6.5f * 6.5f)
                                {
                                    colorToSet = new Color(0.5f, 0.5f, 0.5f, 0.3f);
                                }
                            }
                            else if (type.IsDiamond())
                            {
                                // Diamond -> diamond shape, light grey/white, 30% alpha
                                float dx = Mathf.Abs(x - 7.5f);
                                float dy = Mathf.Abs(y - 7.5f);
                                if (dx + dy <= 6.5f)
                                {
                                    colorToSet = new Color(0.85f, 0.85f, 0.85f, 0.3f);
                                }
                            }

                            tex.SetPixel(px, py, colorToSet);
                        }
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 48, 48), new Vector2(0.5f, 0.5f), 96f);
        }
    }
}
