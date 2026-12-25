using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Nava_sprint.UI
{
    /// Changes scenes behind a dark curtain. The full one shows the rings of the stump light up and a piece of advice.
    public class Loader : MonoBehaviour
    {
        public const string Menu = "MainMenu";
        public const string World = "MainGame";
        public const string Battle = "Battle";

        private const float ReadSeconds = 2.2f; // scenes load faster than the advice can be read
        private const float FadeSeconds = 0.3f;

        private static readonly Color Unlit = new Color(0.3f, 0.28f, 0.27f);

        private static readonly string[] Advice =
        {
            "Мана, яку не витратив, лишається на наступний хід.",
            "Ближня картка б'є лише з першої лінії.",
            "Коли обидві лінії ворога порожні, його героя може бити будь-яка картка.",
            "Якщо на руці 8 карт, мана не відновлюється. Зайву картку можна скинути.",
            "Щойно зіграна картка може атакувати того самого ходу.",
            "Дальні картки безпечніше тримати на другій лінії.",
            "Сила Перуна діє лише на картки, які вже стоять на полі.",
            "Церква лікує не тільки картки, а й героя.",
            "Янко б'є першим, а думає потім.",
            "Зореслав не поспішає. Не дай йому обжитися на полі.",
        };

        [SerializeField] private CanvasGroup curtain;
        [SerializeField] private GameObject picture;
        [SerializeField] private Image[] rings; // from the middle outwards
        [SerializeField] private TextMeshProUGUI advice;

        private static Loader _instance;
        private int _advice;

        public static bool IsLoading { get; private set; }

        private void Awake()
        {
            _instance = this;
            IsLoading = false;
            _advice = Random.Range(0, Advice.Length);
            curtain.gameObject.SetActive(false);
        }

        public static void Load(string scene, bool full)
        {
            if (IsLoading) return;
            IsLoading = true;
            _instance.StartCoroutine(_instance.Run(scene, full));
        }

        private IEnumerator Run(string scene, bool full)
        {
            Time.timeScale = 0; // the old scene must not go on behind the curtain
            picture.SetActive(full);
            advice.text = Advice[_advice++ % Advice.Length];
            Light(0);
            curtain.gameObject.SetActive(true);
            curtain.alpha = 0;
            yield return curtain.DOFade(1, FadeSeconds).SetUpdate(true).WaitForCompletion();
            GameMenu.HideForLoading();

            var loading = SceneManager.LoadSceneAsync(scene);
            loading.allowSceneActivation = false;
            for (var time = 0f; loading.progress < 0.9f || full && time < ReadSeconds; time += Time.unscaledDeltaTime)
            {
                Light(Mathf.Min(loading.progress / 0.9f, time / ReadSeconds));
                yield return null;
            }
            Light(1);
            Time.timeScale = 1;
            loading.allowSceneActivation = true;
            yield return loading;
            yield return null; // the first frame of a scene is slow
            IsLoading = false;
            curtain.DOFade(0, FadeSeconds).SetUpdate(true).SetLink(gameObject).OnComplete(() => curtain.gameObject.SetActive(false));
        }

        private void Light(float progress)
        {
            for (var i = 0; i < rings.Length; i++)
                rings[i].color = Color.Lerp(Unlit, Color.white, progress * rings.Length - i);
        }
    }
}
