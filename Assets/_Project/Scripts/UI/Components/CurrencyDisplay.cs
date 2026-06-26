using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KaziCevheri.UI.Components
{
    public class CurrencyDisplay : MonoBehaviour
    {
        [SerializeField] private Text targetText;
        [SerializeField] private float duration = 0.5f;

        private int currentValue = 0;

        public void SetValue(int newValue, bool animate = true)
        {
            if (!animate || !gameObject.activeInHierarchy)
            {
                currentValue = newValue;
                if (targetText != null) targetText.text = newValue.ToString();
                return;
            }

            StopAllCoroutines();
            StartCoroutine(AnimateValue(newValue));
        }

        private IEnumerator AnimateValue(int targetValue)
        {
            float elapsed = 0f;
            int startValue = currentValue;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = elapsed / duration;
                currentValue = (int)Mathf.Lerp(startValue, targetValue, progress);
                if (targetText != null) targetText.text = currentValue.ToString();
                yield return null;
            }

            currentValue = targetValue;
            if (targetText != null) targetText.text = currentValue.ToString();
        }
    }
}
