using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Nava_sprint.UI
{
    /// Pause, help and the exit question over any scene. Lives in the project context.
    public class GameMenu : MonoBehaviour
    {
        private const int BlurSteps = 4;

        [SerializeField] private CanvasGroup window;
        [SerializeField] private RawImage backdrop; // blurred picture of the game
        [SerializeField] private MenuList pause;
        [SerializeField] private HelpView help;
        [SerializeField] private MenuList exit;

        private static GameMenu _instance;
        private static bool _open;
        private static int _closedFrame = -1;

        private bool _paused; // help and exit return to the pause, not to the game
        private RenderTexture _blurred;

        /// Also true in the frame of closing, so the same key does not act in the game.
        public static bool IsOpen => _open || _closedFrame == Time.frameCount;

        /// A close view that Esc leaves, instead of opening the pause.
        public static bool EscapeTaken { get; set; }

        private void Awake()
        {
            _instance = this;
            EscapeTaken = false;
            _open = false;
            _closedFrame = -1;
            window.gameObject.SetActive(false);
            pause.Chosen += ChooseInPause;
            exit.Chosen += choice =>
            {
                if (choice == 0) Back();
                else Quit();
            };
        }

        private void OnDestroy()
        {
            Time.timeScale = 1; // the pause must not leak out of Play Mode
            if (_blurred) _blurred.Release();
        }

        private void Update()
        {
            if (Loader.IsLoading || Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if (_open) Back();
            else if (!EscapeTaken && SceneManager.GetActiveScene().name != Loader.Menu)
            {
                _paused = true;
                Open(pause.gameObject);
            }
        }

        public static void OpenHelp() => _instance.Open(_instance.help.gameObject);

        public static void AskToExit() => _instance.Open(_instance.exit.gameObject);

        private void ChooseInPause(int choice)
        {
            switch (choice)
            {
                case 0: Close(); break;
                case 1: Show(help.gameObject); break;
                case 2: Loader.Load(Loader.Menu, true); break;
                case 3: Show(exit.gameObject); break;
            }
        }

        private void Open(GameObject screen)
        {
            if (_open) return;
            _open = true;
            Time.timeScale = 0;
            StartCoroutine(OpenOverPicture(screen));
        }

        private IEnumerator OpenOverPicture(GameObject screen)
        {
            yield return new WaitForEndOfFrame();
            var picture = ScreenCapture.CaptureScreenshotAsTexture();
            Blur(picture);
            Destroy(picture);
            Show(screen);
            window.gameObject.SetActive(true);
            window.DOKill();
            window.alpha = 0;
            window.DOFade(1, 0.2f).SetUpdate(true).SetLink(gameObject);
        }

        // Shrinking and growing back with smoothing is a cheap blur
        private void Blur(Texture picture)
        {
            var small = RenderTexture.GetTemporary(picture.width / 2, picture.height / 2);
            Graphics.Blit(picture, small);
            for (var i = 1; i < BlurSteps; i++) small = Resize(small, 0.5f);
            for (var i = 1; i < BlurSteps - 1; i++) small = Resize(small, 2f);
            if (_blurred) _blurred.Release();
            _blurred = new RenderTexture(small.width, small.height, 0);
            Graphics.Blit(small, _blurred);
            RenderTexture.ReleaseTemporary(small);
            backdrop.texture = _blurred;
        }

        private static RenderTexture Resize(RenderTexture from, float scale)
        {
            var to = RenderTexture.GetTemporary((int)(from.width * scale), (int)(from.height * scale));
            Graphics.Blit(from, to);
            RenderTexture.ReleaseTemporary(from);
            return to;
        }

        private void Show(GameObject screen)
        {
            pause.gameObject.SetActive(screen == pause.gameObject);
            help.gameObject.SetActive(screen == help.gameObject);
            exit.gameObject.SetActive(screen == exit.gameObject);
        }

        public void Back()
        {
            if (_paused && !pause.gameObject.activeSelf) Show(pause.gameObject);
            else Close();
        }

        private void Close()
        {
            Hide();
            Time.timeScale = 1;
        }

        /// Leaves the time stopped, for a change of the scene.
        public static void HideForLoading()
        {
            if (_open) _instance.Hide();
        }

        private void Hide()
        {
            _open = _paused = false;
            _closedFrame = Time.frameCount;
            StopAllCoroutines();
            window.DOKill();
            window.gameObject.SetActive(false);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
