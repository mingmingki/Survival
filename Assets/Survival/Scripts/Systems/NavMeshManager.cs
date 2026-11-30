using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Survival
{
    /// <summary>
    /// Builds the zombies' walking map (NavMesh) at runtime in a square around the player,
    /// and rebuilds it in the background as the player moves or buildings load.
    /// </summary>
    public class NavMeshManager : MonoBehaviour
    {
        NavMeshData data;
        NavMeshDataInstance instance;
        readonly List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
        readonly List<NavMeshBuildMarkup> markups = new List<NavMeshBuildMarkup>();
        AsyncOperation op;
        Vector3 center = new Vector3(99999, 0, 99999);
        Transform target;
        bool dirty;
        float dirtyTimer;

        public const float AgentRadius = 0.3f;
        public const float AgentHeight = 1.8f;

        public bool Ready { get; private set; }

        public void Init(Transform player)
        {
            target = player;
            data = new NavMeshData(0);
            instance = NavMesh.AddNavMeshData(data);
        }

        static NavMeshBuildSettings Settings()
        {
            var s = NavMesh.GetSettingsByID(0);
            s.agentRadius = AgentRadius;
            s.agentHeight = AgentHeight;
            s.agentClimb = 0.45f;
            s.agentSlope = 42f;
            s.overrideVoxelSize = true;
            s.voxelSize = 0.15f;
            s.minRegionArea = 1.5f;
            return s;
        }

        Bounds BoundsAround(Vector3 p)
        {
            float half = GameConfig.NavMeshHalfSize;
            var c = new Vector3(Mathf.Round(p.x / 5f) * 5f, p.y, Mathf.Round(p.z / 5f) * 5f);
            center = c;
            return new Bounds(new Vector3(c.x, Mathf.Max(20f, c.y), c.z), new Vector3(half * 2f, 110f, half * 2f));
        }

        /// <summary>Blocking build, used once behind the loading screen.</summary>
        public void BuildNow()
        {
            if (target == null) return;
            var b = BoundsAround(target.position);
            NavMeshBuilder.CollectSources(b, Layers.NavMeshSources, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
            NavMeshBuilder.UpdateNavMeshData(data, Settings(), sources, b);
            Ready = true;
        }

        public void MarkDirty() { dirty = true; dirtyTimer = 1.5f; }

        void Update()
        {
            if (target == null || data == null) return;
            if (op != null && !op.isDone) return;
            if (op != null) { op = null; Ready = true; }

            Vector3 p = target.position;
            Vector3 d = p - center; d.y = 0;
            bool moved = d.magnitude > GameConfig.NavMeshRebuildMove;
            if (dirty) dirtyTimer -= Time.deltaTime;
            if (moved || (dirty && dirtyTimer <= 0f))
            {
                dirty = false;
                var b = BoundsAround(p);
                NavMeshBuilder.CollectSources(b, Layers.NavMeshSources, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
                op = NavMeshBuilder.UpdateNavMeshDataAsync(data, Settings(), sources, b);
            }
        }

        void OnDestroy()
        {
            if (instance.valid) instance.Remove();
        }
    }
}
