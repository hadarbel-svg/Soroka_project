using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Soroka.EditorTools
{
    /// <summary>
    /// Gives coins a round touch area. A box around a round coin sticks out at its corners,
    /// so a coin reacted before the hand reached it (P22).
    /// </summary>
    public static class CoinShape
    {
        private const string ShapePath = "Assets/Prefab/Core/CoinTouchShape.asset";
        private const string PartName = "Touch shape";
        private const int Sides = 24;

        /// <summary>For a saved coin prefab. It is only saved when it was not round yet.</summary>
        public static void MakePrefabRound(string path)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (!MakeRound(contents)) return;
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                Debug.Log($"[Soroka] {path} now has a round touch area.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        /// <summary>Replaces the boxes of a coin by a disc of the coin's own size. Returns false when it already has the disc.</summary>
        public static bool MakeRound(GameObject coin)
        {
            BoxCollider[] boxes = coin.GetComponentsInChildren<BoxCollider>(true);
            bool hasDisc = coin.GetComponentInChildren<MeshCollider>(true) != null;
            if (hasDisc && boxes.Length == 0) return false;

            foreach (BoxCollider box in boxes) Object.DestroyImmediate(box);
            if (hasDisc) return true;

            MeshFilter[] visible = coin.GetComponentsInChildren<MeshFilter>()
                .Where(m => m.sharedMesh != null && m.TryGetComponent(out MeshRenderer r) && r.enabled).ToArray();
            if (visible.Length == 0) throw new InvalidOperationException($"'{coin.name}' has nothing visible.");
            foreach (MeshFilter mesh in visible) AddDisc(mesh);
            return true;
        }

        // Under the mesh itself, so the shape turns together with a spinning coin.
        private static void AddDisc(MeshFilter mesh)
        {
            Bounds bounds = mesh.sharedMesh.bounds;
            if (bounds.size.y > bounds.size.x || bounds.size.y > bounds.size.z)
            {
                throw new InvalidOperationException($"The coin model '{mesh.name}' lies in another direction than expected.");
            }

            // The model is only millimetres wide and then enlarged, which is too small for a precise shape.
            // So the disc is 1 m wide, and its own part makes it as large as the model.
            Transform part = new GameObject(PartName).transform;
            part.SetParent(mesh.transform, false);
            part.localPosition = bounds.center;
            part.localScale = bounds.size;

            MeshCollider disc = part.gameObject.AddComponent<MeshCollider>();
            disc.sharedMesh = LoadOrCreateDisc();
            disc.convex = true; // Needed for a trigger and for measuring distances.
            disc.isTrigger = true;
        }

        /// <summary>A flat cylinder, 1 m wide and 1 m high, around the vertical axis.</summary>
        private static Mesh LoadOrCreateDisc()
        {
            Mesh disc = AssetDatabase.LoadAssetAtPath<Mesh>(ShapePath);
            if (disc != null) return disc;

            var corners = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < Sides; i++)
            {
                float angle = 2f * Mathf.PI * i / Sides;
                float x = 0.5f * Mathf.Cos(angle), z = 0.5f * Mathf.Sin(angle);
                corners.Add(new Vector3(x, -0.5f, z));
                corners.Add(new Vector3(x, 0.5f, z));

                int bottom = 2 * i, top = bottom + 1;
                int nextBottom = 2 * ((i + 1) % Sides), nextTop = nextBottom + 1;
                triangles.AddRange(new[] { bottom, top, nextTop, bottom, nextTop, nextBottom });
                if (i == 0 || i == Sides - 1) continue;
                triangles.AddRange(new[] { 0, bottom, nextBottom, 1, nextTop, top });
            }

            disc = new Mesh { name = "CoinTouchShape" };
            disc.SetVertices(corners);
            disc.SetTriangles(triangles, 0);
            disc.RecalculateNormals();
            disc.RecalculateBounds();
            AssetDatabase.CreateAsset(disc, ShapePath);
            return disc;
        }
    }
}
