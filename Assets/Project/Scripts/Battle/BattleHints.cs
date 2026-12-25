using System;
using System.Linq;
using DG.Tweening;
using Nava_sprint.Audio;
using Nava_sprint.Cards;
using Nava_sprint.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Zenject;

namespace Nava_sprint.Battle
{
    /// Teaches in the first battle: every hint comes once, when it starts to make sense, next to what it is about.
    public class BattleHints : MonoBehaviour
    {
        public enum Spot { Goal, Mana, Hand, Own, Enemy, EndTurn, Discard }

        [Serializable]
        private struct Place
        {
            public Spot spot;
            public RectTransform target; // gets the golden frame
            public Vector2 panel;
        }

        private class Hint
        {
            public Spot Spot;
            public string Title;
            public string Text;
            public Func<BattleState, bool> When;
        }

        private static readonly Hint[] Hints =
        {
            new Hint { Spot = Spot.Goal, Title = "Мета", When = b => true,
                Text = "Знизь здоров'я ворожого героя з 10 до нуля раніше, ніж він твоє." },
            new Hint { Spot = Spot.Mana, Title = "Мана", When = b => true,
                Text = "Мана потрібна на все. Скільки коштує картка, видно на її синьому кристалі. Щоходу приходить ще 2 мани." },
            new Hint { Spot = Spot.Discard, Title = "Повна рука", When = b => b.Current.Hand.Count >= BattleState.MaxHand,
                Text = "Коли на руці 8 карт, нова мана не приходить. Зіграй картку або обери зайву і скинь її." },
            new Hint { Spot = Spot.Hand, Title = "Зіграй картку", When = b => CanPlayToField(b) && !b.Current.Board.Any(),
                Text = "Натисни картку в руці, потім місце на полі. Або просто перетягни її. Перша лінія б'ється і приймає удари, друга стоїть за нею." },
            new Hint { Spot = Spot.Own, Title = "Не та лінія", When = b => b.Current.Mana > 0 && b.Current.HasRoom(Line.Front) &&
                    b.Current.Back.Any(c => c.CanMove && c.RangeType == CardData.RangeType.Melee),
                Text = "Ближня картка б'є лише з першої лінії. Натисни її, потім місце на першій лінії. Перехід коштує 1 ману." },
            new Hint { Spot = Spot.Goal, Title = "Шлях відкрито", When = b => !b.Opponent.Board.Any() && CanAttack(b, null),
                Text = "У ворога порожньо на полі, тож можна бити героя. Натисни свою картку, потім його портрет. Атака коштує 1 ману." },
            new Hint { Spot = Spot.Enemy, Title = "Атака", When = b => b.Opponent.Board.Any(t => CanAttack(b, t)),
                Text = "Натисни свою картку, потім ворожу. Атака коштує 1 ману, кожна картка б'є раз за хід. Дальні дістають і до другої лінії." },
            new Hint { Spot = Spot.Hand, Title = "Підтримка", When = b => b.Current.Hand.Any(c => c.CardType == CardData.CardType.Support &&
                    c.CurrentManaCost <= b.Current.Mana) && b.Current.Board.Any() && b.Opponent.Board.Any(),
                Text = "Картка підтримки діє один раз і не займає місця. Зцілення наведи на свою картку або героя, Блискавку на ворожу картку." },
            new Hint { Spot = Spot.EndTurn, Title = "Кінець ходу", When = b => b.Current.Board.Any(),
                Text = "Зробив усе, що хотів? Заверши хід. Невитрачена мана лишиться. Усі правила є в довідці, вона на паузі: Esc." },
        };

        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI text;
        [SerializeField] private RectTransform frame;
        [SerializeField] private Button next;
        [SerializeField] private Button noHints;
        [SerializeField] private Place[] places;

        private BattleSession _session;
        private BattleState _battle;

        /// The turn timer waits while a hint is being read.
        public bool IsOpen { get; private set; }

        [Inject]
        public void Construct(BattleSession session) => _session = session;

        private void Awake()
        {
            panel.gameObject.SetActive(false);
            frame.gameObject.SetActive(false);
            next.onClick.AddListener(Next);
            noHints.onClick.AddListener(() =>
            {
                _session.HintsOff = true;
                Close();
            });
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (IsOpen && !GameMenu.IsOpen && keys != null && (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame)) Next();
        }

        private void Next()
        {
            Sounds.Play(Sfx.Confirm);
            Close();
            Check(_battle);
        }

        /// Call when the player is free to act.
        public void Check(BattleState battle)
        {
            _battle = battle;
            if (_session.HintsOff || IsOpen) return;
            var hint = Array.Find(Hints, h => !_session.SeenHints.Contains(h.Title) && h.When(battle));
            if (hint == null) return;

            _session.SeenHints.Add(hint.Title);
            IsOpen = true;
            title.text = hint.Title;
            text.text = hint.Text;
            var place = Array.Find(places, p => p.spot == hint.Spot);
            ((RectTransform)panel.transform).anchoredPosition = place.panel;
            panel.gameObject.SetActive(true);
            panel.alpha = 0;
            panel.DOFade(1, 0.25f).SetLink(gameObject);

            frame.gameObject.SetActive(true);
            frame.position = place.target.TransformPoint(place.target.rect.center);
            frame.sizeDelta = place.target.rect.size + Vector2.one * 24;
            frame.localScale = Vector3.one;
            frame.DOScale(1.02f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
        }

        public void Close()
        {
            IsOpen = false;
            panel.DOKill();
            frame.DOKill();
            panel.gameObject.SetActive(false);
            frame.gameObject.SetActive(false);
        }

        private static bool CanPlayToField(BattleState battle) => battle.Current.Hand.Any(c =>
            c.CardType != CardData.CardType.Support && c.CurrentManaCost <= battle.Current.Mana);

        private static bool CanAttack(BattleState battle, CardInstance target) => battle.Current.Board.Any(c =>
            !BattleState.Heals(c) && battle.CheckAttack(c, target) == null);
    }
}
