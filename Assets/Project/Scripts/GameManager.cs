using Nava_sprint;
using UnityEngine;
using Zenject;
using Nava_sprint.Inventory;

namespace Project.Scripts
{
    public class GameManager : MonoBehaviour
    {
        [Inject] private IInventoryController _inventoryController;
    }
}