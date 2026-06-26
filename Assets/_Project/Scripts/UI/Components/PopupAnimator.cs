using System.Collections;
using UnityEngine;

namespace KaziCevheri.UI.Components
{
    public class PopupAnimator : MonoBehaviour
    {
        [SerializeField] private float duration = 0.2f;
        [SerializeField] private AnimationCurve scaleCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        private void OnEnable()
        {
            StartCoroutine(AnimateOpen());
        }

        private IEnumerator AnimateOpen()
        {
            float elapsed = 0f;
            transform.localScale = Vector3.zero;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = scaleCurve.Evaluate(elapsed / duration);
                transform.localScale = Vector3.one * progress;
                yield return null;
            }

            transform.localScale = Vector3.one;
        }
    }
}
