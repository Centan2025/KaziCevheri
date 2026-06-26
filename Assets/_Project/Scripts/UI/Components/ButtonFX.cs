using UnityEngine;
using UnityEngine.EventSystems;

namespace KaziCevheri.UI.Components
{
    public class ButtonFX : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float punchAmount = 0.1f;
        [SerializeField] private float animationDuration = 0.1f;

        private Vector3 originalScale;

        private void Awake()
        {
            originalScale = transform.localScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            // Simple scale down effect on touch
            transform.localScale = originalScale * (1f - punchAmount);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            // Restore scale with bounce
            transform.localScale = originalScale;
        }
    }
}
