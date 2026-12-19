using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace VRMine.Courtyard
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class QuietRetreatZone : UdonSharpBehaviour
    {
        [Header("Local-only retreat response")]
        public AudioSource[] exteriorAudioSources;
        public Renderer[] dimmableRenderers;
        public Color[] openColors;
        public Color[] quietColors;
        public GameObject lowResolutionMirror;
        [Range(0.01f, 1f)] public float quietAudioGain = 0.1259f;
        public float transitionSpeed = 2.5f;

        private float[] _baseVolumes;
        private float _currentGain = 1f;
        private float _targetGain = 1f;
        private MaterialPropertyBlock _mpb;

        private void Start()
        {
            _mpb = new MaterialPropertyBlock();
            int sourceCount = exteriorAudioSources == null ? 0 : exteriorAudioSources.Length;
            _baseVolumes = new float[sourceCount];
            for (int i = 0; i < sourceCount; i++)
            {
                AudioSource source = exteriorAudioSources[i];
                _baseVolumes[i] = source != null ? source.volume : 0f;
            }
            if (lowResolutionMirror != null) lowResolutionMirror.SetActive(false);
            _ApplyLocalResponse();
        }

        private void Update()
        {
            if (Mathf.Abs(_currentGain - _targetGain) < 0.002f) return;
            _currentGain = Mathf.MoveTowards(_currentGain, _targetGain, transitionSpeed * Time.deltaTime);
            _ApplyLocalResponse();
        }

        public override void OnPlayerTriggerEnter(VRCPlayerApi player)
        {
            if (player == null || !player.IsValid() || !player.isLocal) return;
            _targetGain = quietAudioGain;
            if (lowResolutionMirror != null) lowResolutionMirror.SetActive(true);
        }

        public override void OnPlayerTriggerExit(VRCPlayerApi player)
        {
            if (player == null || !player.IsValid() || !player.isLocal) return;
            _targetGain = 1f;
            if (lowResolutionMirror != null) lowResolutionMirror.SetActive(false);
        }

        private void _ApplyLocalResponse()
        {
            if (exteriorAudioSources != null && _baseVolumes != null)
            {
                int count = Mathf.Min(exteriorAudioSources.Length, _baseVolumes.Length);
                for (int i = 0; i < count; i++)
                {
                    AudioSource source = exteriorAudioSources[i];
                    if (source != null) source.volume = _baseVolumes[i] * _currentGain;
                }
            }

            if (dimmableRenderers == null) return;
            for (int i = 0; i < dimmableRenderers.Length; i++)
            {
                Renderer target = dimmableRenderers[i];
                if (target == null || openColors == null || quietColors == null || i >= openColors.Length || i >= quietColors.Length) continue;
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                target.GetPropertyBlock(_mpb);
                Color tint = Color.Lerp(quietColors[i], openColors[i], _currentGain);
                _mpb.SetColor("_Color", tint);
                target.SetPropertyBlock(_mpb);
            }
        }
    }
}
