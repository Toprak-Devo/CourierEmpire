using UnityEngine;

namespace CourierEmpire.World
{
    /// <summary>
    /// Mobil dostu (60 FPS, sıfır GC alloc) çevre canlılık animatörü.
    /// Time.time ve basit Mathf.Sin kullanır.
    /// </summary>
    public class CityAmbientAnimator : MonoBehaviour
    {
        public enum AmbientMode
        {
            GentleSway = 0,
            SignGlowPulse = 1,
            WaterRipple = 2,
            RotateSlow = 3
        }

        [SerializeField] private AmbientMode mode = AmbientMode.GentleSway;
        [SerializeField] private float speed = 1.6f;
        [SerializeField] private float amplitude = 2.8f;
        [SerializeField] private bool usePositionPhaseOffset = true;

        private Quaternion _baseLocalRot;
        private Vector3 _baseLocalScale;
        private float _phase;
        private Transform _tr;

        public AmbientMode Mode
        {
            get => mode;
            set => mode = value;
        }

        public void Configure(AmbientMode ambientMode, float animSpeed, float animAmplitude)
        {
            mode = ambientMode;
            speed = animSpeed;
            amplitude = animAmplitude;
        }

        private void Awake()
        {
            _tr = transform;
            _baseLocalRot = _tr.localRotation;
            _baseLocalScale = _tr.localScale;
            _phase = usePositionPhaseOffset ? (_tr.position.x * 0.73f + _tr.position.z * 0.41f) : 0f;
        }

        private void Update()
        {
            float t = Time.time * speed + _phase;
            switch (mode)
            {
                case AmbientMode.GentleSway:
                {
                    float swayZ = Mathf.Sin(t) * amplitude;
                    float swayX = Mathf.Sin(t * 0.72f + 1.1f) * (amplitude * 0.45f);
                    _tr.localRotation = _baseLocalRot * Quaternion.Euler(swayX, 0f, swayZ);
                    break;
                }
                case AmbientMode.SignGlowPulse:
                {
                    float pulse = 1f + Mathf.Sin(t) * (amplitude * 0.01f);
                    _tr.localScale = _baseLocalScale * pulse;
                    break;
                }
                case AmbientMode.WaterRipple:
                {
                    float rip = 1f + Mathf.Sin(t) * (amplitude * 0.015f);
                    _tr.localScale = new Vector3(_baseLocalScale.x, _baseLocalScale.y * rip, _baseLocalScale.z);
                    break;
                }
                case AmbientMode.RotateSlow:
                {
                    _tr.localRotation = _baseLocalRot * Quaternion.Euler(0f, t * 18f * amplitude, 0f);
                    break;
                }
            }
        }
    }
}
