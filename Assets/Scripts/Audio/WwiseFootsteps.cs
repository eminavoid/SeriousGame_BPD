using SeriousGameBPD.World;
using UnityEngine;

namespace SeriousGameBPD.Audio
{
    /// <summary>
    /// Un paso por cada tramo caminado. El ritmo sale de la distancia,
    /// así que el sonido cae con el pie y se corta al frenar.
    /// </summary>
    public class WwiseFootsteps : MonoBehaviour
    {
        const float Stride = 1.5f;
        const float FirstStep = 0.65f;
        const float MinSpeed = 0.45f;
        const float StopGrace = 0.18f;
        const float Teleport = 1.5f;

        CharacterController _body;
        HouseLayout _layout;
        Vector3 _last;
        float _distance;
        float _stoppedFor;
        bool _hasStepped;

        public ulong Id
        {
            get
            {
                var emitter = GetComponent<WwiseEmitter>();
                return emitter != null ? emitter.Id : 0;
            }
        }

        void Awake()
        {
            _body = GetComponent<CharacterController>();
            if (GetComponent<WwiseEmitter>() == null)
                gameObject.AddComponent<WwiseEmitter>();
            _last = transform.position;
        }

        void Update()
        {
            Vector3 now = transform.position;
            Vector3 delta = now - _last;
            delta.y = 0f;
            _last = now;

            float moved = delta.magnitude;
            if (moved > Teleport)
            {
                _distance = 0f;
                _hasStepped = false;
                return;
            }

            float speed = moved / Mathf.Max(Time.deltaTime, 0.0001f);
            bool grounded = _body == null || _body.isGrounded;
            bool moving = grounded && speed >= MinSpeed;

            if (!moving)
            {
                _stoppedFor += Time.deltaTime;
                if (_stoppedFor >= StopGrace)
                {
                    _distance = 0f;
                    _hasStepped = false;
                }
                return;
            }

            _stoppedFor = 0f;
            _distance += moved;

            float needed = _hasStepped ? Stride : FirstStep;
            if (_distance < needed) return;

            _distance -= needed;
            _hasStepped = true;
            Step();
        }

        void Step()
        {
            if (_layout == null)
                _layout = FindFirstObjectByType<HouseLayout>();

            Vector3 local = _layout != null
                ? _layout.transform.InverseTransformPoint(transform.position)
                : transform.position;
            WwiseHouse.Resolve(local, out _, out string surface);
            WwiseAudio.SetSwitch("Surface", surface, Id);
            WwiseAudio.Post("Play_Footstep", this);
        }
    }
}
