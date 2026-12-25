using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Nava_sprint.Audio;
using Nava_sprint.Cards;
using Nava_sprint.Inventory;
using Nava_sprint.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace Nava_sprint.Battle
{
    public class BattleView : MonoBehaviour
    {
        private const float TurnSeconds = 30f;
        private const float HurrySeconds = 10f;
        private const float EnemyStepSeconds = 0.45f;
        private const float DrawSeconds = 0.12f;
        private const float BoardScale = 0.76f;

        private static readonly Color Cream = new Color(0.95f, 0.89f, 0.78f);
        private static readonly Color Gold = new Color(0.95f, 0.76f, 0.36f);
        private static readonly Color Red = new Color(1f, 0.38f, 0.3f);
        private static readonly Color Green = new Color(0.55f, 0.9f, 0.45f);
        private static readonly Color SpentMana = new Color(0.22f, 0.2f, 0.22f, 0.9f);

        [Header("Field")]
        [SerializeField] private HandManager hand;
        [SerializeField] private InventoryCardView cardPrefab;
        [SerializeField] private Button[] playerFront; // five places from left to right
        [SerializeField] private Button[] playerBack;
        [SerializeField] private RectTransform[] enemyFront;
        [SerializeField] private RectTransform[] enemyBack;
        [SerializeField] private RectTransform effects;
        [SerializeField] private TextMeshProUGUI popupTemplate;

        [Header("Heroes")]
        [SerializeField] private Button playerHero;
        [SerializeField] private Button enemyHero;
        [SerializeField] private TextMeshProUGUI playerHealthText;
        [SerializeField] private TextMeshProUGUI enemyHealthText;
        [SerializeField] private TextMeshProUGUI enemyNameText;
        [SerializeField] private Image enemyPortrait;
        [SerializeField] private RectTransform[] enemyHand; // card backs
        [SerializeField] private TextMeshProUGUI enemyHandText;

        [Header("Controls")]
        [SerializeField] private Button endTurnButton;
        [SerializeField] private Button discardButton;
        [SerializeField] private Image[] manaCrystals;
        [SerializeField] private TextMeshProUGUI manaText;
        [SerializeField] private Image timerRing;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI turnText;
        [SerializeField] private RectTransform deckPile;
        [SerializeField] private TextMeshProUGUI deckCountText;

        [Header("Result")]
        [SerializeField] private GameObject resultWindow;
        [SerializeField] private CanvasGroup resultGroup;
        [SerializeField] private Transform resultPanel;
        [SerializeField] private TextMeshProUGUI resultText;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button deckButton;
        [SerializeField] private Button worldButton;
        [SerializeField] private InventoryView deckWindow;
        [SerializeField] private BattleHints hints;

        private readonly Dictionary<CardInstance, InventoryCardView> _views = new Dictionary<CardInstance, InventoryCardView>();
        // What is on screen now: the difference with the battle becomes flying numbers
        private readonly Dictionary<CardInstance, (int health, int damage)> _shown = new Dictionary<CardInstance, (int, int)>();
        private int _shownPlayerHealth = BattleState.MaxHeroHealth;
        private int _shownEnemyHealth = BattleState.MaxHeroHealth;

        private readonly System.Random _random = new System.Random();
        private IInventoryController _inventory;
        private BattleSession _session;
        private Toast _toast;
        private BattleState _battle;
        private CardInstance _selected;
        private float _timeLeft = TurnSeconds;
        private bool _busy;
        private (CardInstance attacker, CardInstance target)? _attack;
        private CardInstance _support;

        private bool PlayersTurn => _battle != null && _battle.Winner == null && _battle.Current == _battle.Player;
        private bool CanAct => PlayersTurn && !_busy;

        [Inject]
        public void Construct(IInventoryController inventory, BattleSession session, Toast toast)
        {
            _inventory = inventory;
            _session = session;
            _toast = toast;
        }

        private void Start()
        {
            for (var i = 0; i < BattleState.MaxLineSize; i++)
            {
                var slot = i;
                playerFront[i].onClick.AddListener(() => ClickSlot(Line.Front, slot));
                playerBack[i].onClick.AddListener(() => ClickSlot(Line.Back, slot));
            }
            playerHero.onClick.AddListener(() => ClickHero(true));
            enemyHero.onClick.AddListener(() => ClickHero(false));
            endTurnButton.onClick.AddListener(EndPlayerTurn);
            discardButton.onClick.AddListener(Discard);
            retryButton.onClick.AddListener(Restart);
            deckButton.onClick.AddListener(() => deckWindow.Open(Restart));
            worldButton.onClick.AddListener(() => Loader.Load(Loader.World, false));
            resultWindow.SetActive(false);
            endTurnButton.interactable = discardButton.interactable = false;

            enemyNameText.text = _session.EnemyName;
            if (_session.EnemyPortrait != null) enemyPortrait.sprite = _session.EnemyPortrait;

            if (_session.Battle == null)
            {
                var deck = _inventory.GetDeck().Select(card => card.Data).ToList();
                if (DeckRules.Validate(deck) != null)
                {
                    // Only when the Battle scene is opened directly: the world always asks for a deck first
                    deckWindow.Open(Restart);
                    return;
                }

                // The opponent mirrors the player's deck
                _session.Battle = new BattleState(deck, deck, _random);
            }
            _battle = _session.Battle;
            _shownPlayerHealth = _battle.Player.HeroHealth;
            _shownEnemyHealth = _battle.Enemy.HeroHealth;
            _battle.Attacked += (attacker, target) => _attack = (attacker, target);
            _battle.SupportPlayed += card => _support = card;
            Sounds.SetInside(true);
            Sounds.Play(Sfx.Shuffle);
            StartCoroutine(PlayersTurn ? StartPlayerTurn() : EnemyTurn());
        }

        private void Update()
        {
            if (!PlayersTurn) return;
            var before = Mathf.CeilToInt(_timeLeft);
            if (!_busy && !hints.IsOpen) _timeLeft = Mathf.Max(0, _timeLeft - Time.deltaTime);
            var seconds = Mathf.CeilToInt(_timeLeft);
            var hurry = _timeLeft <= HurrySeconds;
            timerText.text = seconds.ToString();
            timerText.color = hurry ? Red : Cream;
            timerRing.color = hurry ? Red : Color.white;
            timerRing.fillAmount = _timeLeft / TurnSeconds;
            if (hurry && seconds < before)
            {
                Punch(timerText.transform);
                Sounds.Play(Sfx.Tick);
            }
            if (_timeLeft <= 0) EndPlayerTurn();
        }

        private static void Restart() => Loader.Load(Loader.Battle, false);

        // ---------- input ----------

        private void Select(CardInstance card)
        {
            _selected = _selected == card ? null : card;
            _toast.Hide();
            UpdateSelection();
        }

        private void ClickCard(InventoryCardView view)
        {
            if (!CanAct) return;
            if (_battle.Weakener != null) ChooseUnitToWeaken(view.CardInstance);
            else if (_battle.Player.Hand.Contains(view.CardInstance)) Select(view.CardInstance);
            else ClickBoardCard(view.CardInstance);
        }

        private void ClickSlot(Line line, int slot)
        {
            if (!CanAct || _selected == null) return;

            if (!_battle.Player.Hand.Contains(_selected))
            {
                Act(_battle.MoveUnit(_selected, line, slot));
            }
            else if (_selected.Data.effect == CardData.CardEffect.Heal)
            {
                _toast.Show("Оберіть союзну картку або героя", true);
            }
            else
            {
                Act(_battle.PlayCard(_selected, line, null, slot));
            }
        }

        private void ClickBoardCard(CardInstance card)
        {
            var own = _battle.Player.Board.Contains(card);

            if (_selected == null || _selected == card)
            {
                if (own) Select(card);
            }
            else if (_battle.Player.Hand.Contains(_selected))
            {
                var targeted = _selected.Data.effect == CardData.CardEffect.Heal ||
                               _selected.Data.effect == CardData.CardEffect.Damage;
                if (targeted) Act(_battle.PlayCard(_selected, Line.Front, card));
                else if (own) ClickSlot(_battle.Player.Front.Contains(card) ? Line.Front : Line.Back, card.Slot);
            }
            else if (own && !BattleState.Heals(_selected))
            {
                Select(card);
            }
            else
            {
                Act(_battle.Attack(_selected, card));
            }
        }

        private void ClickHero(bool own)
        {
            if (!CanAct || _selected == null) return;

            if (_battle.Player.Hand.Contains(_selected))
            {
                if (own && _selected.Data.effect == CardData.CardEffect.Heal) Act(_battle.PlayCard(_selected, Line.Front));
            }
            else if (own == BattleState.Heals(_selected))
            {
                Act(_battle.Attack(_selected, null));
            }
        }

        private void DropHandCard(CardInstance card, Vector2 point)
        {
            if (!CanAct || _battle.Weakener != null || !_battle.Player.Hand.Contains(card)) return;
            if (_selected != card) Select(card);

            bool Over(Component c) => RectTransformUtility.RectangleContainsScreenPoint((RectTransform)c.transform, point);
            var target = _battle.Player.Board.Concat(_battle.Enemy.Board).FirstOrDefault(c => Over(_views[c]));
            var front = System.Array.FindIndex(playerFront, Over);
            var back = System.Array.FindIndex(playerBack, Over);
            if (target != null) ClickBoardCard(target);
            else if (Over(playerHero)) ClickHero(true);
            else if (front >= 0) ClickSlot(Line.Front, front);
            else if (back >= 0) ClickSlot(Line.Back, back);
        }

        // The weakening card is already on the field, nothing else can be done until its victim is chosen
        private void ChooseUnitToWeaken(CardInstance card)
        {
            if (_battle.ChooseUnitToWeaken(card) != null)
            {
                Sounds.Play(Sfx.Refuse);
                _views[card].GetComponent<CardMovement>().Shake();
                return;
            }
            Sounds.Play(Sfx.Magic);
            ClearSelection();
            StartCoroutine(AfterPlayerAction());
        }

        private void Discard()
        {
            if (!CanAct || _selected == null) return;
            Sounds.Play(Sfx.CardDiscard);
            Act(_battle.DiscardCard(_selected));
        }

        private void Act(string refusal)
        {
            if (refusal != null)
            {
                _toast.Show(refusal);
                Sounds.Play(Sfx.Refuse);
                _views[_selected].GetComponent<CardMovement>().Shake();
                if (refusal == BattleState.NotEnoughMana) FlashMana();
                return;
            }

            ClearSelection();
            StartCoroutine(AfterPlayerAction());
        }

        private void ClearSelection()
        {
            _selected = null;
            hints.Close();
            _toast.Hide();
            UpdateSelection();
        }

        // ---------- turns ----------

        private IEnumerator StartPlayerTurn()
        {
            _busy = true;
            _timeLeft = TurnSeconds;
            Announce("Ваш хід");
            yield return Present();
        }

        private IEnumerator AfterPlayerAction()
        {
            yield return Present();
            if (PlayersTurn && !_battle.HasActions())
            {
                yield return new WaitForSeconds(0.4f);
                EndPlayerTurn();
            }
        }

        private void EndPlayerTurn()
        {
            if (!CanAct) return;
            ClearSelection();
            _battle.EndTurn();
            StartCoroutine(EnemyTurn());
        }

        private IEnumerator EnemyTurn()
        {
            Announce("Хід суперника");
            timerText.text = "";
            timerRing.fillAmount = 0;
            yield return Present();
            yield return new WaitForSeconds(EnemyStepSeconds);
            while (EnemyAi.Step(_battle, AiStyle.Of(_session.EnemyCharacter), _random))
            {
                yield return Present();
                yield return new WaitForSeconds(EnemyStepSeconds);
            }
            if (_battle.Winner != null) yield break;

            var fullHand = _battle.Player.Hand.Count >= BattleState.MaxHand;
            _battle.EndTurn();
            yield return StartPlayerTurn();
            if (fullHand) _toast.Show($"На руці {BattleState.MaxHand} карт, тому мана не відновилась. Скиньте картку");
        }

        private void Announce(string text)
        {
            turnText.text = text;
            Sounds.Play(Sfx.Turn);
            Punch(turnText.transform);
            _toast.Show(text);
        }

        // ---------- drawing ----------

        /// Plays the last action and brings the screen in line with the battle.
        private IEnumerator Present()
        {
            _busy = true;
            endTurnButton.interactable = false;

            if (_support != null) yield return ShowSupport(_support);
            if (_attack is (var attacker, var target)) yield return Lunge(attacker, target);
            _support = null;
            _attack = null;

            ShowHero(_battle.Player.HeroHealth, ref _shownPlayerHealth, playerHealthText, playerHero.transform);
            ShowHero(_battle.Enemy.HeroHealth, ref _shownEnemyHealth, enemyHealthText, enemyHero.transform);
            ShowMana();
            ShowEnemyHand();
            RemoveGoneCards();
            PlaceLine(_battle.Player.Front, i => playerFront[i].transform);
            PlaceLine(_battle.Player.Back, i => playerBack[i].transform);
            PlaceLine(_battle.Enemy.Front, i => enemyFront[i]);
            PlaceLine(_battle.Enemy.Back, i => enemyBack[i]);

            foreach (var card in _battle.Player.Hand.Where(card => !_views.ContainsKey(card)).ToList())
            {
                var view = hand.AddCardToHand(card, deckPile);
                Register(view);
                view.GetComponent<CardMovement>().OnDropped += point => DropHandCard(card, point);
                Sounds.Play(Sfx.CardDraw);
                yield return new WaitForSeconds(DrawSeconds);
            }
            deckCountText.text = _battle.Player.Deck.Count.ToString();

            UpdateSelection();
            _busy = false;
            endTurnButton.interactable = PlayersTurn;
            if (_battle.Winner != null) StartCoroutine(ShowResult());
            else if (_battle.Weakener != null) _toast.Show(BattleState.ChooseUnit, true);
            else if (PlayersTurn) hints.Check(_battle);
        }

        private void Register(InventoryCardView view)
        {
            view.OnCardClicked += ClickCard;
            _views[view.CardInstance] = view;
            _shown[view.CardInstance] = (view.CardInstance.CurrentHealth, view.CardInstance.CurrentDamage);
        }

        // The opponent's cards appear from their hand
        private InventoryCardView ViewOf(CardInstance card)
        {
            if (_views.TryGetValue(card, out var view)) return view;
            view = Instantiate(cardPrefab, enemyHandText.transform.position, Quaternion.identity, effects);
            view.Initialize(card);
            view.transform.localScale = Vector3.one * 0.4f;
            Register(view);
            return view;
        }

        private void PlaceLine(IEnumerable<CardInstance> cards, System.Func<int, Transform> slotAt)
        {
            foreach (var card in cards)
            {
                var view = ViewOf(card);
                ShowStats(view);
                view.SetDimmed(card.HasAttacked && _battle.Current.Board.Contains(card));
                var slot = slotAt(card.Slot);
                if (view.transform.parent == slot) continue;

                var movedOnField = !view.GetComponent<CardMovement>().enabled;
                Sounds.Play(movedOnField ? Sfx.CardSlide : Sfx.CardPlace);
                var movement = view.GetComponent<CardMovement>();
                hand.Remove(view.gameObject);
                movement.enabled = false;
                view.transform.SetParent(slot, true);
                movement.MoveTo(Vector3.zero, 0, BoardScale);
            }
        }

        private void ShowStats(InventoryCardView view)
        {
            var card = view.CardInstance;
            var (health, damage) = _shown[card];
            view.UpdateCardView();
            var place = view.transform.position;
            if (card.CurrentHealth != health) Popup(place, card.CurrentHealth - health, "");
            if (card.CurrentHealth > health) Sounds.Play(Sfx.Heal);
            if (card.CurrentDamage != damage) Popup(place, card.CurrentDamage - damage, " до атаки");
            if (card.CurrentHealth < health) view.GetComponent<CardMovement>().Shake();
            _shown[card] = (card.CurrentHealth, card.CurrentDamage);
        }

        private void RemoveGoneCards()
        {
            var alive = _battle.Player.Hand.Concat(_battle.Player.Board).Concat(_battle.Enemy.Board).ToHashSet();
            foreach (var card in _views.Keys.Where(card => !alive.Contains(card)).ToList())
            {
                var view = _views[card];
                if (card.CurrentHealth < _shown[card].health) Popup(view.transform.position, card.CurrentHealth - _shown[card].health, "");
                if (!card.IsAlive) Sounds.Play(Sfx.Destroyed);
                Forget(card, effects);
                Vanish(view, card.IsAlive ? deckPile.position : view.transform.position, 0.3f);
            }
        }

        private void Forget(CardInstance card, Transform newParent)
        {
            var view = _views[card];
            view.GetComponent<CardMovement>().enabled = false;
            hand.Remove(view.gameObject);
            view.transform.SetParent(newParent, true);
            view.transform.DOKill();
            _views.Remove(card);
            _shown.Remove(card);
        }

        private static void Vanish(InventoryCardView view, Vector3 to, float scale)
        {
            var group = view.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            DOTween.Sequence().SetLink(view.gameObject)
                .Append(view.transform.DOMove(to, 0.45f).SetEase(Ease.InQuad))
                .Join(view.transform.DOScale(scale, 0.45f).SetEase(Ease.InBack))
                .Join(view.transform.DOLocalRotate(new Vector3(0, 0, -18), 0.45f))
                .Join(group.DOFade(0, 0.45f).SetEase(Ease.InQuad))
                .OnComplete(() => Destroy(view.gameObject));
        }

        private IEnumerator ShowSupport(CardInstance card)
        {
            var view = ViewOf(card);
            Forget(card, effects);
            Sounds.Play(Sfx.Magic);
            yield return DOTween.Sequence().SetLink(view.gameObject)
                .Append(view.transform.DOLocalMove(Vector3.zero, 0.35f).SetEase(Ease.OutCubic))
                .Join(view.transform.DOLocalRotate(Vector3.zero, 0.35f))
                .Join(view.transform.DOScale(1.7f, 0.35f).SetEase(Ease.OutBack))
                .AppendInterval(0.45f)
                .WaitForCompletion();
            Vanish(view, view.transform.position, 2.1f);
        }

        // Stops at the hit: the numbers appear while the card returns
        private IEnumerator Lunge(CardInstance attacker, CardInstance target)
        {
            var view = _views[attacker].transform;
            var slot = view.parent;
            var hero = _battle.Player.Board.Contains(attacker) == BattleState.Heals(attacker) ? playerHero : enemyHero;
            var goal = target != null ? _views[target].transform.position : hero.transform.position;
            view.SetParent(effects, true); // above every other card
            yield return DOTween.Sequence().SetLink(view.gameObject)
                .Append(view.DOMove(Vector3.LerpUnclamped(view.position, goal, -0.08f), 0.12f).SetEase(Ease.OutQuad))
                .Append(view.DOMove(Vector3.Lerp(view.position, goal, 0.75f), 0.16f).SetEase(Ease.InQuad))
                .WaitForCompletion();
            if (!BattleState.Heals(attacker)) Sounds.Play(target != null ? Sfx.Hit : Sfx.HitHero);
            view.SetParent(slot, true);
            view.GetComponent<CardMovement>().MoveTo(Vector3.zero, 0, BoardScale, 0.3f);
        }

        private void ShowHero(int health, ref int shown, TextMeshProUGUI text, Transform hero)
        {
            text.text = health.ToString();
            if (health == shown) return;
            Popup(hero.position, health - shown, "");
            if (health > shown) Sounds.Play(Sfx.Heal);
            Punch(text.transform.parent);
            if (health < shown)
            {
                hero.DOComplete();
                hero.DOShakePosition(0.4f, 14f, 25).SetLink(hero.gameObject);
            }
            shown = health;
        }

        private void ShowMana()
        {
            for (var i = 0; i < manaCrystals.Length; i++)
            {
                manaCrystals[i].DOKill();
                manaCrystals[i].DOColor(i < _battle.Player.Mana ? Color.white : SpentMana, 0.25f).SetLink(gameObject);
            }
            var text = $"{_battle.Player.Mana} / {BattleState.MaxMana}";
            if (manaText.text != text) Punch(manaText.transform);
            manaText.text = text;
        }

        private void FlashMana()
        {
            manaText.DOKill();
            manaText.color = Red;
            manaText.DOColor(Cream, 0.8f).SetLink(gameObject);
            Punch(manaText.transform);
        }

        private void ShowEnemyHand()
        {
            var count = _battle.Enemy.Hand.Count;
            enemyHandText.text = $"Карт на руці: {count}";
            for (var i = 0; i < enemyHand.Length; i++)
            {
                enemyHand[i].gameObject.SetActive(i < count);
                var offset = i - (count - 1) / 2f;
                enemyHand[i].DOKill();
                enemyHand[i].DOAnchorPos(new Vector2(offset * 24f, -Mathf.Abs(offset) * 2.5f), 0.3f).SetLink(gameObject);
                enemyHand[i].DOLocalRotate(new Vector3(0, 0, -offset * 4f), 0.3f).SetLink(gameObject);
            }
        }

        private void Popup(Vector3 place, int change, string suffix)
        {
            var popup = Instantiate(popupTemplate, place, Quaternion.identity, effects);
            popup.gameObject.SetActive(true);
            popup.text = $"{(change > 0 ? "+" : "")}{change}{suffix}";
            popup.color = change > 0 ? Green : Red;
            // Two numbers on one card must not cover each other
            if (suffix != "") { popup.fontSize *= 0.55f; popup.rectTransform.anchoredPosition += new Vector2(0, -45); }
            popup.transform.localScale = Vector3.one * 0.4f;
            DOTween.Sequence().SetLink(popup.gameObject)
                .Append(popup.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack))
                .Join(popup.rectTransform.DOAnchorPosY(popup.rectTransform.anchoredPosition.y + 60, 0.9f).SetEase(Ease.OutCubic))
                .Append(popup.DOFade(0, 0.3f))
                .OnComplete(() => Destroy(popup.gameObject));
        }

        private static void Punch(Transform target)
        {
            target.DOComplete();
            target.DOPunchScale(Vector3.one * 0.22f, 0.35f, 6).SetLink(target.gameObject);
        }

        private void UpdateSelection()
        {
            foreach (var pair in _views)
                pair.Value.GetComponent<CardMovement>().SetGlow(pair.Key == _selected || _battle.Weakener != null && _battle.CanBeWeakened(pair.Key));
            discardButton.interactable = PlayersTurn && _selected != null && _battle.Player.Hand.Contains(_selected);
        }

        private IEnumerator ShowResult()
        {
            var won = _battle.Winner == _battle.Player;
            _session.LastBattleWon = won;
            _session.Battle = null;
            _session.HintsOff = true;
            turnText.text = "Бій завершено";
            yield return new WaitForSeconds(1f);

            Sounds.Play(won ? Sfx.Victory : Sfx.Defeat);
            resultText.text = won ? "Перемога!" : "Поразка";
            resultText.color = won ? Gold : Red;
            retryButton.gameObject.SetActive(!won);
            deckButton.gameObject.SetActive(!won);
            resultWindow.SetActive(true);
            resultGroup.alpha = 0;
            resultGroup.DOFade(1, 0.35f).SetLink(gameObject);
            resultPanel.localScale = Vector3.one * 0.7f;
            resultPanel.DOScale(1, 0.5f).SetEase(Ease.OutBack).SetLink(gameObject);
        }
    }
}
