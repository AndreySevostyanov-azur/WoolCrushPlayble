using System;
using Azur.PlayableTemplate.LunaPlayable;
using UnityEngine;

namespace KittyJam
{
    public enum GameSound
    {
        KittenRun,
        Coil,
        Win,
        Lose,
        Tap,
    }

    [Serializable]
    public sealed class SoundEntry
    {
        public GameSound Sound;
        public AudioClip Clip;
        public float Volume = 1f;
    }

    public sealed class GameSounds : MonoBehaviour
    {
        private const int Voices = 8;

        [SerializeField] private SoundEntry[] _entries;
        [SerializeField] private AudioClip _music;
        [SerializeField] private float _musicVolume;
        [SerializeField] private LunaInspector _settings;

        private AudioSource[] _sources;
        private int _next;

        public void Bind(SoundEntry[] entries, AudioClip music, float musicVolume, LunaInspector settings)
        {
            _entries = entries;
            _music = music;
            _musicVolume = musicVolume;
            _settings = settings;
        }

        public void Play(GameSound sound)
        {
            for (var i = 0; i < _entries.Length; i++)
            {
                if (_entries[i].Sound == sound)
                {
                    Play(_entries[i]);
                }
            }
        }

        private void Awake()
        {
            _sources = new AudioSource[Voices];
            for (var i = 0; i < Voices; i++)
            {
                _sources[i] = gameObject.AddComponent<AudioSource>();
                _sources[i].playOnAwake = false;
            }
        }

        private void Start()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = _music;
            source.volume = _musicVolume * _settings.Music;
            source.Play();
        }

        private void Play(SoundEntry entry)
        {
            var source = _sources[_next];
            _next = (_next + 1) % Voices;
            source.clip = entry.Clip;
            source.volume = entry.Volume * _settings.Sound;
            source.Play();
        }
    }
}
