using Zenject;

namespace Nava_sprint.Inventory
{
    public sealed class InventoryControllerInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.Bind<IInventoryController>()
                .To<InventoryController>()
                .AsSingle();
        }
    }
    
}