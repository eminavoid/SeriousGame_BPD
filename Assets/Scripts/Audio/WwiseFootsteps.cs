using UnityEngine;

namespace SeriousGameBPD.Audio
{
    /// <summary>
    /// Un Play_Footstep cada medio segundo mientras el personaje se desplaza.
    /// El paso no es un loop de Wwise: si se queda quieto, el evento no se vuelve a postear.
    /// </summary>
    public class WwiseFootsteps : MonoBehaviour
    {
        const float StepInterval = 0.5f;
        const float MinSpeed = 0.35f;

        CharacterController _body;
        float _timer;
        Vector3 _last;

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

            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            bool moving = speed >= MinSpeed && (_body == null || _body.isGrounded);
            if (!moving)
            {
                _timer = StepInterval;
                return;
            }

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = StepInterval;
            WwiseAudio.Post("Play_Footstep", this);
        }
    }
}
