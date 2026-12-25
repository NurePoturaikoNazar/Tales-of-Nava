using Nava_sprint.Audio;
using Nava_sprint.Battle;
using Nava_sprint.World;
using UnityEngine;
using UnityEngine.AI;
using Zenject;

namespace Nava_spritnt.Scripts.Player
{
    /// The path comes from the NavMesh, the speed from the animation, so the feet do not slide.
    // Restores the position before the camera and the tavern look at it
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(NavMeshAgent), typeof(Animator))]
    public class PlayerMovementController : MonoBehaviour
    {
        private static readonly int StartWalking = Animator.StringToHash("Start Walking");
        private static readonly int Walking = Animator.StringToHash("Walking");
        private static readonly int StopWalking = Animator.StringToHash("Stop Walking");

        // Moments of the stop clip that match the two halves of the walk cycle, in seconds
        private const float StopFromLeft = 0f;
        private const float StopFromRight = 0.55f;
        private const float MinWalk = 0.15f;
        private const float StepPause = 0.2f;

        [SerializeField] private LayerMask layerMask;
        [SerializeField] private TavernView tavern;
        [SerializeField] private float turnTime = 0.12f;

        private MouseInput _mouseInput;
        private NavMeshAgent _agent;
        private Animator _animator;
        private BattleSession _session;
        private float _turnVelocity;
        private float _stopLength; // metres the stop clip covers from each entry
        private float _stopLengthRight;
        private float _braking; // share of the stop clip's own speed
        private float _nextStep;
        private Vector3 _goal;
        private float _keepAway;

        /// False while a window or a conversation owns the mouse.
        public bool Controllable { get; set; } = true;

        public bool IsMoving { get; private set; }

        [Inject]
        public void Construct(BattleSession session) => _session = session;

        private void Awake()
        {
            _mouseInput = new MouseInput();
            _mouseInput.Mouse.MouseClick.performed += _ => MouseClick();
            _agent = GetComponent<NavMeshAgent>();
            _animator = GetComponent<Animator>();
            _agent.updateRotation = false;
            _agent.autoBraking = false;
            _agent.acceleration = 1000;
            var scale = _animator.humanScale;
            _stopLength = 0.93f / 0.733f * scale;
            _stopLengthRight = 0.53f / 0.733f * scale;
        }

        private void OnEnable() => _mouseInput.Enable();

        private void OnDisable() => _mouseInput.Disable();

        private void OnDestroy()
        {
            _mouseInput.Dispose();
            _session.WorldPosition = transform.position;
            _session.WorldRotation = transform.rotation;
        }

        private void Start()
        {
            // After a battle or the main menu the hero is back where it was
            if (!_session.WorldPosition.HasValue) return;
            _agent.Warp(_session.WorldPosition.Value);
            transform.rotation = _session.WorldRotation;
        }

        /// keepAway is how far from the point the hero stops.
        public void MoveTo(Vector3 point, float keepAway = 0)
        {
            if (!_agent.SetDestination(point)) return;
            _goal = point;
            _keepAway = keepAway;
            if (Flat(point - transform.position) < keepAway + MinWalk) { _agent.ResetPath(); return; }

            var moving = IsMoving || Playing(StopWalking) && _agent.velocity.magnitude > 0.4f;
            if (!moving) _animator.CrossFadeInFixedTime(StartWalking, 0.15f);
            else if (Playing(StopWalking)) _animator.CrossFadeInFixedTime(Walking, 0.2f);
            IsMoving = true;
        }

        private void MouseClick()
        {
            if (!Controllable) return;
            Vector2 mousePosition = _mouseInput.Mouse.MousePosition.ReadValue<Vector2>();
            Ray ray = Camera.main.ScreenPointToRay(mousePosition);

            if (Physics.Raycast(ray, out var hit, 200, layerMask)) MoveTo(hit.point);
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        private bool Playing(int state) =>
            (_animator.IsInTransition(0) ? _animator.GetNextAnimatorStateInfo(0) : _animator.GetCurrentAnimatorStateInfo(0))
            .shortNameHash == state;

        private float Remaining()
        {
            var left = _agent.remainingDistance;
            if (float.IsInfinity(left)) return left;
            // Someone behind a counter can be close long before the path ends
            return _keepAway > 0 ? Mathf.Min(left, Flat(_goal - transform.position) - _keepAway) : left;
        }

        private void Update()
        {
            if (!IsMoving || _agent.pathPending) return;

            var left = Remaining();
            if (Playing(StartWalking))
            {
                if (left < _stopLengthRight * 0.6f) Brake(StopFromRight, left);
                return;
            }

            var phase = Mathf.Repeat(_animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1);
            var fromLeft = phase < 0.25f || phase > 0.75f;
            var need = fromLeft ? _stopLength : _stopLengthRight;
            var matches = Mathf.Abs(Mathf.DeltaAngle(phase * 360, fromLeft ? 0 : 180)) < 40;
            if (left <= need * 1.15f && matches || left <= _stopLengthRight * 0.7f) Brake(fromLeft ? StopFromLeft : StopFromRight, left);
        }

        private void Brake(float from, float left)
        {
            _braking = Mathf.Clamp(left / (from == StopFromLeft ? _stopLength : _stopLengthRight), 0.3f, 1.4f);
            _animator.CrossFadeInFixedTime(StopWalking, 0.18f, 0, from);
            IsMoving = false;
        }

        private void OnAnimatorMove()
        {
            if (Time.deltaTime <= 0) return;

            var stopping = Playing(StopWalking);
            if (!IsMoving && !stopping)
            {
                if (_agent.hasPath) _agent.ResetPath();
                _agent.velocity = Vector3.zero;
                return;
            }
            if (_agent.pathPending || !_agent.hasPath) return;

            var direction = _agent.steeringTarget - transform.position;
            direction.y = 0;
            var facing = 1f;
            if (direction.sqrMagnitude > 0.01f)
            {
                var angle = Quaternion.LookRotation(direction).eulerAngles.y;
                var current = transform.eulerAngles.y;
                transform.rotation = Quaternion.Euler(0, Mathf.SmoothDampAngle(current, angle, ref _turnVelocity, turnTime), 0);
                facing = Mathf.Clamp01(Mathf.Cos(Mathf.DeltaAngle(current, angle) * Mathf.Deg2Rad));
            }

            var speed = Flat(_animator.deltaPosition) / Time.deltaTime * facing * (stopping ? _braking : 1);
            _agent.speed = speed;
            _agent.velocity = direction.normalized * speed;
        }

        /// Called by the walk clips when a foot lands.
        private void Step()
        {
            if (Time.time < _nextStep) return;
            _nextStep = Time.time + StepPause;
            Sounds.Play(tavern.IsOpen ? Sfx.StepWood : Sfx.StepGrass);
        }
    }
}
