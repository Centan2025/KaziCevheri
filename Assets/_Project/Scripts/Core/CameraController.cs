using UnityEngine;

namespace KaziCevheri.Core
{
    public class CameraController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float lerpSpeed = 5f;
        [SerializeField] private float yOffset = -3.5f;

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 position = transform.position;
            float targetY = target.position.y + yOffset;
            float targetX = target.position.x;
            
            // Frame-rate independent exponential decay to prevent follow jitter/stuttering
            float t = 1f - Mathf.Exp(-lerpSpeed * Time.deltaTime);
            position.y = Mathf.Lerp(position.y, targetY, t);
            position.x = Mathf.Lerp(position.x, targetX, t);
            transform.position = position;
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                Vector3 position = transform.position;
                position.y = target.position.y + yOffset;
                position.x = target.position.x;
                transform.position = position;
            }
        }
    }
}
