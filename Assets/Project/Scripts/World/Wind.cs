using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Nava_sprint.World
{
    /// Drives cloud shadows over the yard and sways the trees.
    public class Wind : MonoBehaviour
    {
        [SerializeField] private UniversalAdditionalLightData sun;
        [SerializeField] private Vector2 cloudSpeed = new Vector2(0.8f, 0.3f);
        [SerializeField] private Transform[] trees;
        [SerializeField] private float swayAngle = 1.6f;

        private Quaternion[] _rest;

        private void Start() => _rest = System.Array.ConvertAll(trees, t => t.rotation);

        private void Update()
        {
            sun.lightCookieOffset += cloudSpeed * Time.deltaTime;

            for (var i = 0; i < trees.Length; i++)
            {
                // Position shifts the phase, so gusts roll across the forest
                var phase = Time.time * 1.1f - trees[i].position.x * 0.25f;
                var angle = swayAngle * (Mathf.Sin(phase) + 0.4f * Mathf.Sin(phase * 2.7f + i));
                trees[i].rotation = Quaternion.AngleAxis(angle, new Vector3(0.35f, 0, -0.94f)) * _rest[i];
            }
        }
    }
}
