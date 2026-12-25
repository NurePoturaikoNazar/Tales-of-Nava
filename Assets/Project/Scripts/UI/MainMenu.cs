using Nava_sprint.Audio;
using Nava_sprint.Battle;
using UnityEngine;
using Zenject;

namespace Nava_sprint.UI
{
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private MenuList list;

        private BattleSession _session;

        [Inject]
        public void Construct(BattleSession session) => _session = session;

        private void Start()
        {
            Sounds.SetInside(false);
            list.Chosen += choice =>
            {
                // The game goes on from the place where it was left
                if (choice == 0) Loader.Load(_session.Battle != null ? Loader.Battle : Loader.World, true);
                if (choice == 1) GameMenu.OpenHelp();
                if (choice == 2) GameMenu.AskToExit();
            };
        }

        private void Update() => list.enabled = !GameMenu.IsOpen;
    }
}
