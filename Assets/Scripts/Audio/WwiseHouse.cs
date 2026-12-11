using SeriousGameBPD.Core;
using SeriousGameBPD.Data;
using SeriousGameBPD.World;
using UnityEngine;

namespace SeriousGameBPD.Audio
{
    /// <summary>
    /// Conecta el departamento con el proyecto Wwise: ambiente, pulso,
    /// recinto, superficie, bloque horario e impulsividad.
    /// </summary>
    public class WwiseHouse : MonoBehaviour
    {
        HouseContext _ctx;
        HouseLayout _layout;
        WwiseFootsteps _steps;
        const float WindPeriod = 140f;
        const float RainPeriod = 220f;

        bool _placed;
        float _silenceTimer;
        float _windPhase;
        float _rainPhase;
        string _precip = "";
        string _room = "";
        string _surface = "";
        DayBlock _block;

        public static void Install(HouseContext ctx)
        {
            if (ctx == null) return;
            var house = ctx.GetComponent<WwiseHouse>();
            if (house == null)
                house = ctx.gameObject.AddComponent<WwiseHouse>();
            house.Begin(ctx);
        }

        void Begin(HouseContext ctx)
        {
            _ctx = ctx;
            _layout = FindFirstObjectByType<HouseLayout>();

            WwiseAudio.TryStart(Application.streamingAssetsPath + "/Audio/GeneratedSoundBanks/Windows");

            var eye = ctx.Player != null ? ctx.Player.Eye : null;
            if (eye != null)
                WwiseAudio.AttachEar(eye.gameObject);

            AddEmitter(ctx.Phone);
            AddEmitter(ctx.Door);
            if (_layout != null)
            {
                AddEmitter(_layout.Laptop);
                AddEmitter(_layout.Sink);
                AddEmitter(_layout.Bed);
                AddEmitter(_layout.Window);
                AddEmitter(_layout.Fridge);
                AddEmitter(_layout.Couch);
                AddEmitter(_layout.Coffee);
                AddEmitter(_layout.Mirror);
            }

            if (ctx.Player != null)
            {
                _steps = ctx.Player.GetComponent<WwiseFootsteps>();
                if (_steps == null)
                    _steps = ctx.Player.gameObject.AddComponent<WwiseFootsteps>();
            }

            WwiseAudio.SetState("Gender", "Girls");
            WwiseAudio.SetRTPC("Menu", 0f);
            _windPhase = Random.Range(0f, Mathf.PI * 2f);
            _rainPhase = Random.Range(0f, Mathf.PI * 2f);
            ApplyWeather();
            RollSilence();

            WwiseAudio.ReleaseBloque();
            var affect = GameSession.Instance != null ? GameSession.Instance.Affect : null;
            if (affect != null)
            {
                affect.Changed += OnAffect;
                OnAffect();
            }

            if (ctx.Clock != null)
            {
                ctx.Clock.Changed += OnClock;
                ApplyBlock(ctx.Clock.Block);
            }

            ApplyZone(true);
            TryPlaceAmbience();
        }

        void TryPlaceAmbience()
        {
            if (_placed || !WwiseAudio.EnsureStarted()) return;

            var eye = _ctx.Player != null ? _ctx.Player.Eye : null;
            if (eye != null)
                WwiseAudio.AttachEar(eye.gameObject);

            Component door = _ctx != null && _ctx.Door != null ? _ctx.Door : _layout != null ? _layout.Door : null;
            if (!WwiseAudio.Post("Play_Amb_Vecino", door))
                return;

            WwiseAudio.Post("Play_Amb_RoomTone");
            if (_layout != null)
            {
                WwiseAudio.Post("Play_Amb_Exterior", _layout.Window);
                WwiseAudio.Post("Play_Amb_Window", _layout.Window);
                WwiseAudio.Post("Play_Amb_Fridge", _layout.Fridge);
            }
            WwiseAudio.EnsureScore();
            WwiseAudio.Post("Play_Body_Heartbeat");
            _placed = true;
        }

        static void AddEmitter(Component host)
        {
            if (host == null) return;
            var emitter = host.GetComponent<AkGameObj>();
            if (emitter == null)
                emitter = host.gameObject.AddComponent<AkGameObj>();
            emitter.isEnvironmentAware = false;
        }

        void Update()
        {
            if (_ctx == null) return;
            if (!_placed)
                TryPlaceAmbience();
            if (!WwiseAudio.Ready) return;

            ApplyZone(false);
            ApplyWeather();
            _silenceTimer -= Time.deltaTime;
            if (_silenceTimer <= 0f)
                RollSilence();
        }

        void ApplyWeather()
        {
            float wind = Mathf.Sin(Time.time * (Mathf.PI * 2f / WindPeriod) + _windPhase);
            WwiseAudio.SetRTPC("IntensidadViento", Mathf.Lerp(8f, 36f, wind * 0.5f + 0.5f));

            float rain = Mathf.Sin(Time.time * (Mathf.PI * 2f / RainPeriod) + _rainPhase);
            string next = rain > 0.72f ? "Lluvia" : "Seco";
            if (next == _precip) return;
            _precip = next;
            WwiseAudio.SetState("Precipitacion", next);
        }

        void RollSilence()
        {
            float value = Random.Range(0f, 100f);
            WwiseAudio.SetRTPC("silencegenerator", value);
            float duration = Mathf.Lerp(10f, 60f, value / 100f);
            _silenceTimer = duration;
        }

        void OnDestroy()
        {
            if (_ctx != null && _ctx.Clock != null)
                _ctx.Clock.Changed -= OnClock;
            var affect = GameSession.Instance != null ? GameSession.Instance.Affect : null;
            if (affect != null)
                affect.Changed -= OnAffect;

            if (!WwiseAudio.Ready) return;

            WwiseAudio.DetachEar();
            WwiseAudio.Post("Stop_Amb_RoomTone");
            if (_layout != null)
            {
                Component door = _ctx != null && _ctx.Door != null ? _ctx.Door : _layout.Door;
                WwiseAudio.Post("Stop_Amb_Vecino", door);
                WwiseAudio.Post("Stop_Amb_Exterior", _layout.Window);
                WwiseAudio.Post("Stop_Amb_Window", _layout.Window);
                WwiseAudio.Post("Stop_Amb_Fridge", _layout.Fridge);
            }
            WwiseAudio.Post("Stop_Body_Heartbeat");
            SinkWater.Reset();
        }

        void OnAffect()
        {
            var affect = GameSession.Instance != null ? GameSession.Instance.Affect : null;
            if (affect == null || WwiseAudio.BloqueHeld) return;
            WwiseAudio.SetRTPC("Impulsividad", affect.Impulsivity);
        }

        void OnClock()
        {
            if (_ctx != null && _ctx.Clock != null)
                ApplyBlock(_ctx.Clock.Block);
        }

        void ApplyBlock(DayBlock block)
        {
            if (WwiseAudio.BloqueHeld) return;
            if (block == _block && _room != "") return;
            _block = block;
            WwiseAudio.SetState("Bloque", block.ToString());
        }

        void ApplyZone(bool force)
        {
            if (_ctx == null || _ctx.Player == null) return;
            Vector3 world = _ctx.Player.transform.position;
            Vector3 local = _layout != null
                ? _layout.transform.InverseTransformPoint(world)
                : world;

            Resolve(local, out string room, out string surface);
            if (!force && room == _room && surface == _surface) return;

            _room = room;
            _surface = surface;
            WwiseAudio.SetState("Recinto", room);
            if (_steps != null)
                WwiseAudio.SetSwitch("Surface", surface, _steps);
        }

        public static void Resolve(Vector3 local, out string room, out string surface)
        {
            bool bath = local.x >= 0f && local.x <= 4.4f && local.z >= 6.2f && local.z <= 10.4f;
            bool bedroom = local.x >= 0f && local.x <= 5.2f && local.z >= 0f && local.z < 6.2f;
            bool carpet = local.x >= 6.2f && local.x <= 8.2f && local.z >= 4.1f && local.z <= 5.4f;
            bool kitchen = local.x >= 11f && local.x <= 13.6f && local.z >= 2.5f && local.z <= 6.5f;

            if (bath)
            {
                room = "Bath";
                surface = "FS_Bath";
                return;
            }

            if (bedroom)
            {
                room = "Dormitorio";
                surface = "FS_Madera";
                return;
            }

            room = "Estar";
            if (carpet) surface = "FS_Carpet";
            else if (kitchen) surface = "FS_Kitchen";
            else surface = "FS_Madera";
        }
    }

    /// <summary>
    /// Un solo chorro. La canilla y TIPP comparten el play y el stop.
    /// </summary>
    public static class SinkWater
    {
        static bool _running;

        public static void Reset()
        {
            _running = false;
        }

        public static void Start(Component sink)
        {
            if (_running || sink == null) return;
            _running = true;
            WwiseAudio.Post("Play_Sink_Water", sink);
        }

        public static void Stop(Component sink)
        {
            if (!_running) return;
            _running = false;
            WwiseAudio.Post("Stop_Sink_Water", sink);
        }

        public static void Toggle(Component sink)
        {
            if (_running) Stop(sink);
            else Start(sink);
        }
    }
}
