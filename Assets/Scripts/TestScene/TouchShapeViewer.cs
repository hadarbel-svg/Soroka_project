using System.Collections.Generic;
using Soroka.Core;
using Soroka.Quest;
using UnityEngine;

namespace Soroka.TestScene
{
    /// <summary>Shows the invisible shapes that touch things: small balls on the hands and a tube around the body.</summary>
    public class TouchShapeViewer : MonoBehaviour
    {
        [Tooltip("Switch off to hide the shapes.")]
        [SerializeField] private bool showShapes = true;

        [SerializeField] private QuestPlayer player;

        [Tooltip("A ball 1 m wide, without a collider.")]
        [SerializeField] private Transform handBall;

        [Tooltip("A cylinder 1 m wide and 2 m high, without a collider.")]
        [SerializeField] private Transform bodyTube;

        private readonly PlayerPoints points = new PlayerPoints();
        private readonly List<Transform> balls = new List<Transform>();

        private void Awake() => handBall.gameObject.SetActive(false);

        private void LateUpdate()
        {
            bool visible = showShapes && player.TryGetPoints(points);
            bodyTube.gameObject.SetActive(visible);

            int used = 0;
            if (visible)
            {
                foreach (Vector3 p in points.LeftHand) Ball(used++).position = p;
                foreach (Vector3 p in points.RightHand) Ball(used++).position = p;

                float height = Mathf.Max(0.1f, points.Head.y + TouchRules.HeadTopAboveEyes - points.FloorHeight);
                bodyTube.position = new Vector3(points.Head.x, points.FloorHeight + height / 2f, points.Head.z);
                bodyTube.localScale = new Vector3(TouchRules.BodyRadius * 2f, height / 2f, TouchRules.BodyRadius * 2f);
            }
            for (int i = 0; i < balls.Count; i++) balls[i].gameObject.SetActive(i < used);
        }

        private Transform Ball(int index)
        {
            if (index == balls.Count)
            {
                Transform ball = Instantiate(handBall, transform);
                ball.localScale = Vector3.one * (TouchRules.HandTolerance * 2f);
                balls.Add(ball);
            }
            return balls[index];
        }
    }
}
