using System;
using UnityEngine;

namespace Playeble.Scripts.Gameplay.Audio
{
    public enum SfxType
    {
        BlockEntrance = 0,
        BlocksCollision = 1,
        DragonCoil = 2,
        DragonEntrance = 3,
        DragonAttackStart = 4,
        LevelWin = 5,
        LevelLose = 6,
        FoxyDeath = 7,
        FoxySaved = 8,
    }

    [Serializable]
    public sealed class SfxEntry
    {
        public AudioClip[] Clips;
        [Range(0f, 1f)] public float Volume = 1f;
        public float PitchMin = 1f;
        public float PitchMax = 1f;
        [Tooltip("Повторный запрос раньше этого времени (сек) игнорируется")]
        [Min(0f)] public float Cooldown;

        [NonSerialized] public float LastPlayTime = -1000f;
        [NonSerialized] public int LastClipIndex = -1;
    }

    /// <summary>
    /// Игровые звуки с параметрами из WoolCrush (AudioContainer.prefab).
    /// Живёт на префабе Audio рядом с эмбиентом; GameBootstrap находит его через _ambient.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        [Min(1)] [SerializeField] private int _voices = 8;

        [SerializeField] private SfxEntry _blockEntrance = new SfxEntry();
        [SerializeField] private SfxEntry _blocksCollision = new SfxEntry();
        [SerializeField] private SfxEntry _dragonCoil = new SfxEntry();
        [SerializeField] private SfxEntry _dragonEntrance = new SfxEntry();
        [SerializeField] private SfxEntry _dragonAttackStart = new SfxEntry();
        [SerializeField] private SfxEntry _levelWin = new SfxEntry();
        [SerializeField] private SfxEntry _levelLose = new SfxEntry();
        [SerializeField] private SfxEntry _foxyDeath = new SfxEntry();
        [SerializeField] private SfxEntry _foxySaved = new SfxEntry();

        private AudioSource[] _pool;
        private int _next;

        private void Awake()
        {
            EnsurePool();
        }

        public void Play(SfxType type)
        {
            var entry = GetEntry(type);
            if (entry == null || entry.Clips == null || entry.Clips.Length == 0)
            {
                return;
            }

            var now = Time.unscaledTime;
            if (entry.Cooldown > 0f && now - entry.LastPlayTime < entry.Cooldown)
            {
                return;
            }

            var clip = PickClip(entry);
            if (clip == null)
            {
                return;
            }

            entry.LastPlayTime = now;

            EnsurePool();
            var source = NextSource();
            if (source == null)
            {
                return;
            }

            source.clip = clip;
            source.volume = entry.Volume;
            source.pitch = entry.PitchMax > entry.PitchMin
                ? UnityEngine.Random.Range(entry.PitchMin, entry.PitchMax)
                : entry.PitchMin;
            source.Play();
        }

        private SfxEntry GetEntry(SfxType type)
        {
            switch (type)
            {
                case SfxType.BlockEntrance: return _blockEntrance;
                case SfxType.BlocksCollision: return _blocksCollision;
                case SfxType.DragonCoil: return _dragonCoil;
                case SfxType.DragonEntrance: return _dragonEntrance;
                case SfxType.DragonAttackStart: return _dragonAttackStart;
                case SfxType.LevelWin: return _levelWin;
                case SfxType.LevelLose: return _levelLose;
                case SfxType.FoxyDeath: return _foxyDeath;
                case SfxType.FoxySaved: return _foxySaved;
                default: return null;
            }
        }

        private static AudioClip PickClip(SfxEntry entry)
        {
            var count = entry.Clips.Length;
            if (count == 1)
            {
                return entry.Clips[0];
            }

            // Случайный клип без повтора предыдущего (как RandomSfx в оригинале).
            var index = UnityEngine.Random.Range(0, count);
            if (index == entry.LastClipIndex)
            {
                index = (index + 1) % count;
            }

            entry.LastClipIndex = index;
            return entry.Clips[index];
        }

        private void EnsurePool()
        {
            // Пул мог прийти пустым (например, после перекомпиляции скриптов прямо в Play Mode) — пересоздаём.
            if (_pool != null && _pool.Length > 0 && _pool[0] != null)
            {
                return;
            }

            var count = _voices < 1 ? 1 : _voices;
            _pool = new AudioSource[count];

            var holder = new GameObject("Sfx");
            holder.transform.SetParent(transform, false);
            for (var i = 0; i < count; i++)
            {
                var source = holder.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                _pool[i] = source;
            }
        }

        private AudioSource NextSource()
        {
            if (_pool == null || _pool.Length == 0)
            {
                return null;
            }

            if (_next < 0 || _next >= _pool.Length)
            {
                _next = 0;
            }

            for (var i = 0; i < _pool.Length; i++)
            {
                var index = (_next + i) % _pool.Length;
                var source = _pool[index];
                if (source != null && !source.isPlaying)
                {
                    _next = (index + 1) % _pool.Length;
                    return source;
                }
            }

            // Все голоса заняты — перехватываем самый старый по кругу.
            var fallback = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            return fallback;
        }
    }
}
