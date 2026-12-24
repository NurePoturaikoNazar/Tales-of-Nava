using Nava_sprint.Battle;
using Nava_sprint.UI;
using UnityEngine;
using Zenject;

namespace Nava_sprint.Inventory
{
    public sealed class InventoryControllerInstaller : MonoInstaller
    {
        [SerializeField] private Toast toastPrefab;

        public override void InstallBindings()
        {
            Container.Bind<IInventoryController>()
                .To<InventoryController>()
                .AsSingle();

            Container.Bind<BattleSession>().AsSingle();
            Container.Bind<Toast>().FromComponentInNewPrefab(toastPrefab).AsSingle();
        }
    }
    
}