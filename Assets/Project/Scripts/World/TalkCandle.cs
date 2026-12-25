using UnityEngine;

namespace Nava_sprint.World
{
    /// Burns down while the hero thinks about an answer.
    public class TalkCandle : MonoBehaviour
    {
        [SerializeField] private Transform flame;
        [SerializeField] private Flicker glow;

        private Vector3 _size;

        private void Awake() => _size = flame.localScale;

        /// 1 is a full flame, 0 is an extinguished candle.
        public void SetLevel(float level)
        {
            flame.gameObject.SetActive(level > 0);
            flame.localScale = _size * Mathf.Lerp(0.35f, 1, level);
            glow.Level = level;
        }
    }
}
