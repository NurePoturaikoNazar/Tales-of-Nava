using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Nava_sprint.UI
{
    public class Candle : MonoBehaviour
    {
        [SerializeField] private RectTransform flame;
        [SerializeField] private Image glow;

        private void Start()
        {
            flame.DOScale(new Vector3(0.88f, 1.1f, 1), 0.45f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
            Flicker();
        }

        private void Flicker() => glow.DOFade(Random.Range(0.6f, 1f), Random.Range(0.12f, 0.45f))
            .SetEase(Ease.InOutSine).SetLink(gameObject).OnComplete(Flicker);
    }
}
