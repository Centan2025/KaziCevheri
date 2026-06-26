using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems; // EventSystem ve EventTrigger desteği eklendi
using TMPro;
using KaziCevheri.Core;

namespace KaziCevheri.UI.Screens
{
    public class GameplayUI : MonoBehaviour
    {
        [Header("HUD")]
        [SerializeField] private TMP_Text shaftText;
        [SerializeField] private Slider depthBar;
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private GameObject comboMeter;
        [SerializeField] private TMP_Text gemCounterText;
        [SerializeField] private GameObject heartPanel;

        [Header("Controls")]
        [SerializeField] private Button upDigButton;
        [SerializeField] private Button leftDigButton;
        [SerializeField] private Button downDigButton;
        [SerializeField] private Button rightDigButton;

        [Header("Continuous Press Settings")]
        [SerializeField] private float repeatDelay = 0.08f; // Buffer sistemi ile artık fallback değeri

        private PlayerCharacter player;
        private PrototypeController proto;

        private Vector2Int activeHoldDirection = Vector2Int.zero;
        private bool isHolding = false;
        private float holdTimer = 0f;

        private void Start()
        {
            player = FindFirstObjectByType<PlayerCharacter>();
            proto = FindFirstObjectByType<PrototypeController>();

            // Butonlara basılı tutma olaylarını otomatik tanımlıyoruz
            SetupHoldButton(upDigButton, Vector2Int.up);
            SetupHoldButton(leftDigButton, Vector2Int.left);
            SetupHoldButton(downDigButton, Vector2Int.down);
            SetupHoldButton(rightDigButton, Vector2Int.right);
        }

        private void Update()
        {
            UpdateHUD();
            HandleContinuousInput();
        }

        private void SetupHoldButton(Button button, Vector2Int direction)
        {
            if (button == null) return;

            // Standart onClick metodunu temizliyoruz (çift tetiklenmesin)
            button.onClick.RemoveAllListeners();

            EventTrigger trigger = button.gameObject.GetComponent<EventTrigger>();
            if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();

            // Basıldığında tetiklenecek olay
            EventTrigger.Entry pointerDown = new EventTrigger.Entry();
            pointerDown.eventID = EventTriggerType.PointerDown;
            pointerDown.callback.AddListener((data) => { StartHolding(direction); });
            trigger.triggers.Add(pointerDown);

            // Bırakıldığında tetiklenecek olay
            EventTrigger.Entry pointerUp = new EventTrigger.Entry();
            pointerUp.eventID = EventTriggerType.PointerUp;
            pointerUp.callback.AddListener((data) => { StopHolding(direction); });
            trigger.triggers.Add(pointerUp);

            // Sürükleyip parmak/fare dışarı çıktığında tetiklenecek olay
            EventTrigger.Entry pointerExit = new EventTrigger.Entry();
            pointerExit.eventID = EventTriggerType.PointerExit;
            pointerExit.callback.AddListener((data) => { StopHolding(direction); });
            trigger.triggers.Add(pointerExit);
        }

        private void StartHolding(Vector2Int direction)
        {
            activeHoldDirection = direction;
            isHolding = true;
            holdTimer = 0f;
            SendInput(direction); // İlk basışta anında kazı yap
        }

        private void StopHolding(Vector2Int direction)
        {
            if (activeHoldDirection == direction)
            {
                isHolding = false;
            }
        }

        private void HandleContinuousInput()
        {
            if (!isHolding) return;

            bool canDig = player == null || !player.IsMoving;

            if (canDig)
            {
                // holdTimer zaten repeatDelay'de ise (hareket bitmişken) anında tetikle
                if (holdTimer >= repeatDelay)
                {
                    SendInput(activeHoldDirection);
                    holdTimer = 0f;
                }
                else
                {
                    holdTimer += Time.deltaTime;
                }
            }
            else
            {
                // Hareket sürerken timer'ı sınırda tut → hareket bittiği AN tetiklenecek
                holdTimer = repeatDelay;
            }
        }

        private void SendInput(Vector2Int direction)
        {
            if (proto != null)
            {
                if (direction == Vector2Int.left) proto.HandleDigInput(-1);
                else if (direction == Vector2Int.right) proto.HandleDigInput(1);
                else if (direction == Vector2Int.down) proto.HandleDigInput(0);
                else if (direction == Vector2Int.up) proto.HandleDigInput(2);
            }
        }

        private void UpdateHUD()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress != null && shaftText != null)
            {
                shaftText.text = $"ŞAFT {progress.currentShaftIndex}";
            }

            if (proto != null)
            {
                if (gemCounterText != null)
                {
                    gemCounterText.text = $"{proto.CollectedDiamonds}/{proto.RequiredDiamonds}";
                }

                if (comboMeter != null)
                {
                    bool comboActive = proto.ChainCount > 0;
                    comboMeter.SetActive(comboActive);
                    if (comboActive && comboText != null)
                    {
                        comboText.text = $"{proto.ComboMultiplier:F1}x Combo";
                    }
                }
            }
        }
    }
}