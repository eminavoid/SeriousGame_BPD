using SeriousGameBPD.Audio;
using UnityEngine;

namespace SeriousGameBPD.World
{
    public class DoorController : MonoBehaviour
    {
        Interactable _interactable;
        Vector3 _rest;
        bool _knocking;

        public Interactable Interactable => _interactable;
        public bool IsKnocking => _knocking;

        public void Setup(Interactable interactable)
        {
            _interactable = interactable;
            _rest = transform.localPosition;
        }

        public void StartKnocking()
        {
            _knocking = true;
            if (_interactable != null)
                _interactable.Prompt = "Atender la puerta (golpean)";
            WwiseAudio.Post("Play_Door_Knock", this);
        }

        public void StopKnocking()
        {
            _knocking = false;
            transform.localPosition = _rest;
            if (_interactable != null)
                _interactable.Prompt = "Mirar la puerta";
            WwiseAudio.Post("Stop_Door_Knock", this);
        }

        void Update()
        {
            if (!_knocking) return;
            transform.localPosition = _rest + Vector3.right * (Mathf.Sin(Time.time * 40f) * 0.008f);
        }
    }
}
