using UnityEngine;

namespace SeriousGameBPD.Audio
{
    /// <summary>
    /// Puente del juego hacia la integración oficial de Wwise.
    /// El motor lo mantiene AkInitializer. Acá se carga el banco del departamento,
    /// se elige el listener y se postean eventos, states y RTPC.
    /// </summary>
    public static class WwiseAudio
    {
        static bool _bankLoaded;
        static bool _score;
        static bool _bloqueHeld;
        static bool _reportedFailure;
        static AkAudioListener _menuListener;

        public static bool Ready => AkSoundEngine.IsInitialized();
        public static bool BloqueHeld => _bloqueHeld;

        public static bool EnsureStarted()
        {
            if (!AkSoundEngine.IsInitialized())
            {
                if (Object.FindFirstObjectByType<AkInitializer>() == null)
                {
                    var root = new GameObject("WwiseGlobal");
                    root.AddComponent<AkInitializer>();
                }
            }

            if (!AkSoundEngine.IsInitialized())
            {
                Report("Wwise no arrancó. Revisá que AkInitializer esté en la primera escena.");
                return false;
            }

            if (!_bankLoaded)
            {
                var folder = System.IO.Path.Combine(
                    Application.streamingAssetsPath, "Audio", "GeneratedSoundBanks", "Windows");
                AkSoundEngine.AddBasePath(folder);
                var result = AkSoundEngine.LoadBank("Departamento", out uint _);
                if (result != AKRESULT.AK_Success && result != AKRESULT.AK_BankAlreadyLoaded)
                    return false;
                _bankLoaded = true;
            }

            EnsureMenuListener();
            return true;
        }

        public static bool TryStart(string bankDirectory)
        {
            return EnsureStarted();
        }

        /// <summary>
        /// Cambia el state Bloque y, si todavía no suena, arranca la música.
        /// El switch de Wwise hace la transición. No se vuelve a postear el play.
        /// </summary>
        public static void PlayInBloque(string state)
        {
            if (!EnsureStarted() || string.IsNullOrEmpty(state)) return;
            _bloqueHeld = state == "StartMenu" || state == "Briefing";
            AkSoundEngine.SetState("Bloque", state);
            EnsureScore();
        }

        public static void ReleaseBloque()
        {
            _bloqueHeld = false;
        }

        public static void EnsureScore()
        {
            if (!Ready || _score) return;
            if (Post("Play_SWITCH_MUSIC_interactive"))
                _score = true;
        }

        public static void AttachEar(GameObject ear)
        {
            if (!EnsureStarted() || ear == null) return;
            var listener = ear.GetComponent<AkAudioListener>();
            if (listener == null)
                listener = ear.AddComponent<AkAudioListener>();
            listener.SetIsDefaultListener(true);
            if (_menuListener != null && _menuListener.gameObject != ear)
                _menuListener.SetIsDefaultListener(false);
        }

        public static void DetachEar()
        {
            if (_menuListener != null)
                _menuListener.SetIsDefaultListener(true);
        }

        public static bool Post(string eventName)
        {
            if (!EnsureStarted() || string.IsNullOrEmpty(eventName)) return false;
            var host = AkInitializer.GetAkInitializerGameObject();
            if (host == null) return false;
            return AkSoundEngine.PostEvent(eventName, host) != AkSoundEngine.AK_INVALID_PLAYING_ID;
        }

        public static bool Post(string eventName, Component host)
        {
            if (host == null)
                return Post(eventName);

            if (!EnsureStarted() || string.IsNullOrEmpty(eventName)) return false;
            return AkSoundEngine.PostEvent(eventName, host.gameObject) != AkSoundEngine.AK_INVALID_PLAYING_ID;
        }

        public static void SetState(string group, string state)
        {
            if (EnsureStarted())
                AkSoundEngine.SetState(group, state);
        }

        public static void SetSwitch(string group, string value, Component host)
        {
            if (EnsureStarted() && host != null)
                AkSoundEngine.SetSwitch(group, value, host.gameObject);
        }

        public static void SetRTPC(string name, float value)
        {
            if (EnsureStarted())
                AkSoundEngine.SetRTPCValue(name, value);
        }

        static void EnsureMenuListener()
        {
            if (_menuListener != null) return;
            var root = AkInitializer.GetAkInitializerGameObject();
            if (root == null) return;

            var go = new GameObject("MenuListener");
            go.SetActive(false);
            go.transform.SetParent(root.transform, false);
            _menuListener = go.AddComponent<AkAudioListener>();
            _menuListener.ScalingFactor = 1f;
            go.SetActive(true);
            _menuListener.SetIsDefaultListener(true);
        }

        static void Report(string message)
        {
            if (_reportedFailure) return;
            _reportedFailure = true;
            Debug.LogWarning(message);
        }
    }
}
