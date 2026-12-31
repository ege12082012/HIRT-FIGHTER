using UnityEngine;

namespace HirtAvcisi
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 16f, -11f);
        public float smoothSpeed = 8f;

        private float shakeTimer;
        private float shakeIntensity;

        public void TriggerShake(float duration, float intensity)
        {
            shakeTimer = Mathf.Max(shakeTimer, duration);
            shakeIntensity = Mathf.Max(shakeIntensity, intensity);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desiredPos = target.position + offset;
            Vector3 smoothed = Vector3.Lerp(transform.position, desiredPos, smoothSpeed * Time.deltaTime);

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                smoothed += Random.insideUnitSphere * shakeIntensity;
            }

            transform.position = smoothed;
            transform.LookAt(target.position + Vector3.up * 0.8f);
        }
    }
}
