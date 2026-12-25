using System;
using DG.Tweening;
using Nava_sprint.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nava_sprint.UI
{
    /// A column of text options with one golden arrow: mouse, W S or arrows, E or Enter. Works while the game is paused.
    public class MenuList : MonoBehaviour
    {
        private static readonly Color ChosenColor = new Color(1f, 0.98f, 0.93f);
        private static readonly Color WaitingColor = new Color(0.72f, 0.64f, 0.5f);

        [SerializeField] private RectTransform[] rows;
        [SerializeField] private TextMeshProUGUI[] texts;
        [SerializeField] private RectTransform arrow;
        [SerializeField] private float chosenShift = 8f;
        [SerializeField] private bool tabs; // moving the arrow is already the choice, the mouse has to click

        private float _left;
        private int _enabledFrame;

        public event Action<int> Moved;
        public event Action<int> Chosen;

        public int Index { get; private set; }

        private void Awake() => _left = texts[0].rectTransform.anchoredPosition.x;

        // The key that opened the window must not press its first option
        private void OnEnable()
        {
            _enabledFrame = Time.frameCount;
            Select(0, true);
        }

        private void Update()
        {
            if (Time.frameCount == _enabledFrame || Loader.IsLoading) return;

            var mouse = Mouse.current;
            if (mouse != null)
            {
                var point = mouse.position.ReadValue();
                var over = Array.FindIndex(rows, row => RectTransformUtility.RectangleContainsScreenPoint(row, point));
                var clicked = mouse.leftButton.wasPressedThisFrame;
                if (over >= 0 && (clicked || !tabs && mouse.delta.ReadValue() != Vector2.zero)) Select(over);
                if (over >= 0 && clicked) { Choose(); return; }
            }

            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.wKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame) Select((Index + rows.Length - 1) % rows.Length);
            if (keys.sKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame) Select((Index + 1) % rows.Length);
            if (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) Choose();
        }

        private void Choose()
        {
            if (tabs) return;
            Sounds.Play(Sfx.Confirm);
            Chosen?.Invoke(Index);
        }

        public void Select(int index, bool atOnce = false)
        {
            if (index == Index && !atOnce) return;
            if (!atOnce) Sounds.Play(Sfx.Select);
            Index = index;
            var time = atOnce ? 0 : 0.18f;
            arrow.DOKill();
            arrow.DOAnchorPosY(rows[index].anchoredPosition.y, time).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
            for (var i = 0; i < rows.Length; i++)
            {
                texts[i].DOKill();
                texts[i].DOColor(i == index ? ChosenColor : WaitingColor, time).SetUpdate(true).SetLink(gameObject);
                texts[i].rectTransform.DOKill();
                texts[i].rectTransform.DOAnchorPosX(_left + (i == index ? chosenShift : 0), time).SetUpdate(true).SetLink(gameObject);
            }
            Moved?.Invoke(index);
        }
    }
}
