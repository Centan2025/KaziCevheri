using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KaziCevheri.UI.Components
{
    public class RewardPopup : MonoBehaviour
    {
        [SerializeField] private Text amountText;
        [SerializeField] private float floatDistance = 100f;
        [SerializeField] private float duration = 1.0f;

        public void Setup(string text)
        {
            if (amountText != null) amountText.text = text;
            StartCoroutine(AnimateFloat());
        }

        private IEnumerator AnimateFloat()
        {
            Vector3 startPos = transform.localPosition;
            Vector3 targetPos = startPos + Vector3.up * floatDistance;
            CanvasGroup group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                transform.localPosition = Vector3.Lerp(startPos, targetPos, progress);
                group.alpha = 1f - progress;
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
