using System;
using DG.Tweening;
using UnityEngine;

namespace Nava_sprint.Audio
{
    public enum Sfx
    {
        CardHover, CardPick, CardPlace, CardDraw, CardSlide, CardDiscard, Shuffle,
        Hit, HitHero, Destroyed, Heal, Magic, Refuse, Turn, Tick, Victory, Defeat,
        Button, StepWood, StepGrass, Select, Confirm, CandleOut, Heartbeat
    }

    /// All sound of the game. Lives in the project context, so the ambience does not break between scenes.
    public class Sounds : MonoBehaviour
    {
        [Serializable]
        private class Entry
        {
            public Sfx sound;
            public AudioClip[] clips;
            [Range(0, 1)] public float volume = 1;
            [Range(0, 0.3f)] public float pitchSpread = 0.05f;
        }

        [SerializeField] private Entry[] entries;
        [SerializeField] private AudioSource[] voices; // used in turn, so pitches do not affect each other
        [SerializeField] private AudioSource forest;
        [SerializeField] private AudioSource tavern;
        [SerializeField, Range(0, 1)] private float forestVolume = 0.5f;
        [SerializeField, Range(0, 1)] private float tavernVolume = 0.5f;
        [SerializeField, Range(0, 1)] private float forestThroughWalls = 0.12f;
        [SerializeField, Range(0, 1)] private float tavernThroughWalls = 0.08f;
        [SerializeField] private float fadeTime = 1.6f;

        private static Sounds _instance;

        private int _next;
        private float _inside = -1;
        private bool _target;
        private Tween _fade;

        private void Awake()
        {
            _instance = this;
            forest.volume = tavern.volume = 0;
        }

        private void OnDestroy() => _fade?.Kill();

        /// Silent when there is no project context, e.g. in tests.
        public static void Play(Sfx sound)
        {
            if (!_instance) return;
            var entry = Array.Find(_instance.entries, e => e.sound == sound);
            if (entry == null || entry.clips.Length == 0) return;
            Play(entry.clips, entry.volume, 1, entry.pitchSpread);
        }

        public static void Play(AudioClip[] clips, float volume, float pitch, float pitchSpread)
        {
            if (!_instance || clips.Length == 0) return;
            var source = _instance.voices[_instance._next++ % _instance.voices.Length];
            source.pitch = pitch * (1 + UnityEngine.Random.Range(-pitchSpread, pitchSpread));
            source.clip = clips[UnityEngine.Random.Range(0, clips.Length)];
            source.volume = volume;
            source.Play();
        }

        /// Blends the forest and the tavern into each other.
        public static void SetInside(bool inside)
        {
            if (!_instance) return;
            _instance.Fade(inside);
        }

        private void Fade(bool inside)
        {
            if (_inside >= 0 && _target == inside) return;
            _target = inside;
            _fade?.Kill();
            if (_inside < 0) _inside = inside ? 1 : 0;
            var from = _inside;
            var start = forest.volume + tavern.volume <= 0 ? 0f : 1f; // the first ambience rises from silence
            _fade = DOTween.To(() => 0f, k =>
            {
                _inside = Mathf.Lerp(from, inside ? 1 : 0, k);
                var level = Mathf.Lerp(start, 1, k);
                // Equal power, otherwise the middle of the blend is quiet
                var open = Mathf.Cos(_inside * Mathf.PI / 2);
                var closed = Mathf.Sin(_inside * Mathf.PI / 2);
                forest.volume = level * forestVolume * Mathf.Max(open, forestThroughWalls);
                tavern.volume = level * tavernVolume * Mathf.Max(closed, tavernThroughWalls);
            }, 1f, fadeTime).SetEase(Ease.Linear);
        }
    }
}
