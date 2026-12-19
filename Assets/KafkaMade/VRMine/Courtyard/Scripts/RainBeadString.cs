using UdonSharp;
using UnityEngine;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

namespace VRMine.Courtyard
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class RainBeadString : UdonSharpBehaviour
    {
        [Header("References")]
        public CourtyardResonanceDirector director;
        public AudioSource dropAudio;
        public ParticleSystem splashParticles;
        public Renderer responseRenderer;

        [Header("Tuning & VR Tracking (SDK 3.9.0)")]
        public int noteIndex;
        public float tactileLengthMeters = 1.4f;
        public float touchRadiusMeters = 0.22f;
        public float minSweepSpeedMps = 0.25f;
        public float cooldownSec = 0.28f;

        private readonly float[] _pentatonicPitch = { 1.0f, 1.122f, 1.26f, 1.498f, 1.682f };
        private Vector3 _prevLeftHand;
        private Vector3 _prevRightHand;
        private bool _hasPrevHands;
        private float _lastTriggerTime = -10f;
        private float _pulseStrength;
        private Color _baseColor = new Color(0.44f, 0.62f, 0.68f, 1f);
        private Vector3 _baseScale;
        private MaterialPropertyBlock _mpb;

        private void Start()
        {
            _baseScale = transform.localScale;
            _mpb = new MaterialPropertyBlock();
            if (responseRenderer != null && responseRenderer.sharedMaterial != null && responseRenderer.sharedMaterial.HasProperty("_Color"))
            {
                _baseColor = responseRenderer.sharedMaterial.GetColor("_Color");
            }
        }

        private void Update()
        {
            _UpdateVisualPulse();
            VRCPlayerApi localPlayer = Networking.LocalPlayer;
            if (localPlayer == null || !localPlayer.IsValid() || !localPlayer.IsUserInVR()) return;

            Vector3 leftPos = localPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand).position;
            Vector3 rightPos = localPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).position;

            if (_hasPrevHands && Time.deltaTime > 0.0001f)
            {
                float leftSpeed = Vector3.Distance(leftPos, _prevLeftHand) / Time.deltaTime;
                float rightSpeed = Vector3.Distance(rightPos, _prevRightHand) / Time.deltaTime;
                Vector3 axis = transform.up;
                Vector3 segmentStart = transform.position - axis * (tactileLengthMeters * 0.5f);
                float leftAlong = Mathf.Clamp(Vector3.Dot(leftPos - segmentStart, axis), 0f, tactileLengthMeters);
                float rightAlong = Mathf.Clamp(Vector3.Dot(rightPos - segmentStart, axis), 0f, tactileLengthMeters);
                Vector3 leftClosest = segmentStart + axis * leftAlong;
                Vector3 rightClosest = segmentStart + axis * rightAlong;

                if (Vector3.Distance(leftPos, leftClosest) <= touchRadiusMeters && leftSpeed >= minSweepSpeedMps)
                {
                    _TriggerLocal(VRC_Pickup.PickupHand.Left, Mathf.Clamp01(leftSpeed / 2.0f));
                }
                else if (Vector3.Distance(rightPos, rightClosest) <= touchRadiusMeters && rightSpeed >= minSweepSpeedMps)
                {
                    _TriggerLocal(VRC_Pickup.PickupHand.Right, Mathf.Clamp01(rightSpeed / 2.0f));
                }
            }

            _prevLeftHand = leftPos;
            _prevRightHand = rightPos;
            _hasPrevHands = true;
        }

        public override void Interact()
        {
            _TriggerLocal(VRC_Pickup.PickupHand.None, 0.75f);
        }

        private void _TriggerLocal(VRC_Pickup.PickupHand hand, float intensity)
        {
            if (Time.time - _lastTriggerTime < cooldownSec) return;
            _lastTriggerTime = Time.time;

            byte intensityByte = (byte)Mathf.Clamp(Mathf.RoundToInt(intensity * 255f), 32, 255);
            _PlayBeadFeedback(intensityByte);

            VRCPlayerApi localPlayer = Networking.LocalPlayer;
            if (localPlayer != null && localPlayer.IsValid() && localPlayer.IsUserInVR() && (int)hand != (int)VRC_Pickup.PickupHand.None)
            {
                localPlayer.PlayHapticEventInHand(hand, 0.025f, 0.55f, 180f);
            }

            SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(RemotePlayBead), intensityByte);

            if (director != null)
            {
                director._NotifyLocalToyPulse(1, intensityByte);
            }
        }

        [NetworkCallable(5)]
        public void RemotePlayBead(byte intensityByte)
        {
            if (!NetworkCalling.InNetworkCall) return;
            VRCPlayerApi caller = NetworkCalling.CallingPlayer;
            if (caller == null || !caller.IsValid()) return;
            _PlayBeadFeedback(intensityByte);
        }

        private void _PlayBeadFeedback(byte intensityByte)
        {
            float amp = Mathf.Clamp01(intensityByte / 255f);
            _pulseStrength = Mathf.Max(_pulseStrength, 0.35f + amp * 0.65f);
            _ApplyVisualPulse();
            if (dropAudio != null)
            {
                int idx = Mathf.Abs(noteIndex) % _pentatonicPitch.Length;
                dropAudio.pitch = _pentatonicPitch[idx];
                dropAudio.volume = 0.35f + amp * 0.45f;
                dropAudio.Play();
            }
            if (splashParticles != null)
            {
                splashParticles.Play();
            }
        }

        private void _UpdateVisualPulse()
        {
            if (_pulseStrength <= 0f) return;
            _pulseStrength = Mathf.MoveTowards(_pulseStrength, 0f, Time.deltaTime * 2.8f);
            _ApplyVisualPulse();
        }

        private void _ApplyVisualPulse()
        {
            if (responseRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            responseRenderer.GetPropertyBlock(_mpb);
            Color pulseColor = new Color(0.88f, 0.98f, 1f, 1f);
            _mpb.SetColor("_Color", Color.Lerp(_baseColor, pulseColor, _pulseStrength));
            responseRenderer.SetPropertyBlock(_mpb);
            float widthScale = 1f + _pulseStrength * 0.18f;
            responseRenderer.transform.localScale = new Vector3(_baseScale.x * widthScale, _baseScale.y, _baseScale.z * widthScale);
        }
    }
}
