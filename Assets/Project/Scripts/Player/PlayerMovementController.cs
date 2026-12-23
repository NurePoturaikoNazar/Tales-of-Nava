using UnityEngine;


namespace Nava_spritnt.Scripts.Player 
{
    public class PlayerMovementController : MonoBehaviour
    {
        private MouseInput _mouseInput;
        private Vector3 _destination;
        [SerializeField] private float movementSpeed;
        [SerializeField] private LayerMask layerMask;

    private void Awake()
        {
            _mouseInput = new MouseInput();
        }
        
        private void OnEnable()
        {
            _mouseInput.Enable();
        }

        private void OnDisable()
        {
            _mouseInput.Disable();
        }

        void Start()
        {
            _destination = transform.position;
            _mouseInput.Mouse.MouseClick.performed += _ => MouseClick();
        }

        public void Stop() => _destination = transform.position;

        private void MouseClick()
        {
            Vector2 mousePosition = _mouseInput.Mouse.MousePosition.ReadValue<Vector2>();

            Ray ray = Camera.main.ScreenPointToRay(mousePosition);

            if (Physics.Raycast(ray, out var hit, maxDistance: 50, layerMask))
            {
                _destination = hit.point;
            }
        }
        
        // RIGID BODY MOVEMENT +++
        
        private void Update()
        {
            if(Vector3.Distance(_destination, transform.position) > 0.1f)
                transform.position = Vector3.MoveTowards(transform.position, _destination, movementSpeed * Time.deltaTime);
        }
        
        
    }
}