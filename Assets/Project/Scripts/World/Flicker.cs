using UnityEngine;

namespace Nava_sprint.World
{
    /// Living light of a candle or a fire.
    [RequireComponent(typeof(Light))]
    public class Flicker : MonoBehaviour
    {
        [SerializeField] private float amount = 0.25f;
        [SerializeField] private float speed = 4f;

        /// Multiplies the light, 0 puts it out.
        public float Level { get; set; } = 1;

        private Light _light;
        private float _intensity;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _intensity = _light.intensity;
            _seed = Random.value * 100;
        }

        private void Update() =>
            _light.intensity = Level * _intensity * (1 + amount * (Mathf.PerlinNoise(_seed, Time.time * speed) * 2 - 1));
    }
}
