using UnityEngine;

namespace Soroka.Core
{
    /// <summary>Moves back and forth on a straight line, and stands still while a hit is shown.</summary>
    [RequireComponent(typeof(RehabObject))]
    public class MovingObstacle : MonoBehaviour
    {
        [Tooltip("Length of the whole line, in metres. The object starts in the middle.")]
        [SerializeField] private float lineLength = 1.5f;

        [Tooltip("Metres per second.")]
        [SerializeField] private float speed = 0.5f;

        /// <summary>Length of the whole line, in metres.</summary>
        public float LineLength => lineLength;

        private RehabObject rehabObject;
        private Vector3 middle;
        private Vector3 direction;
        private float travelled;

        private void Start()
        {
            rehabObject = GetComponent<RehabObject>();
            middle = transform.position;
            direction = transform.right;
        }

        private void Update()
        {
            if (rehabObject.IsShowingHit) return;

            travelled += speed * Time.deltaTime;
            float half = lineLength / 2f;
            transform.position = middle + direction * (Mathf.PingPong(travelled + half, lineLength) - half);
        }
    }
}
