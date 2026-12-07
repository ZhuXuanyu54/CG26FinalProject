using UnityEngine;

namespace LightMaze.Presentation
{
    public sealed class OpticalAudioSynthesizer : MonoBehaviour
    {
        private AudioSource _source;
        private AudioClip _selectClip;
        private AudioClip _receiverLitClip;
        private AudioClip _solvedChordClip;
        private AudioClip _hazardClip;
        private bool _muted;

        public bool Muted
        {
            get => _muted;
            set => _muted = value;
        }

        public void Initialize()
        {
            if (_source != null)
            {
                return;
            }

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.28f;

            _selectClip = BuildToneClip("LightMaze_Select", 0.07f, new[] { 784f }, new[] { 0.45f }, 45f);
            _receiverLitClip = BuildToneClip("LightMaze_ReceiverLit", 0.28f, new[] { 659.25f, 987.77f }, new[] { 0.35f, 0.28f }, 10f);
            _solvedChordClip = BuildToneClip("LightMaze_Solved", 0.65f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, new[] { 0.25f, 0.22f, 0.2f, 0.18f }, 4.5f);
            _hazardClip = BuildToneClip("LightMaze_Hazard", 0.32f, new[] { 196f, 207.65f }, new[] { 0.42f, 0.42f }, 9f);
        }

        public void PlaySelect()
        {
            PlayClip(_selectClip, 0.45f);
        }

        public void PlayReceiverLit()
        {
            PlayClip(_receiverLitClip, 0.75f);
        }

        public void PlaySolvedChord()
        {
            PlayClip(_solvedChordClip, 0.9f);
        }

        public void PlayHazardAlarm()
        {
            PlayClip(_hazardClip, 0.85f);
        }

        private void PlayClip(AudioClip clip, float volumeScale)
        {
            if (_muted || !Application.isPlaying || _source == null || clip == null)
            {
                return;
            }

            _source.PlayOneShot(clip, volumeScale);
        }

        private void OnDestroy()
        {
            RuntimeMaterialUtility.DestroyRuntimeObject(_selectClip);
            RuntimeMaterialUtility.DestroyRuntimeObject(_receiverLitClip);
            RuntimeMaterialUtility.DestroyRuntimeObject(_solvedChordClip);
            RuntimeMaterialUtility.DestroyRuntimeObject(_hazardClip);
        }

        private static AudioClip BuildToneClip(
            string clipName,
            float durationSeconds,
            float[] frequencies,
            float[] amplitudes,
            float decayRate)
        {
            const int sampleRate = 22050;
            int sampleCount = Mathf.Max(64, Mathf.RoundToInt(durationSeconds * sampleRate));
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float attack = Mathf.Clamp01(t / 0.008f);
                float env = attack * Mathf.Exp(-decayRate * t);
                float sum = 0f;
                for (int f = 0; f < frequencies.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * frequencies[f] * t) * amplitudes[f];
                }

                samples[i] = Mathf.Clamp(sum * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
