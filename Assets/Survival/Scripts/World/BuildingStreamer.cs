using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Survival
{
    /// <summary>Loads building interiors near the player and frees them when far away.</summary>
    public class BuildingStreamer : MonoBehaviour
    {
        readonly List<Building> buildings = new List<Building>();
        Transform target;
        Building current;
        float timer;
        public System.Action Changed;

        public void Register(Building b) => buildings.Add(b);
        public void SetTarget(Transform t) => target = t;
        public IReadOnlyList<Building> Buildings => buildings;

        /// <summary>Synchronously loads everything near a point (used behind the loading screen).</summary>
        public void LoadAllNear(Vector3 pos)
        {
            float r2 = GameConfig.InteriorLoadDistance * GameConfig.InteriorLoadDistance;
            foreach (var b in buildings)
            {
                if (b == null || b.Loaded || b.SqrDistance(pos) > r2) continue;
                var it = b.Load();
                while (it.MoveNext()) { }
            }
        }

        void Update()
        {
            if (target == null) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 0.4f;

            Vector3 pos = target.position;
            float load2 = GameConfig.InteriorLoadDistance * GameConfig.InteriorLoadDistance;
            float unload2 = GameConfig.InteriorUnloadDistance * GameConfig.InteriorUnloadDistance;
            bool changed = false;
            Building nearest = null;
            float nearestD = float.MaxValue;
            foreach (var b in buildings)
            {
                if (b == null) continue;
                float d = b.SqrDistance(pos);
                if ((b.Loaded || b.Loading) && d > unload2 && b != current)
                {
                    b.Unload();
                    changed = true;
                }
                else if (!b.Loaded && !b.Loading && d < load2 && d < nearestD)
                {
                    nearest = b;
                    nearestD = d;
                }
            }
            if (changed) Changed?.Invoke();
            if (current == null && nearest != null) StartCoroutine(LoadRoutine(nearest));
        }

        IEnumerator LoadRoutine(Building b)
        {
            current = b;
            yield return b.Load();
            current = null;
            timer = 0f;
            Changed?.Invoke();
        }
    }
}
