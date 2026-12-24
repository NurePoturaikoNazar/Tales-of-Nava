using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Nava_sprint.UI
{
    /// One short message over any screen. Lives in the project context, so it survives scene changes.
    public class Toast : MonoBehaviour
    {
        private const float Seconds = 2.2f;

        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TextMeshProUGUI text;

        private Sequence _sequence;

        private void Awake() => panel.alpha = 0;

        /// sticky keeps the message until Hide or the next message, for prompts the player has to answer.
        public void Show(string message, bool sticky = false)
        {
            text.text = message;
            _sequence?.Kill();
            panel.transform.localScale = Vector3.one * 0.85f;
            _sequence = DOTween.Sequence().SetLink(gameObject)
                .Append(panel.DOFade(1, 0.15f))
                .Join(panel.transform.DOScale(1, 0.3f).SetEase(Ease.OutBack));
            if (!sticky) _sequence.AppendInterval(Seconds).Append(panel.DOFade(0, 0.35f));
        }

        public void Hide()
        {
            _sequence?.Kill();
            _sequence = DOTween.Sequence().SetLink(gameObject).Append(panel.DOFade(0, 0.2f));
        }
    }
}
