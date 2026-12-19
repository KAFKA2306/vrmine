using UdonSharp;
using UnityEngine;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

namespace VRMine.Courtyard
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class WaterBasinResonator : UdonSharpBehaviour
    {
        [Header("References")]
        public CourtyardResonanceDirector director;
        public Renderer waterRenderer;
        public AudioSource suikinkutsuAudio;
        public Transform[] pebbles;

        [Header("Basin & Respawn Contract (BM-02)")]
        public float basinRadiusMeters = 0.55f;
        public float maxPebbleRadiusMeters = 3.0f;
        public float minPebbleY = -2.0f;

        private Vector3[] _pebbleRestPositions;
        private Quaternion[] _pebbleRestRotations;
        private bool[] _pebbleWasInBasin;
        private Vector4[] _ripples;
        private int _rippleCursor;
        private float _lastTouchTime = -10f;
        private MaterialPropertyBlock _mpb;

        private void Start()
        {
            _mpb = new MaterialPropertyBlock();
            _ripples = new Vector4[4];
            for (int i = 0; i < 4; i++)
            {
                _ripples[i] = new Vector4(0.5f, 0.5f, -10f, 0f);
            }

            if (pebbles != null)
            {
                int n = pebbles.Length;
                _pebbleRestPositions = new Vector3[n];
                _pebbleRestRotations = new Quaternion[n];
                _pebbleWasInBasin = new bool[n];
                for (int i = 0; i < n; i++)
                {
                    if (pebbles[i] == null) continue;
                    _pebbleRestPositions[i] = pebbles[i].position;
                    _pebbleRestRotations[i] = pebbles[i].rotation;
                }
            }

            _PushRipples();
        }

        private void Update()
        {
            if (pebbles == null) return;
            Vector3 center = transform.position;
            for (int i = 0; i < pebbles.Length; i++)
            {
                Transform p = pebbles[i];
                if (p == null) continue;

                float distFromCenter = Vector3.Distance(p.position, center);
                if (Networking.IsOwner(p.gameObject) && (p.position.y < minPebbleY || distFromCenter > maxPebbleRadiusMeters))
                {
                    p.position = _pebbleRestPositions[i];
                    p.rotation = _pebbleRestRotations[i];
                    Rigidbody rb = p.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.velocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
                    _pebbleWasInBasin[i] = false;
                    continue;
                }

                Vector2 flatOffset = new Vector2(p.position.x - center.x, p.position.z - center.z);
                bool insideBasin = flatOffset.magnitude <= basinRadiusMeters && Mathf.Abs(p.position.y - center.y) <= 0.14f;
                if (insideBasin && !_pebbleWasInBasin[i])
                {
                    Vector2 uv = new Vector2(
                        Mathf.Clamp01(0.5f + flatOffset.x / (basinRadiusMeters * 2.0f)),
                        Mathf.Clamp01(0.5f + flatOffset.y / (basinRadiusMeters * 2.0f))
                    );
                    _TriggerRippleLocal(uv.x, uv.y, 0.9f);
                }
                _pebbleWasInBasin[i] = insideBasin;
            }
        }

        public override void Interact()
        {
            _TriggerRippleLocal(0.5f, 0.5f, 0.75f);
        }

        private void _TriggerRippleLocal(float u, float v, float strength)
        {
            if (Time.time - _lastTouchTime < 0.2f) return;
            _lastTouchTime = Time.time;

            byte uByte = (byte)Mathf.Clamp(Mathf.RoundToInt(u * 255f), 0, 255);
            byte vByte = (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
            byte sByte = (byte)Mathf.Clamp(Mathf.RoundToInt(strength * 255f), 32, 255);

            _AddRipple(uByte, vByte, sByte);
            SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(RemoteSplash), uByte, vByte, sByte);

            VRCPlayerApi localPlayer = Networking.LocalPlayer;
            if (localPlayer != null && localPlayer.IsValid() && localPlayer.IsUserInVR())
            {
                localPlayer.PlayHapticEventInHand(VRC_Pickup.PickupHand.Left, 0.08f, 0.38f, 75f);
                localPlayer.PlayHapticEventInHand(VRC_Pickup.PickupHand.Right, 0.08f, 0.38f, 75f);
            }

            if (director != null)
            {
                director._NotifyLocalToyPulse(3, sByte);
            }
        }

        [NetworkCallable(5)]
        public void RemoteSplash(byte uByte, byte vByte, byte sByte)
        {
            if (!NetworkCalling.InNetworkCall) return;
            VRCPlayerApi caller = NetworkCalling.CallingPlayer;
            if (caller == null || !caller.IsValid()) return;
            _AddRipple(uByte, vByte, sByte);
        }

        private void _AddRipple(byte uByte, byte vByte, byte sByte)
        {
            float u = uByte / 255f;
            float v = vByte / 255f;
            float s = sByte / 255f;
            _ripples[_rippleCursor] = new Vector4(u, v, Time.timeSinceLevelLoad, s);
            _rippleCursor = (_rippleCursor + 1) % 4;
            _PushRipples();

            if (suikinkutsuAudio != null)
            {
                suikinkutsuAudio.pitch = 0.88f + u * 0.24f;
                suikinkutsuAudio.volume = 0.4f + s * 0.45f;
                suikinkutsuAudio.Play();
            }
        }

        private void _PushRipples()
        {
            if (waterRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            waterRenderer.GetPropertyBlock(_mpb);
            _mpb.SetVector("_Ripple0", _ripples[0]);
            _mpb.SetVector("_Ripple1", _ripples[1]);
            _mpb.SetVector("_Ripple2", _ripples[2]);
            _mpb.SetVector("_Ripple3", _ripples[3]);
            waterRenderer.SetPropertyBlock(_mpb);
        }
    }
}
