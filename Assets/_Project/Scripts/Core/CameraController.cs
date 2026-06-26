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
            
            // Lerp follow on both axes
            position.y = Mathf.Lerp(position.y, targetY, Time.deltaTime * lerpSpeed);
            position.x = Mathf.Lerp(position.x, targetX, Time.deltaTime * lerpSpeed);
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
