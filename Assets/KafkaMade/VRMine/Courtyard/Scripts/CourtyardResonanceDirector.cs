using UdonSharp;
using UnityEngine;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon.Common.Enums;
using VRC.Udon.Common.Interfaces;

namespace VRMine.Courtyard
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class CourtyardResonanceDirector : UdonSharpBehaviour
    {
        [Header("Scene References")]
        public Renderer[] fabricRenderers;
        public Renderer waterBasinRenderer;
        public Renderer[] causticsRenderers;
        public AudioSource rainBedAudio;
        public AudioSource resonanceChimeAudio;

        [Header("Resonance Timing")]
        public float resonanceWindowSec = 3.0f;
        public float resonanceDurationSec = 8.0f;
        public float ambianceIntervalSec = 2.0f;

        // Total synced payload: 1 + 1 + 1 + 2 + 4 = 9 bytes (<= 40 byte budget)
        [UdonSynced] private byte _rainMood;
        [UdonSynced] private byte _activeToyMask;
        [UdonSynced] private byte _harmonyRoot;
        [UdonSynced] private ushort _stateRevision;
        [UdonSynced] private float _resonanceEndServerTime;

        private bool _hasReceivedInitialState;
        private ushort _lastSeenRevision;
        private float _lastPulseTimeA = -100f;
        private int _lastPulseToyA = -1;
        private int _lastPulsePlayerA = -1;
        private float _lastOwnerReportAt = -100f;
        private float _sessionStartTime;
        private bool _pendingSerialization;
        private MaterialPropertyBlock _mpb;

        private void Start()
        {
            _mpb = new MaterialPropertyBlock();
            _sessionStartTime = Time.time;
            _ApplyVisualState(false);

            if (Networking.IsOwner(gameObject))
            {
                _hasReceivedInitialState = true;
                _lastSeenRevision = _stateRevision;
                SendCustomEventDelayedSeconds(nameof(_EvaluateAmbiance), ambianceIntervalSec, EventTiming.Update);
            }
        }

        private void Update()
        {
            float nowServer = (float)Networking.GetServerTimeInSeconds();
            float resonanceRemaining = _resonanceEndServerTime - nowServer;
            float resonanceBlend = resonanceRemaining > 0f ? Mathf.Clamp01(resonanceRemaining / 1.5f) : 0f;
            float dwellGlow = Mathf.Clamp01((Time.time - _sessionStartTime) / 300f);
            _PushShaderParameters(resonanceBlend, dwellGlow);
        }

        public void _NotifyLocalToyPulse(byte toyId, byte intensityByte)
        {
            if (toyId > 3) return;
            SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(OwnerReportToyPulse), toyId, intensityByte);
        }

        public void _NotifyLouverOverlap(bool overlapping)
        {
            byte flag = overlapping ? (byte)1 : (byte)0;
            SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(OwnerSetLouverOverlap), flag);
        }

        [NetworkCallable(10)]
        public void OwnerReportToyPulse(byte toyId, byte intensityByte)
        {
            if (!NetworkCalling.InNetworkCall) return;
            VRCPlayerApi caller = NetworkCalling.CallingPlayer;
            if (caller == null || !caller.IsValid()) return;
            if (!Networking.IsOwner(gameObject)) return;
            if (toyId > 3) return;

            float now = Time.time;
            if (now - _lastOwnerReportAt < 0.15f) return;
            _lastOwnerReportAt = now;

            byte bit = (byte)(1 << toyId);
            _activeToyMask = (byte)(_activeToyMask | bit);

            bool withinWindow = (now - _lastPulseTimeA) <= resonanceWindowSec;
            bool distinctTrigger = withinWindow && (_lastPulseToyA != toyId || _lastPulsePlayerA != caller.playerId);

            _lastPulseTimeA = now;
            _lastPulseToyA = toyId;
            _lastPulsePlayerA = caller.playerId;

            if (distinctTrigger)
            {
                _harmonyRoot = (byte)((_harmonyRoot + 1) % 5);
                _resonanceEndServerTime = (float)Networking.GetServerTimeInSeconds() + resonanceDurationSec;
                _stateRevision = (ushort)(_stateRevision + 1);
                _ApplyVisualState(true);
            }

            _RequestSafeSerialization();
        }

        [NetworkCallable(5)]
        public void OwnerSetLouverOverlap(byte overlappingFlag)
        {
            if (!NetworkCalling.InNetworkCall) return;
            VRCPlayerApi caller = NetworkCalling.CallingPlayer;
            if (caller == null || !caller.IsValid()) return;
            if (!Networking.IsOwner(gameObject)) return;

            byte nextMood = overlappingFlag != 0 ? (byte)2 : (byte)1;
            if (_rainMood == nextMood) return;
            _rainMood = nextMood;
            _ApplyVisualState(false);
            _RequestSafeSerialization();
        }

        public void _EvaluateAmbiance()
        {
            if (!Networking.IsOwner(gameObject)) return;

            float nowServer = (float)Networking.GetServerTimeInSeconds();
            if (_activeToyMask != 0 && nowServer > _resonanceEndServerTime + 2.0f)
            {
                _activeToyMask = 0;
                _RequestSafeSerialization();
            }

            int playerCount = VRCPlayerApi.GetPlayerCount();
            if (_rainMood != 2)
            {
                byte targetMood = playerCount >= 2 ? (byte)1 : (byte)0;
                if (_rainMood != targetMood)
                {
                    _rainMood = targetMood;
                    _ApplyVisualState(false);
                    _RequestSafeSerialization();
                }
            }

            SendCustomEventDelayedSeconds(nameof(_EvaluateAmbiance), ambianceIntervalSec, EventTiming.Update);
        }

        public override void OnDeserialization()
        {
            if (!_hasReceivedInitialState)
            {
                _hasReceivedInitialState = true;
                _lastSeenRevision = _stateRevision;
                _ApplyVisualState(false);
                return;
            }

            bool playOneShot = _stateRevision != _lastSeenRevision;
            _lastSeenRevision = _stateRevision;
            _ApplyVisualState(playOneShot);
        }

        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            if (player != null && player.IsValid() && player.isLocal)
            {
                _hasReceivedInitialState = true;
                _lastSeenRevision = _stateRevision;
                SendCustomEventDelayedSeconds(nameof(_EvaluateAmbiance), ambianceIntervalSec, EventTiming.Update);
            }
        }

        public void _RetrySerialization()
        {
            _pendingSerialization = false;
            if (!Networking.IsOwner(gameObject)) return;
            _RequestSafeSerialization();
        }

        private void _RequestSafeSerialization()
        {
            if (Networking.IsClogged)
            {
                if (!_pendingSerialization)
                {
                    _pendingSerialization = true;
                    SendCustomEventDelayedSeconds(nameof(_RetrySerialization), 0.25f, EventTiming.Update);
                }
                return;
            }
            RequestSerialization();
        }

        private void _ApplyVisualState(bool playResonanceAudio)
        {
            if (rainBedAudio != null)
            {
                rainBedAudio.volume = _rainMood == 2 ? 0.28f : (_rainMood == 1 ? 0.55f : 0.42f);
            }

            if (playResonanceAudio && resonanceChimeAudio != null)
            {
                resonanceChimeAudio.pitch = 0.92f + (_harmonyRoot * 0.06f);
                resonanceChimeAudio.Play();

                VRCPlayerApi localPlayer = Networking.LocalPlayer;
                if (localPlayer != null && localPlayer.IsValid() && localPlayer.IsUserInVR())
                {
                    localPlayer.PlayHapticEventInHand(VRC_Pickup.PickupHand.Left, 0.12f, 0.45f, 75f);
                    localPlayer.PlayHapticEventInHand(VRC_Pickup.PickupHand.Right, 0.12f, 0.45f, 75f);
                }
            }
        }

        private void _PushShaderParameters(float resonanceBlend, float dwellGlow)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            if (fabricRenderers != null)
            {
                for (int i = 0; i < fabricRenderers.Length; i++)
                {
                    Renderer r = fabricRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetFloat("_ResonanceGlow", resonanceBlend);
                    r.SetPropertyBlock(_mpb);
                }
            }

            if (waterBasinRenderer != null)
            {
                waterBasinRenderer.GetPropertyBlock(_mpb);
                _mpb.SetFloat("_Resonance", resonanceBlend);
                _mpb.SetFloat("_DwellGlow", dwellGlow);
                waterBasinRenderer.SetPropertyBlock(_mpb);
            }

            if (causticsRenderers != null)
            {
                float halo = _rainMood == 2 ? 1.0f : resonanceBlend * 0.6f;
                for (int i = 0; i < causticsRenderers.Length; i++)
                {
                    Renderer r = causticsRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetFloat("_HaloBlend", halo);
                    r.SetPropertyBlock(_mpb);
                }
            }
        }
    }
}
