using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Nava_sprint.Cards;
using Nava_sprint.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Zenject;

namespace Nava_sprint.Battle
{
    public class BattleView : MonoBehaviour
    {
        private const float TurnSeconds = 30f;
        private const float EnemyStepSeconds = 0.8f;

        [Header("Field")]
        [SerializeField] private HandManager hand;
        [SerializeField] private InventoryCardView boardCardPrefab;
        [SerializeField] private Button playerFront;
        [SerializeField] private Button playerBack;
        [SerializeField] private Transform enemyFront;
        [SerializeField] private Transform enemyBack;
        [SerializeField] private Button playerHero;
        [SerializeField] private Button enemyHero;

        [Header("Controls")]
        [SerializeField] private Button endTurnButton;
        [SerializeField] private Button discardButton;
        [SerializeField] private TextMeshProUGUI playerHeroText;
        [SerializeField] private TextMeshProUGUI enemyHeroText;
        [SerializeField] private TextMeshProUGUI manaText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI messageText;

        [Header("Result")]
        [SerializeField] private GameObject resultWindow;
        [SerializeField] private TextMeshProUGUI resultText;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button deckButton;
        [SerializeField] private Button worldButton;
        [SerializeField] private InventoryView deckWindow;

        private readonly Dictionary<CardInstance, InventoryCardView> _boardViews = new Dictionary<CardInstance, InventoryCardView>();

        private IInventoryController _inventory;
        private BattleSession _session;
        private BattleState _battle;
        private CardInstance _selected;
        private Line _pendingLine;
        private bool _choosingUnitToWeaken;
        private float _timeLeft;

        private bool PlayersTurn => _battle != null && _battle.Winner == null && _battle.Current == _battle.Player;

        [Inject]
        public void Construct(IInventoryController inventory, BattleSession session)
        {
            _inventory = inventory;
            _session = session;
        }

        private void Start()
        {
            playerFront.onClick.AddListener(() => ClickLine(Line.Front));
            playerBack.onClick.AddListener(() => ClickLine(Line.Back));
            playerHero.onClick.AddListener(() => ClickHero(true));
            enemyHero.onClick.AddListener(() => ClickHero(false));
            endTurnButton.onClick.AddListener(EndPlayerTurn);
            discardButton.onClick.AddListener(() => Act(_battle.DiscardCard(_selected)));
            retryButton.onClick.AddListener(Restart);
            deckButton.onClick.AddListener(() => deckWindow.Open(Restart));
            worldButton.onClick.AddListener(() => SceneManager.LoadScene("MainGame"));
            resultWindow.SetActive(false);
            endTurnButton.interactable = discardButton.interactable = false;

            var deck = _inventory.GetDeck().Select(card => card.Data).ToList();
            if (DeckRules.Validate(deck) != null)
            {
                // Only when the Battle scene is opened directly: the world always asks for a deck first
                deckWindow.Open(Restart);
                return;
            }

            // The opponent mirrors the player's deck
            _battle = new BattleState(deck, deck, new System.Random());
            _timeLeft = TurnSeconds;
            Refresh();
            Say("Ваш хід");
        }

        private void Update()
        {
            if (!PlayersTurn) return;
            _timeLeft -= Time.deltaTime;
            timerText.text = Mathf.CeilToInt(Mathf.Max(0, _timeLeft)).ToString();
            if (_timeLeft <= 0) EndPlayerTurn();
        }

        private static void Restart() => SceneManager.LoadScene("Battle");

        private void Say(string text) => messageText.text = text;

        // ---------- input ----------

        private void Select(CardInstance card)
        {
            _selected = _selected == card ? null : card;
            _choosingUnitToWeaken = false;
            Say("");
            UpdateSelection();
        }

        private void ClickHandCard(InventoryCardView view)
        {
            // A drop can play the card in the same frame as the click
            if (PlayersTurn && _battle.Player.Hand.Contains(view.CardInstance)) Select(view.CardInstance);
        }

        private void ClickLine(Line line)
        {
            if (!PlayersTurn || _selected == null) return;

            if (!_battle.Player.Hand.Contains(_selected))
            {
                Act(_battle.MoveUnit(_selected, line));
            }
            else if (_selected.Data.effect == CardData.CardEffect.Heal)
            {
                Say("Оберіть союзну картку або героя");
            }
            else if (_battle.NeedsUnitTarget(_selected) && _selected.CurrentManaCost <= _battle.Player.Mana &&
                     _battle.Player.HasRoom(line))
            {
                _pendingLine = line;
                _choosingUnitToWeaken = true;
                Say("Оберіть ворожого юніта, якому зменшити атаку");
            }
            else
            {
                Act(_battle.PlayCard(_selected, line));
            }
        }

        private void ClickBoardCard(InventoryCardView view)
        {
            if (!PlayersTurn) return;
            var card = view.CardInstance;
            var own = _battle.Player.Board.Contains(card);

            if (_selected == null || _selected == card)
            {
                if (own) Select(card);
            }
            else if (_battle.Player.Hand.Contains(_selected))
            {
                var targeted = _selected.Data.effect == CardData.CardEffect.Heal ||
                               _selected.Data.effect == CardData.CardEffect.Damage;
                if (targeted || _choosingUnitToWeaken) Act(_battle.PlayCard(_selected, _pendingLine, card));
                else if (own) ClickLine(_battle.Player.Front.Contains(card) ? Line.Front : Line.Back);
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
            if (!PlayersTurn || _selected == null) return;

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
            if (!PlayersTurn || !_battle.Player.Hand.Contains(card)) return;
            if (_selected != card) Select(card);

            bool Over(Component c) => RectTransformUtility.RectangleContainsScreenPoint((RectTransform)c.transform, point);
            var target = _boardViews.Values.FirstOrDefault(Over);
            if (target != null) ClickBoardCard(target);
            else if (Over(playerHero)) ClickHero(true);
            else if (Over(playerFront)) ClickLine(Line.Front);
            else if (Over(playerBack)) ClickLine(Line.Back);
        }

        private void Act(string refusal)
        {
            if (refusal != null)
            {
                Say(refusal);
                return;
            }

            ClearSelection();
            Refresh();
            if (_battle.Winner == null && !_battle.HasActions()) EndPlayerTurn();
        }

        private void ClearSelection()
        {
            _selected = null;
            _choosingUnitToWeaken = false;
            Say("");
        }

        // ---------- turns ----------

        private void EndPlayerTurn()
        {
            if (!PlayersTurn) return;
            ClearSelection();
            _battle.EndTurn();
            Refresh();
            StartCoroutine(EnemyTurn());
        }

        private IEnumerator EnemyTurn()
        {
            Say("Хід суперника");
            timerText.text = "";
            yield return new WaitForSeconds(EnemyStepSeconds);
            while (EnemyAi.Step(_battle))
            {
                Refresh();
                yield return new WaitForSeconds(EnemyStepSeconds);
            }
            if (_battle.Winner != null) yield break;

            _battle.EndTurn();
            _timeLeft = TurnSeconds;
            Refresh();
            Say("Ваш хід");
        }

        // ---------- drawing ----------

        private void Refresh()
        {
            foreach (var view in _boardViews.Values) Destroy(view.gameObject);
            _boardViews.Clear();
            DrawLine(_battle.Player.Front, playerFront.transform);
            DrawLine(_battle.Player.Back, playerBack.transform);
            DrawLine(_battle.Enemy.Front, enemyFront);
            DrawLine(_battle.Enemy.Back, enemyBack);

            hand.Clear();
            foreach (var card in _battle.Player.Hand)
            {
                var view = hand.AddCardToHand(card);
                view.OnCardClicked += ClickHandCard;
                view.GetComponent<CardMovement>().OnDropped += point => DropHandCard(card, point);
            }

            playerHeroText.text = $"Ви\n{_battle.Player.HeroHealth}/{BattleState.MaxHeroHealth}";
            enemyHeroText.text = $"{_session.EnemyName}\n{_battle.Enemy.HeroHealth}/{BattleState.MaxHeroHealth}\n" +
                                 $"Карт на руці: {_battle.Enemy.Hand.Count}";
            manaText.text = $"Мана: {_battle.Player.Mana}/{BattleState.MaxMana}";
            endTurnButton.interactable = PlayersTurn;
            UpdateSelection();

            if (_battle.Winner != null) ShowResult();
        }

        private void DrawLine(IEnumerable<CardInstance> cards, Transform line)
        {
            foreach (var card in cards)
            {
                var view = Instantiate(boardCardPrefab, line);
                view.Initialize(card);
                view.OnCardClicked += ClickBoardCard;
                view.GetComponent<CardMovement>().enabled = false;
                if (card.HasAttacked) view.gameObject.AddComponent<CanvasGroup>().alpha = 0.6f;
                _boardViews[card] = view;
            }
        }

        private void UpdateSelection()
        {
            foreach (var pair in _boardViews) pair.Value.GetComponent<CardMovement>().SetGlow(pair.Key == _selected);
            discardButton.interactable = PlayersTurn && _selected != null && _battle.Player.Hand.Contains(_selected);
        }

        private void ShowResult()
        {
            var won = _battle.Winner == _battle.Player;
            if (won) _session.Defeated.Add(_session.EnemyName);
            resultText.text = won ? "Перемога!" : "Поразка";
            retryButton.gameObject.SetActive(!won);
            deckButton.gameObject.SetActive(!won);
            resultWindow.SetActive(true);
        }
    }
}
