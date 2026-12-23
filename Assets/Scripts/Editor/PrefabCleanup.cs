using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Soroka.EditorTools
{
    /// <summary>
    /// The old chair had a NavMeshAgent, Unity's part for characters that walk by themselves.
    /// It makes chairs push each other away and moves them from where they were placed, so no object may have one.
    /// </summary>
    public static class PrefabCleanup
    {
        /// <summary>Removes the agents from this object and its parts. Returns how many there were.</summary>
        public static int RemoveAgents(GameObject target)
        {
            NavMeshAgent[] agents = target.GetComponentsInChildren<NavMeshAgent>(true);
            foreach (NavMeshAgent agent in agents) Object.DestroyImmediate(agent);
            return agents.Length;
        }

        /// <summary>The same for a saved prefab. The prefab is only saved when something was removed.</summary>
        public static void RemoveAgentsFromPrefab(string path)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (RemoveAgents(contents) == 0) return;
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                Debug.Log($"[Soroka] {path} no longer moves by itself.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
    }
}
