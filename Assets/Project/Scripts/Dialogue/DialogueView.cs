using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Nava_sprint.Audio;
using Nava_sprint.Battle;
using Nava_sprint.UI;
using Nava_sprint.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Zenject;

namespace Nava_sprint.Dialogue
{
    /// Text over a darkened side of the frame: what was said, a burning line of time and the answers.
    public class DialogueView : MonoBehaviour
    {
        private const float AnswerSeconds = 30f;
        private const float HurrySeconds = 8f;
        private const float HeroPause = 0.9f;
        private const float LastLineSeconds = 2.2f;

        private static readonly Color Gold = new Color(0.83f, 0.68f, 0.36f);
        private static readonly Color Red = new Color(0.86f, 0.3f, 0.26f);
        private static readonly Color Chosen = new Color(1f, 0.98f, 0.93f);
        private static readonly Color Waiting = new Color(0.72f, 0.64f, 0.5f);

        [SerializeField] private CanvasGroup window;
        [SerializeField] private TextMeshProUGUI history;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI remarkText;
        [SerializeField] private TextMeshProUGUI speechText;

        [Header("Answers")]
        [SerializeField] private CanvasGroup answersGroup;
        [SerializeField] private RectTransform fuse; // the line that burns down
        [SerializeField] private Image fuseLine;
        [SerializeField] private RectTransform spark;
        [SerializeField] private TextMeshProUGUI secondsText;
        [SerializeField] private RectTransform[] rows;
        [SerializeField] private TextMeshProUGUI[] rowTexts;
        [SerializeField] private Image[] battleIcons;
        [SerializeField] private RectTransform arrow;
        [SerializeField] private float chosenShift = 7f;

        [SerializeField] private DialogueData.Voice heroVoice;

        private BattleSession _session;
        private DialogueData _data;
        private TalkCandle _candle;
        private List<DialogueData.Answer> _answers;
        private int _selected;
        private bool _confirmed;
        private float _textLeft;
        private float _rowsLeft;
        private float _fuseWidth;
        private int _silences;

        public bool IsOpen { get; private set; }

        [Inject]
        public void Construct(BattleSession session) => _session = session;

        private void Awake()
        {
            _rowsLeft = rowTexts[0].rectTransform.anchoredPosition.x;
            _fuseWidth = fuse.sizeDelta.x;
            window.alpha = 0;
            window.gameObject.SetActive(false);
        }

        /// speak starts and stops the gestures. closed gets true when the hero has chosen a battle.
        public void Open(DialogueData data, string firstLine, TalkCandle candle, Action<bool> speak, Action<bool> closed)
        {
            _data = data;
            _candle = candle;
            IsOpen = true;
            history.text = nameText.text = remarkText.text = speechText.text = "";
            answersGroup.alpha = 0;
            window.gameObject.SetActive(true);
            window.DOKill();
            window.DOFade(1, 0.6f).SetDelay(0.5f).SetLink(gameObject);
            StartCoroutine(Talk(data.Find(firstLine), speak, closed));
        }

        private IEnumerator Talk(DialogueData.Line line, Action<bool> speak, Action<bool> closed)
        {
            yield return new WaitForSeconds(0.9f); // the camera is flying
            var question = line;
            while (true)
            {
                speak(true);
                yield return Say(line);
                speak(false);
                if (line.ends || line.battle) break;

                _answers = _data.AnswersTo(question, _session.UsedAnswers);
                yield return Choose();
                if (!_confirmed)
                {
                    Remember(null);
                    line = _data.timeouts[_silences++ % _data.timeouts.Length];
                    continue;
                }

                var answer = _answers[_selected];
                _session.UsedAnswers.Add(_data.Key(answer));
                Remember(answer.text);
                yield return Mumble(heroVoice, HeroPause);
                question = line = _data.Find(answer.next);
            }

            yield return WaitOrSkip(LastLineSeconds);
            _candle.SetLevel(1);
            window.DOKill();
            window.DOFade(0, 0.35f).SetLink(gameObject).OnComplete(() => window.gameObject.SetActive(false));
            IsOpen = false;
            closed(line.battle);
        }

        // ---------- speech ----------

        private IEnumerator Say(DialogueData.Line line)
        {
            nameText.text = _data.speaker;
            remarkText.text = line.remark;
            remarkText.gameObject.SetActive(!string.IsNullOrEmpty(line.remark));
            speechText.text = line.text;
            speechText.maxVisibleCharacters = 0;
            yield return null;

            var voice = _data.voice;
            var letters = speechText.textInfo.characterCount;
            var shown = 0f;
            var nextSyllable = 0f;
            while (shown < letters && !Pressed())
            {
                shown += Time.deltaTime * voice.lettersPerSecond * Pause(shown);
                speechText.maxVisibleCharacters = (int)shown;
                if (Time.time >= nextSyllable && Pause(shown) == 1)
                {
                    nextSyllable = Time.time + 1 / voice.syllablesPerSecond;
                    Sounds.Play(voice.syllables, voice.volume, voice.pitch, voice.pitchSpread);
                }
                yield return null;
            }
            speechText.maxVisibleCharacters = int.MaxValue;
            yield return null;
        }

        // The voice takes a breath at the end of a sentence
        private float Pause(float shown)
        {
            var i = (int)shown - 1;
            if (i < 0 || i >= speechText.textInfo.characterCount) return 1;
            var letter = speechText.textInfo.characterInfo[i].character;
            return letter is '.' or '?' or '!' or '…' ? 0.09f : letter == ',' ? 0.25f : 1;
        }

        private static IEnumerator Mumble(DialogueData.Voice voice, float seconds)
        {
            for (var t = 0f; t < seconds * 0.7f; t += 1 / voice.syllablesPerSecond)
            {
                Sounds.Play(voice.syllables, voice.volume, voice.pitch, voice.pitchSpread);
                yield return new WaitForSeconds(1 / voice.syllablesPerSecond);
            }
            yield return new WaitForSeconds(seconds * 0.3f);
        }

        private static IEnumerator WaitOrSkip(float seconds)
        {
            for (; seconds > 0 && !Pressed(); seconds -= Time.deltaTime) yield return null;
        }

        // The previous exchange stays above the new line, faded
        private void Remember(string answer)
        {
            var text = $"<color=#D4AE5C><size=115%>{_data.speaker}</size></color>\n";
            if (remarkText.gameObject.activeSelf) text += $"<i><color=#DCC99A>{remarkText.text}</color></i>\n";
            text += speechText.text;
            if (answer != null) text += $"\n<color=#D4AE5C>Деян</color>\n{answer}";
            history.text = text;
            nameText.text = remarkText.text = speechText.text = "";
        }

        // ---------- answers ----------

        private IEnumerator Choose()
        {
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i].gameObject.SetActive(i < _answers.Count);
                if (i >= _answers.Count) continue;
                rowTexts[i].text = _answers[i].text;
                rowTexts[i].ForceMeshUpdate();
                battleIcons[i].gameObject.SetActive(_data.Find(_answers[i].next).battle);
                battleIcons[i].rectTransform.anchoredPosition = new Vector2(_rowsLeft + rowTexts[i].preferredWidth + 34, 0);
            }
            _confirmed = false;
            Select(0, true);
            answersGroup.DOKill();
            answersGroup.DOFade(1, 0.3f).SetLink(gameObject);

            var left = AnswerSeconds;
            var shown = -1;
            while (left > 0 && !_confirmed)
            {
                left -= Time.deltaTime;
                Burn(Mathf.Clamp01(left / AnswerSeconds));
                var seconds = Mathf.CeilToInt(Mathf.Max(0, left));
                var hurry = seconds <= HurrySeconds;
                fuseLine.color = secondsText.color = hurry ? Red : Gold;
                secondsText.text = seconds.ToString();
                if (hurry && seconds != shown && seconds > 0) Sounds.Play(Sfx.Tick);
                shown = seconds;
                ReadInput();
                yield return null;
            }

            answersGroup.DOKill();
            answersGroup.DOFade(0, 0.2f).SetLink(gameObject);
            if (_confirmed)
            {
                Sounds.Play(Sfx.Confirm);
                _candle.SetLevel(1);
            }
            else
            {
                Sounds.Play(Sfx.CandleOut);
                _candle.SetLevel(0);
                yield return new WaitForSeconds(0.6f);
                _candle.SetLevel(1);
            }
        }

        private void Burn(float left)
        {
            fuse.sizeDelta = new Vector2(_fuseWidth * left, fuse.sizeDelta.y);
            spark.anchoredPosition = new Vector2(fuse.anchoredPosition.x + _fuseWidth * left, spark.anchoredPosition.y);
            spark.localScale = Vector3.one * (0.9f + 0.25f * Mathf.PerlinNoise(Time.time * 9, 0));
            _candle.SetLevel(Mathf.Max(0.01f, left));
        }

        private void ReadInput()
        {
            if (GameMenu.IsOpen) return;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var point = mouse.position.ReadValue();
                var over = Array.FindIndex(rows, row => row.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(row, point));
                if (over >= 0 && mouse.delta.ReadValue() != Vector2.zero) Select(over);
                if (over >= 0 && mouse.leftButton.wasPressedThisFrame) { Select(over); _confirmed = true; }
            }

            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.wKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame) Select((_selected + _answers.Count - 1) % _answers.Count);
            if (keys.sKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame) Select((_selected + 1) % _answers.Count);
            if (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) _confirmed = true;
            for (var i = 0; i < _answers.Count; i++)
            {
                if (!keys[Key.Digit1 + i].wasPressedThisFrame) continue;
                Select(i);
                _confirmed = true;
            }
        }

        private void Select(int index, bool atOnce = false)
        {
            if (index == _selected && !atOnce) return;
            if (!atOnce) Sounds.Play(Sfx.Select);
            _selected = index;
            var time = atOnce ? 0 : 0.18f;
            arrow.DOKill();
            arrow.DOAnchorPosY(rows[index].anchoredPosition.y, time).SetEase(Ease.OutCubic).SetLink(gameObject);
            for (var i = 0; i < _answers.Count; i++)
            {
                rowTexts[i].DOKill();
                rowTexts[i].DOColor(i == index ? Chosen : Waiting, time).SetLink(gameObject);
                rowTexts[i].rectTransform.DOKill();
                rowTexts[i].rectTransform.DOAnchorPosX(_rowsLeft + (i == index ? chosenShift : 0), time).SetLink(gameObject);
            }
        }

        private static bool Pressed() => !GameMenu.IsOpen &&
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame ||
             Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame));
    }
}
