using UnityEngine;

namespace Soroka.Core
{
    /// <summary>
    /// Sits on every coin, virus, chair and moving obstacle.
    /// Reports a touch once to SessionManager and shows the result. It has no scoring rules of its own.
    /// </summary>
    public class RehabObject : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int OldColor = Shader.PropertyToID("_Color");

        [Tooltip("Coin collected.")]
        [SerializeField] private AudioClip successSound;

        [Tooltip("Virus, chair or moving obstacle touched.")]
        [SerializeField] private AudioClip failureSound;

        [Tooltip("Coin touched in the wrong order.")]
        [SerializeField] private AudioClip wrongOrderSound;

        [SerializeField, Range(0f, 1f)] private float wrongOrderVolume = 0.5f;

        [SerializeField] private GameObject successEffect;

        [Tooltip("From the pivot to the furthest part, seen from above, in metres.")]
        [SerializeField] private float footprintRadius = 0.2f;

        private readonly TouchTracker tracker = new TouchTracker();
        private Renderer[] renderers;
        private MaterialPropertyBlock grey;
        private float greyUntil;

        /// <summary>Null until ObjectSpawner sets it.</summary>
        public EnvironmentObject Data { get; private set; }

        public float FootprintRadius => footprintRadius;

        /// <summary>True for a short time after a hit on an object that stays.</summary>
        public bool IsShowingHit { get; private set; }

        public void Setup(EnvironmentObject data) => Data = data;

        /// <summary>Called by TouchDetector when the headset corrected the patient's position.</summary>
        public void RestartTouch() => tracker.Restart();

        /// <summary>Called by TouchDetector once per frame during a round.</summary>
        /// <param name="touchedBy">Null when nothing that counts for this object touches it.</param>
        public void UpdateTouch(BodyPart? touchedBy, bool near, SessionManager session)
        {
            double now = session.Clock.RoundSeconds;
            if (!tracker.IsNewTouch(touchedBy.HasValue, near, now)) return;

            // This can remove the object and even end the round. Unity destroys it only at the end of the frame.
            ContactResult result = session.ReportContact(Data.id, touchedBy.Value);
            if (!result.Counted) return;

            tracker.StartPause(now);
            Show(result);
        }

        private void Show(ContactResult result)
        {
            switch (result.Type)
            {
                case SessionEventType.CoinCollected:
                    Play(successSound, 1f);
                    if (successEffect != null) Destroy(Instantiate(successEffect, transform.position, Quaternion.identity), 2f);
                    break;

                case SessionEventType.WrongOrder:
                    Play(wrongOrderSound, wrongOrderVolume);
                    break;

                default:
                    Play(failureSound, 1f);
                    if (!result.Disappears) TurnGrey();
                    break;
            }
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, volume);
        }

        private void TurnGrey()
        {
            if (renderers == null)
            {
                renderers = GetComponentsInChildren<Renderer>();
                grey = new MaterialPropertyBlock();
                grey.SetColor(BaseColor, Color.gray);
                grey.SetColor(OldColor, Color.gray);
            }

            foreach (Renderer r in renderers) r.SetPropertyBlock(grey);
            greyUntil = Time.time + (float)TouchRules.RepeatPause;
            IsShowingHit = true;
        }

        private void Update()
        {
            if (!IsShowingHit || Time.time < greyUntil) return;
            foreach (Renderer r in renderers) r.SetPropertyBlock(null);
            IsShowingHit = false;
        }
    }
}
