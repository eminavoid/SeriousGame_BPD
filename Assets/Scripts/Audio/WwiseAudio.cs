using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace SeriousGameBPD.Audio
{
    /// <summary>
    /// Runtime bridge to the Wwise 2023.1.19 sound engine (WwiseGame.dll).
    /// </summary>
    public static class WwiseAudio
    {
        public const ulong ListenerId = 1;
        const int AkSuccess = 1;
        const int AkBankAlreadyLoaded = 69;

        static bool _ready;
        static bool _reportedFailure;
        static ulong _nextId = 100;

        public static bool Ready => _ready;

        public static bool TryStart(string bankDirectory)
        {
            if (_ready) return true;
            try
            {
                int init = Wwise_Init(bankDirectory);
                if (init != 0)
                {
                    Report("Wwise no arrancó. Código " + init);
                    return false;
                }

                int initBank = Wwise_LoadBank("Init");
                int bank = Wwise_LoadBank("Departamento");
                if (!BankLoaded(initBank) || !BankLoaded(bank))
                {
                    Report("No se cargaron los bancos. Init=" + initBank + " Departamento=" + bank);
                    Wwise_Term();
                    return false;
                }

                _ready = true;
                return true;
            }
            catch (DllNotFoundException)
            {
                Report("Falta Assets/Plugins/x86_64/WwiseGame.dll.");
                return false;
            }
        }

        public static void Shutdown()
        {
            if (!_ready) return;
            Wwise_Term();
            _ready = false;
        }

        public static void Tick()
        {
            if (_ready)
                Wwise_Tick();
        }

        public static ulong Register(string name)
        {
            if (!_ready) return 0;
            ulong id = _nextId++;
            Wwise_Register(id, name ?? "Emitter");
            return id;
        }

        public static void Unregister(ulong id)
        {
            if (!_ready || id == 0 || id == ListenerId) return;
            Wwise_Unregister(id);
        }

        public static void SetTransform(ulong id, Transform transform)
        {
            if (!_ready || id == 0 || transform == null) return;
            Vector3 p = transform.position;
            Vector3 f = transform.forward;
            Vector3 u = transform.up;
            Wwise_SetPosition(id, p.x, p.y, p.z, f.x, f.y, f.z, u.x, u.y, u.z);
        }

        public static void Post(string eventName, ulong gameObjectId)
        {
            if (!_ready || string.IsNullOrEmpty(eventName)) return;
            ulong id = gameObjectId == 0 ? ListenerId : gameObjectId;
            Wwise_PostEvent(eventName, id);
        }

        public static void Post(string eventName, Component host)
        {
            ulong id = ListenerId;
            if (host != null)
            {
                var emitter = host.GetComponent<WwiseEmitter>();
                if (emitter != null && emitter.Id != 0)
                    id = emitter.Id;
            }
            Post(eventName, id);
        }

        public static void SetState(string group, string state)
        {
            if (_ready)
                Wwise_SetState(group, state);
        }

        public static void SetSwitch(string group, string value, ulong gameObjectId)
        {
            if (_ready)
                Wwise_SetSwitch(group, value, gameObjectId == 0 ? ListenerId : gameObjectId);
        }

        public static void SetRTPC(string name, float value)
        {
            if (_ready)
                Wwise_SetRTPC(name, value);
        }

        static bool BankLoaded(int result)
        {
            return result == AkSuccess || result == AkBankAlreadyLoaded;
        }

        static void Report(string message)
        {
            if (_reportedFailure) return;
            _reportedFailure = true;
            Debug.LogWarning(message);
        }

        [DllImport("WwiseGame", CharSet = CharSet.Unicode)]
        static extern int Wwise_Init(string bankPath);

        [DllImport("WwiseGame")]
        static extern void Wwise_Term();

        [DllImport("WwiseGame")]
        static extern void Wwise_Tick();

        [DllImport("WwiseGame")]
        static extern int Wwise_LoadBank(string name);

        [DllImport("WwiseGame")]
        static extern int Wwise_Register(ulong id, string name);

        [DllImport("WwiseGame")]
        static extern int Wwise_Unregister(ulong id);

        [DllImport("WwiseGame")]
        static extern int Wwise_SetPosition(
            ulong id, double x, double y, double z,
            float fx, float fy, float fz, float tx, float ty, float tz);

        [DllImport("WwiseGame")]
        static extern int Wwise_PostEvent(string name, ulong id);

        [DllImport("WwiseGame", CharSet = CharSet.Ansi)]
        static extern int Wwise_SetState(string group, string state);

        [DllImport("WwiseGame", CharSet = CharSet.Ansi)]
        static extern int Wwise_SetSwitch(string group, string value, ulong id);

        [DllImport("WwiseGame", CharSet = CharSet.Ansi)]
        static extern int Wwise_SetRTPC(string name, float value);
    }

    /// <summary>
    /// Game object 3D de Wwise. La posición se actualiza con el transform de Unity.
    /// </summary>
    public class WwiseEmitter : MonoBehaviour
    {
        public ulong Id { get; private set; }

        void OnEnable()
        {
            if (WwiseAudio.Ready && Id == 0)
                Id = WwiseAudio.Register(name);
        }

        void LateUpdate()
        {
            if (Id == 0 && WwiseAudio.Ready)
                Id = WwiseAudio.Register(name);
            WwiseAudio.SetTransform(Id, transform);
        }

        void OnDisable()
        {
            WwiseAudio.Unregister(Id);
            Id = 0;
        }
    }
}
