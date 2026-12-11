using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace SeriousGameBPD.World
{
    /// <summary>
    /// Vive en el prefab, junto a la ventana. En Play solo engancha el video
    /// al material Apartment/WindowParallax y lo sigue al reloj.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class WindowOutside : MonoBehaviour
    {
        VideoPlayer _player;
        RenderTexture _rt;
        bool _ready;

        void Awake()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Exterior", "window.mp4");
            if (!File.Exists(path)) return;

            var renderer = GetComponent<MeshRenderer>();
            if (renderer == null || renderer.sharedMaterial == null) return;

            _rt = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            _rt.Create();
            renderer.material.SetTexture("_MainTex", _rt);
            renderer.material.SetTexture("_BaseMap", _rt);

            _player = gameObject.GetComponent<VideoPlayer>();
            if (_player == null)
            {
                bool wasActive = gameObject.activeSelf;
                gameObject.SetActive(false);
                _player = gameObject.AddComponent<VideoPlayer>();
                _player.audioOutputMode = VideoAudioOutputMode.None;
                gameObject.SetActive(wasActive);
            }
            _player.source = VideoSource.Url;
            _player.url = path;
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.targetTexture = _rt;
            _player.isLooping = false;
            _player.playOnAwake = false;
            _player.waitForFirstFrame = true;
            _player.skipOnDrop = true;
            _player.audioOutputMode = VideoAudioOutputMode.None;
            _player.prepareCompleted += OnPrepared;
            _player.Prepare();
        }

        void OnPrepared(VideoPlayer source)
        {
            _ready = source.length > 0.05;
            if (!_ready) return;
            var clock = HouseContext.Instance != null ? HouseContext.Instance.Clock : null;
            source.time = (clock != null ? clock.DayProgress : 0f) * source.length;
            source.Play();
            if (clock != null && (clock.Paused || PlayerLock.IsLocked))
                source.Pause();
        }

        void LateUpdate()
        {
            if (!_ready || _player == null) return;
            var clock = HouseContext.Instance != null ? HouseContext.Instance.Clock : null;
            if (clock == null) return;

            double target = clock.DayProgress * _player.length;
            if (System.Math.Abs(_player.time - target) > 0.4)
                _player.time = target;

            bool hold = clock.Paused || PlayerLock.IsLocked;
            _player.playbackSpeed = hold ? 0f : (float)(_player.length / clock.DayLengthSeconds);
            if (hold)
            {
                if (_player.isPlaying)
                    _player.Pause();
            }
            else if (!_player.isPlaying && _player.time < _player.length - 0.05)
            {
                _player.Play();
            }
        }

        void OnDestroy()
        {
            if (_player != null)
                _player.prepareCompleted -= OnPrepared;
            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
            }
        }
    }
}
