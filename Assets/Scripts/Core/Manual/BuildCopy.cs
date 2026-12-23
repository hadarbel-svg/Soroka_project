using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Soroka.Core
{
    /// <summary>
    /// An object as the clinician sees it while building: the see-through preview, or one that is already placed.
    /// It only shows things and measures its real shape. ManualBuilder keeps the layout.
    /// </summary>
    public sealed class BuildCopy
    {
        private const float LineWidth = 0.02f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int OldColor = Shader.PropertyToID("_Color");
        private static readonly Color NotAllowed = new Color(1f, 0.1f, 0.1f, 0.5f);

        private readonly Transform anchor;
        private readonly GameObject copy;
        private readonly Renderer[] renderers;
        private readonly Collider[] shapes;
        private readonly MaterialPropertyBlock red = new MaterialPropertyBlock();
        private readonly float reach;
        private bool isRed;

        public RehabObjectType Type { get; }

        /// <summary>Relative to the room anchor, like everything in EnvironmentData.</summary>
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; } = Quaternion.identity;

        /// <summary>From the pivot down to the lowest part and up to the highest part, in metres.</summary>
        public float Below { get; }
        public float Above { get; }

        /// <param name="seeThrough">Also used for the line of a moving obstacle.</param>
        /// <param name="isPreview">True: the whole object is see-through. False: it looks as it will in the round.</param>
        public BuildCopy(ObjectSpawner spawner, RehabObjectType type, ObjectSize size, Transform anchor, Material seeThrough, bool isPreview)
        {
            Type = type;
            this.anchor = anchor;
            copy = spawner.CreateCopy(type, size, anchor);
            copy.name = isPreview ? "Preview" : "Placed " + type;
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;

            Vector3 pivot = copy.transform.position;
            foreach (Renderer r in copy.GetComponentsInChildren<Renderer>())
            {
                Below = Mathf.Max(Below, pivot.y - r.bounds.min.y);
                Above = Mathf.Max(Above, r.bounds.max.y - pivot.y);
                reach = Mathf.Max(reach, (r.bounds.center - pivot).magnitude + r.bounds.extents.magnitude);
                if (isPreview) UseEverywhere(r, seeThrough);
            }
            if (type == RehabObjectType.MovingObstacle) AddLine(spawner.ObstacleLine, seeThrough);

            renderers = copy.GetComponentsInChildren<Renderer>();
            shapes = copy.GetComponentsInChildren<Collider>();
            red.SetColor(BaseColor, NotAllowed);
            red.SetColor(OldColor, NotAllowed);
        }

        public void SetPlace(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
            copy.transform.localPosition = position;
            copy.transform.localRotation = rotation;
        }

        public void Show(bool visible) => copy.SetActive(visible);

        public void ShowNotAllowed(bool notAllowed)
        {
            if (isRed == notAllowed) return;
            isRed = notAllowed;
            foreach (Renderer r in renderers) r.SetPropertyBlock(notAllowed ? red : null);
        }

        /// <summary>From a world position to the nearest part, in metres. 0 inside the object.</summary>
        public float DistanceTo(Vector3 point)
        {
            float nearest = float.PositiveInfinity;
            foreach (Collider shape in shapes) nearest = Mathf.Min(nearest, (shape.ClosestPoint(point) - point).magnitude);
            return nearest;
        }

        /// <summary>True when the real shapes go through each other, for moving obstacles anywhere on their lines.</summary>
        public bool Overlaps(BuildCopy other, ManualBuilder builder)
        {
            List<Vector3> ownPlaces = builder.PlacesOf(Type, Position, Rotation);
            List<Vector3> otherPlaces = builder.PlacesOf(other.Type, other.Position, other.Rotation);
            foreach (Vector3 own in ownPlaces)
            {
                foreach (Vector3 its in otherPlaces)
                {
                    if ((own - its).magnitude < reach + other.reach && ShapesOverlap(own, other, its)) return true;
                }
            }
            return false;
        }

        public void Destroy() => Object.Destroy(copy);

        private bool ShapesOverlap(Vector3 place, BuildCopy other, Vector3 otherPlace)
        {
            Vector3 shift = anchor.TransformVector(place - Position);
            Vector3 otherShift = anchor.TransformVector(otherPlace - other.Position);
            foreach (Collider a in shapes)
            {
                foreach (Collider b in other.shapes)
                {
                    if (Physics.ComputePenetration(a, a.transform.position + shift, a.transform.rotation,
                            b, b.transform.position + otherShift, b.transform.rotation, out _, out _)) return true;
                }
            }
            return false;
        }

        private void AddLine(float length, Material material)
        {
            LineRenderer line = new GameObject("Line").AddComponent<LineRenderer>();
            line.transform.SetParent(copy.transform, false);
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.SetPosition(0, Vector3.left * (length / 2f));
            line.SetPosition(1, Vector3.right * (length / 2f));
            line.startWidth = line.endWidth = LineWidth;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void UseEverywhere(Renderer r, Material material)
        {
            var materials = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            r.sharedMaterials = materials;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
