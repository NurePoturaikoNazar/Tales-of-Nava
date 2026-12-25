using DG.Tweening;
using Nava_sprint.UI;
using Nava_sprint.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Nava_spritnt.Scripts.Player
{
    /// Sits on the camera pivot: follows the hero, the mouse wheel zooms.
    public class CameraFollow : MonoBehaviour
    {
        private const float Distance = 40f;
        private const float ShotAngle = 34f;

        [SerializeField] private Transform target;
        [SerializeField] private TavernView tavern;
        [SerializeField] private float smoothTime = 0.25f;
        [SerializeField] private float size = 5.5f;
        [SerializeField] private float minSize = 3f;
        [SerializeField] private float maxSize = 8f;
        [SerializeField] private float insideScale = 0.85f;

        [SerializeField] private float flightTime = 1.1f;
        [SerializeField] private Renderer[] heroRenderers; // the hero would stand in the way of a close shot

        private Camera _camera;
        private Vector3 _velocity;

        private Transform _shot;
        private float _shotDistance;
        private float _flight; // 0 is the view from above, 1 is the close shot
        private Tween _tween;

        /// Flies to a close shot. distance is how far from the shot its subject is.
        public void Focus(Transform shot, float distance)
        {
            _shot = shot;
            _shotDistance = distance;
            Fly(1);
        }

        public void Release() => Fly(0);

        private void Fly(float to)
        {
            _tween?.Kill();
            _tween = DOTween.To(() => _flight, value => _flight = value, to, flightTime).SetEase(Ease.InOutCubic).SetLink(gameObject);
        }

        private void Start()
        {
            _camera = GetComponentInChildren<Camera>();
            transform.position = target.position;
            _camera.orthographicSize = TargetSize;
        }

        private float TargetSize => tavern.IsOpen ? size * insideScale : size;

        private void LateUpdate()
        {
            var scroll = Mouse.current?.scroll.ReadValue().y ?? 0;
            if (scroll != 0 && !GameMenu.IsOpen && _flight == 0 && !EventSystem.current.IsPointerOverGameObject())
                size = Mathf.Clamp(size - Mathf.Sign(scroll) * 0.5f, minSize, maxSize);

            transform.position = Vector3.SmoothDamp(transform.position, target.position, ref _velocity, smoothTime);
            _camera.orthographicSize = Mathf.Lerp(_camera.orthographicSize, TargetSize, 1 - Mathf.Exp(-6 * Time.deltaTime));
            Shoot();
        }

        // At a flight of 0 the perspective camera shows the same frame as the orthographic one, so the switch is not seen
        private void Shoot()
        {
            var view = _camera.transform;
            var flying = _flight > 0;
            _camera.orthographic = !flying;
            foreach (var part in heroRenderers) part.enabled = _flight < 0.5f;
            if (!flying)
            {
                view.localPosition = Vector3.back * Distance;
                view.localRotation = Quaternion.identity;
                return;
            }

            var half = Mathf.Lerp(_camera.orthographicSize, _shotDistance * Mathf.Tan(ShotAngle * Mathf.Deg2Rad / 2), _flight);
            var angle = Mathf.Lerp(2 * Mathf.Atan(_camera.orthographicSize / Distance) * Mathf.Rad2Deg, ShotAngle, _flight);
            var focus = Vector3.Lerp(transform.position, _shot.position + _shot.forward * _shotDistance, _flight);
            view.rotation = Quaternion.Slerp(transform.rotation, _shot.rotation, _flight);
            view.position = focus - view.forward * (half / Mathf.Tan(angle * Mathf.Deg2Rad / 2));
            _camera.fieldOfView = angle;
        }
    }
}
