using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KaziCevheri.Input
{
    public class InputController : MonoBehaviour
    {
        public event Action<int> OnDigInput; // -1: Left, 0: Down/Middle, 1: Right, 2: Up

        [Header("Keyboard Settings")]
        public float debounceTime = 0.12f;
        private float lastKeyboardInputTime = -1f;

        [Header("Drag Controls")]
        [SerializeField] private float dragThresholdPixels = 35f;
        [SerializeField] private float continuousDragDelay = 0.18f; // Cooldown between steps while holding drag

        // Drag state
        private Vector2 dragStartPos;
        private bool isDragging = false;
        private int activeDragDir = int.MinValue; // Aktif sürükleme yönü (int.MinValue = yok)
        private float lastDragInputTime = -1f;

        private void Update()
        {
            HandlePointerTracking();
            HandleKeyboardInput();
            HandleDragContinuousInput();
        }

        private void HandlePointerTracking()
        {
            if (Pointer.current == null) return;

            // Check if mouse is hovering over debug UI
            var proto = FindFirstObjectByType<KaziCevheri.Core.PrototypeController>();
            if (proto != null && proto.IsMouseOverDebugUI)
            {
                isDragging = false;
                activeDragDir = int.MinValue;
                return;
            }

            if (Pointer.current.press.wasPressedThisFrame)
            {
                isDragging = true;
                dragStartPos = Pointer.current.position.ReadValue();
                activeDragDir = int.MinValue;
            }
            else if (Pointer.current.press.wasReleasedThisFrame)
            {
                isDragging = false;
                activeDragDir = int.MinValue;
            }
        }

        private void HandleKeyboardInput()
        {
            if (Keyboard.current == null) return;
            if (Time.time - lastKeyboardInputTime < debounceTime) return;

            if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed)
            {
                TriggerKeyboardInput(-1);
                return;
            }
            if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed)
            {
                TriggerKeyboardInput(1);
                return;
            }
            if (Keyboard.current.downArrowKey.isPressed || Keyboard.current.sKey.isPressed)
            {
                TriggerKeyboardInput(0);
                return;
            }
            if (Keyboard.current.upArrowKey.isPressed || Keyboard.current.wKey.isPressed)
            {
                TriggerKeyboardInput(2);
                return;
            }
        }

        /// <summary>
        /// Parmak/mouse basılı tutulduğu sürece, başlangıç noktasına göre yönü sürekli gönderir.
        /// dragStartPos SABİT kalır — kullanıcının parmağını sürekli ilerletmesi gerekmez.
        /// Yön değişikliği otomatik algılanır (başlangıç noktasına göre açı).
        /// </summary>
        private void HandleDragContinuousInput()
        {
            if (!isDragging || Pointer.current == null || !Pointer.current.press.isPressed)
                return;

            Vector2 currentPos = Pointer.current.position.ReadValue();
            Vector2 delta = currentPos - dragStartPos;

            if (delta.magnitude < dragThresholdPixels)
            {
                // Eşik altında — henüz yön belirlenmedi veya parmak geri geldi
                activeDragDir = int.MinValue;
                return;
            }

            // Yönü hesapla
            int direction;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                direction = delta.x < 0 ? -1 : 1;
            }
            else
            {
                direction = delta.y < 0 ? 0 : 2;
            }

            if (direction != activeDragDir)
            {
                // Yeni yön veya ilk algılama → anında tetikle
                activeDragDir = direction;
                lastDragInputTime = Time.time;
                OnDigInput?.Invoke(direction);
            }
            else
            {
                // Aynı yöne sürüklemeye devam ediyorsa, belirli aralıklarla (cooldown) tetikle
                if (Time.time - lastDragInputTime >= continuousDragDelay)
                {
                    lastDragInputTime = Time.time;
                    OnDigInput?.Invoke(direction);
                }
            }
        }

        private void TriggerKeyboardInput(int direction)
        {
            lastKeyboardInputTime = Time.time;
            OnDigInput?.Invoke(direction);
        }
    }
}
