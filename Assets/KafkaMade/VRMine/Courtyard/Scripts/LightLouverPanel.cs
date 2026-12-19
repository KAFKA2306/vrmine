using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace VRMine.Courtyard
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class LightLouverPanel : UdonSharpBehaviour
    {
        [Header("References")]
        public CourtyardResonanceDirector director;
        public LightLouverPanel pairedPanel;
        public Transform panelPivot;
        public Renderer causticsRenderer;
        public AudioSource clickAudio;

        [Header("Discrete Tilt (16 steps)")]
        public int targetOverlapStep = 8;

        // Synced payload: 1 + 2 = 3 bytes
        [UdonSynced] private byte _tiltStep;
        [UdonSynced] private ushort _revision;

        private float _lastInteractTime = -10f;
        private MaterialPropertyBlock _mpb;

        private void Start()
        {
            _mpb = new MaterialPropertyBlock();
            _ApplyTiltVisual();
        }

        public override void Interact()
        {
            if (Time.time - _lastInteractTime < 0.15f) return;
            _lastInteractTime = Time.time;

            if (!Networking.IsOwner(gameObject))
            {
                Networking.SetOwner(Networking.LocalPlayer, gameObject);
            }

            _tiltStep = (byte)((_tiltStep + 1) % 16);
            _revision = (ushort)(_revision + 1);

            _ApplyTiltVisual();
            _PlayLocalHapticsAndAudio();

            if (!Networking.IsClogged)
            {
                RequestSerialization();
            }

            if (director != null)
            {
                director._NotifyLocalToyPulse(2, 160);
                bool overlap = pairedPanel != null && _IsNearOverlap() && pairedPanel._IsNearOverlap();
                director._NotifyLouverOverlap(overlap);
            }
        }

        public bool _IsNearOverlap()
        {
            return Mathf.Abs(_tiltStep - targetOverlapStep) <= 1;
        }

        public override void OnDeserialization()
        {
            _ApplyTiltVisual();
        }

        private void _ApplyTiltVisual()
        {
            float normalized = _tiltStep / 15.0f;
            float angleDeg = Mathf.Lerp(-38f, 38f, normalized);
            if (panelPivot != null)
            {
                panelPivot.localRotation = Quaternion.Euler(angleDeg, 0f, 0f);
            }

            if (causticsRenderer != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                causticsRenderer.GetPropertyBlock(_mpb);
                _mpb.SetFloat("_TiltPhase", normalized * 6.28318f);
                _mpb.SetFloat("_Warmth", normalized);
                causticsRenderer.SetPropertyBlock(_mpb);
            }
        }

        private void _PlayLocalHapticsAndAudio()
        {
            if (clickAudio != null)
            {
                clickAudio.pitch = 0.85f + (_tiltStep / 15.0f) * 0.35f;
                clickAudio.Play();
            }

            VRCPlayerApi localPlayer = Networking.LocalPlayer;
            if (localPlayer != null && localPlayer.IsValid() && localPlayer.IsUserInVR())
            {
                localPlayer.PlayHapticEventInHand(VRC_Pickup.PickupHand.Right, 0.03f, 0.35f, 110f);
            }
        }
    }
}
