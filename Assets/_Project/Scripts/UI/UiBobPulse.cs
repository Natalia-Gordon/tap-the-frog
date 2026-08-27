using UnityEngine;

namespace TapTheFrog.UI
{
    /// <summary>Gentle bounce/pulse for kids-style hub title.</summary>
    public class UiBobPulse : MonoBehaviour
    {
        public float bobPixels = 10f;
        public float bobSpeed = 2.4f;
        public float pulseAmount = 0.05f;
        public float pulseSpeed = 3.1f;
        public float wobbleDegrees = 2.5f;

        RectTransform _rt;
        Vector2 _basePos;
        Vector3 _baseScale;
        float _phase;

        void Awake()
        {
            _rt = transform as RectTransform;
            _basePos = _rt != null ? _rt.anchoredPosition : Vector2.zero;
            _baseScale = transform.localScale;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        void Update()
        {
            var t = Time.unscaledTime * bobSpeed + _phase;
            if (_rt != null)
                _rt.anchoredPosition = _basePos + new Vector2(Mathf.Sin(t * 0.7f) * bobPixels * 0.25f,
                    Mathf.Sin(t) * bobPixels);

            var pulse = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed + _phase) * pulseAmount;
            transform.localScale = _baseScale * pulse;
            transform.localEulerAngles = new Vector3(0, 0,
                Mathf.Sin(Time.unscaledTime * bobSpeed * 0.85f + _phase) * wobbleDegrees);
        }
    }
}
