using System.Linq;
using DG.Tweening;
using Nava_sprint.Audio;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nava_sprint.World
{
    /// Hides the top and the near wall of the stump while the hero is inside.
    public class TavernView : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private float radius = 5.9f;
        [SerializeField] private float fadeTime = 0.6f;
        [SerializeField] private GameObject interior;
        [SerializeField] private Renderer[] shell;
        // Transparent copies of the shell materials, matched by name
        [SerializeField] private Material[] fadeMaterials;
        [SerializeField] private Volume insideVolume;
        [SerializeField] private Renderer leaves;
        [SerializeField, Range(0, 1)] private float insideAmbient = 0.45f;

        private Material[][] _solid;
        private Material[][] _fading;
        private Color _sky, _equator, _ground;
        private float _open;
        private Tween _tween;

        public bool IsOpen { get; private set; }

        private void Start()
        {
            var fading = fadeMaterials.ToDictionary(m => m.name, m => new Material(m));
            _solid = shell.Select(r => r.sharedMaterials).ToArray();
            _fading = _solid.Select(set => set.Select(m => fading[m.name]).ToArray()).ToArray();
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
            IsOpen = HeroInside();
            Show(IsOpen ? 1 : 0);
            Sounds.SetInside(IsOpen);
        }

        private void OnDestroy() => _tween?.Kill();

        private void Update()
        {
            if (HeroInside() == IsOpen) return;

            IsOpen = !IsOpen;
            Sounds.SetInside(IsOpen);
            _tween?.Kill();
            _tween = DOTween.To(() => _open, Show, IsOpen ? 1 : 0, fadeTime);
        }

        private bool HeroInside()
        {
            var offset = player.position - transform.position;
            offset.y = 0;
            return offset.magnitude < radius;
        }

        private void Show(float open)
        {
            _open = open;
            insideVolume.weight = open;
            interior.SetActive(open > 0);
            leaves.enabled = open < 1;

            var ambient = Mathf.Lerp(1, insideAmbient, open);
            RenderSettings.ambientSkyColor = _sky * ambient;
            RenderSettings.ambientEquatorColor = _equator * ambient;
            RenderSettings.ambientGroundColor = _ground * ambient;

            for (var i = 0; i < shell.Length; i++)
            {
                shell[i].sharedMaterials = open > 0 && open < 1 ? _fading[i] : _solid[i];
                // The hidden shell still keeps daylight out
                shell[i].shadowCastingMode = open < 1 ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
                foreach (var material in _fading[i])
                {
                    var color = material.color;
                    color.a = 1 - open;
                    material.color = color;
                }
            }
        }
    }
}
