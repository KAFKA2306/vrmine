using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace VRMine.Courtyard
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class TactileFabricHandle : UdonSharpBehaviour
    {
        [Header("References")]
        public CourtyardResonanceDirector director;
        public Transform anchorPoint;
        public Renderer fabricRenderer;
        public AudioSource fabricRustleAudio;
        public ParticleSystem dropletBurst;

        [Header("Spring & Recovery Contract (BM-02)")]
        public float maxAnchorDeviationMeters = 0.9f;
        public float returnSpeed = 4.2f;

        private Vector3 _restWorldPosition;
        private Quaternion _restWorldRotation;
        private bool _isHeld;
        private MaterialPropertyBlock _mpb;

        private void Start()
        {
            _restWorldPosition = transform.position;
            _restWorldRotation = transform.rotation;
            _mpb = new MaterialPropertyBlock();
            _PushFabricShader();
        }

        private void Update()
        {
            Vector3 anchorPos = anchorPoint != null ? anchorPoint.position : _restWorldPosition + Vector3.up * 1.1f;
            Vector3 offsetFromRest = transform.position - _restWorldPosition;
            float dist = offsetFromRest.magnitude;

            if (Networking.IsOwner(gameObject))
            {
                if (dist > maxAnchorDeviationMeters)
                {
                    transform.position = _restWorldPosition + offsetFromRest.normalized * maxAnchorDeviationMeters;
                }

                if (!_isHeld)
                {
                    float factor = 1.0f - Mathf.Exp(-returnSpeed * Time.deltaTime);
                    transform.position = Vector3.Lerp(transform.position, _restWorldPosition, factor);
                    transform.rotation = Quaternion.Slerp(transform.rotation, _restWorldRotation, factor);
                    if (Vector3.Distance(transform.position, _restWorldPosition) < 0.005f)
                    {
                        transform.position = _restWorldPosition;
                        transform.rotation = _restWorldRotation;
                    }
                }
            }

            _PushFabricShader();
        }

        public override void OnPickup()
        {
            _isHeld = true;
            if (!Networking.IsOwner(gameObject))
            {
                Networking.SetOwner(Networking.LocalPlayer, gameObject);
            }

            VRCPlayerApi localPlayer = Networking.LocalPlayer;
            if (localPlayer != null && localPlayer.IsValid() && localPlayer.IsUserInVR())
            {
                localPlayer.PlayHapticEventInHand(VRC_Pickup.PickupHand.Left, 0.06f, 0.25f, 45f);
                localPlayer.PlayHapticEventInHand(VRC_Pickup.PickupHand.Right, 0.06f, 0.25f, 45f);
            }

            if (fabricRustleAudio != null)
            {
                fabricRustleAudio.pitch = 0.95f;
                fabricRustleAudio.Play();
            }

            if (director != null)
            {
                director._NotifyLocalToyPulse(0, 180);
            }
        }

        public override void OnDrop()
        {
            _isHeld = false;
            if (dropletBurst != null)
            {
                dropletBurst.Play();
            }
            if (fabricRustleAudio != null)
            {
                fabricRustleAudio.pitch = 1.08f;
                fabricRustleAudio.Play();
            }
            if (director != null)
            {
                director._NotifyLocalToyPulse(0, 220);
            }
        }

        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            if (player != null && player.IsValid() && player.isLocal)
            {
                _isHeld = false;
            }
        }

        private void _PushFabricShader()
        {
            if (fabricRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Vector3 anchorPos = anchorPoint != null ? anchorPoint.position : _restWorldPosition + Vector3.up * 1.1f;
            float pullDist = Vector3.Distance(transform.position, _restWorldPosition);
            float pullWeight = Mathf.Clamp01(pullDist / 0.45f);

            fabricRenderer.GetPropertyBlock(_mpb);
            _mpb.SetVector("_AnchorPos", new Vector4(anchorPos.x, anchorPos.y, anchorPos.z, 0f));
            _mpb.SetVector("_PullPos", new Vector4(transform.position.x, transform.position.y, transform.position.z, 0f));
            _mpb.SetFloat("_PullWeight", pullWeight);
            fabricRenderer.SetPropertyBlock(_mpb);
        }
    }
}
