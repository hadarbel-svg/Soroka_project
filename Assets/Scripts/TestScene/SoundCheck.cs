using UnityEngine;

namespace Soroka.TestScene
{
    /// <summary>
    /// Shows where the sound gets lost: in the sound file, in Unity's sound engine, or after Unity, in the headset.
    /// </summary>
    internal sealed class SoundCheck
    {
        private const float Silence = 0.001f;
        private const float EngineCheckSeconds = 1f;

        private readonly float[] output = new float[1024];
        private double lastEngineTime;
        private float nextEngineCheck;
        private bool engineRuns;
        private float loudest;

        /// <summary>Call on every frame. "loudest" is the highest level Unity has sent to the headset, from 0 to 1.</summary>
        public string Describe(AudioSource source)
        {
            if (Time.unscaledTime >= nextEngineCheck)
            {
                engineRuns = AudioSettings.dspTime > lastEngineTime;
                lastEngineTime = AudioSettings.dspTime;
                nextEngineCheck = Time.unscaledTime + EngineCheckSeconds;
            }

            AudioListener.GetOutputData(output, 0);
            foreach (float level in output) loudest = Mathf.Max(loudest, Mathf.Abs(level));

            string engine = engineRuns ? "engine on" : "engine OFF";
            string sent = loudest > Silence ? $"loudest {loudest:0.00}" : "nothing sent";
            string muted = AudioListener.pause || AudioListener.volume < 0.01f ? ", MUTED" : "";
            return $"{engine}, {sent}, file {source.clip.loadState}, {AudioSettings.outputSampleRate} Hz{muted}";
        }
    }
}
