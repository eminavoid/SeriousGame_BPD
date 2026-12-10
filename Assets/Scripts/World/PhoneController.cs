using SeriousGameBPD.Audio;
using SeriousGameBPD.Data;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SeriousGameBPD.World
{
    public class PhoneController : MonoBehaviour
    {
        Interactable _interactable;
        Vector3 _rest;
        bool _buzzing;
        DayEvent _pending;
        bool _typing;
        MeshRenderer _renderer;
        MaterialPropertyBlock _block;

        static readonly int NotifyId = Shader.PropertyToID("_Notify");

        public Interactable Interactable => _interactable;
        public bool IsBuzzing => _buzzing;
        public DayEvent PendingEvent => _pending;

        public void Setup(Interactable interactable)
        {
            _interactable = interactable;
            _rest = transform.localPosition;
            SetNotify(0f);
        }

        public void StartBuzzing(DayEvent evt)
        {
            _pending = evt;
            _buzzing = true;
            if (_interactable != null)
                _interactable.Prompt = "Atender el celular (vibra)";
            SetNotify(1f);
            WwiseAudio.Post("Play_Phone_Notify", this);
            WwiseAudio.Post("Play_Phone_Buzz", this);
        }

        public void StopBuzzing()
        {
            _buzzing = false;
            _pending = null;
            transform.localPosition = _rest;
            if (_interactable != null)
                _interactable.Prompt = "Mirar el celular";
            SetNotify(0f);
            EndTyping();
            WwiseAudio.Post("Stop_Phone_Buzz", this);
            StopRumble();
        }

        void SetNotify(float value)
        {
            if (_renderer == null)
                _renderer = GetComponent<MeshRenderer>();
            if (_renderer == null)
                return;
            if (_block == null)
                _block = new MaterialPropertyBlock();

            var mats = _renderer.sharedMaterials;
            for (var i = 0; i < mats.Length; i++)
            {
                var mat = mats[i];
                if (mat == null || !mat.HasProperty(NotifyId))
                    continue;
                _renderer.GetPropertyBlock(_block, i);
                _block.SetFloat(NotifyId, value);
                _renderer.SetPropertyBlock(_block, i);
            }
        }

        void Update()
        {
            if (!_buzzing) return;

            float shake = 0.012f + (HouseContext.Instance != null &&
                                    HouseContext.Instance.SessionAffectHigh ? 0.02f : 0f);
            transform.localPosition = _rest + new Vector3(
                Mathf.Sin(Time.time * 55f) * shake,
                Mathf.Cos(Time.time * 70f) * shake,
                0f);

#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad != null)
            {
                float phase = Time.time % 1.15f;
                if (phase < 0.3f)
                    pad.SetMotorSpeeds(0.25f, 0.55f);
                else
                    pad.SetMotorSpeeds(0f, 0f);
            }
#endif
        }

        public void BeginTyping()
        {
            if (_typing) return;
            _typing = true;
            WwiseAudio.Post("Play_Phone_Typing", this);
        }

        public void EndTyping()
        {
            if (!_typing) return;
            _typing = false;
            WwiseAudio.Post("Stop_Phone_Typing", this);
        }

        public void TypeBriefly()
        {
            BeginTyping();
            CancelInvoke(nameof(EndTyping));
            Invoke(nameof(EndTyping), 0.45f);
        }

        static void StopRumble()
        {
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad != null)
                pad.SetMotorSpeeds(0f, 0f);
#endif
        }

        void OnDisable() => StopRumble();
    }
}
