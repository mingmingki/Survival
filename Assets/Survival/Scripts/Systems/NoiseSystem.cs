using System.Collections.Generic;
using UnityEngine;

namespace Survival
{
    /// <summary>Footsteps, fights and doors make noise that nearby zombies can hear.</summary>
    public static class NoiseSystem
    {
        static readonly List<Zombie> listeners = new List<Zombie>();

        public static void Register(Zombie z) { if (!listeners.Contains(z)) listeners.Add(z); }
        public static void Unregister(Zombie z) { listeners.Remove(z); }
        public static IReadOnlyList<Zombie> Zombies => listeners;

        public static void Emit(Vector3 pos, float radius)
        {
            float r2 = radius * radius;
            for (int i = listeners.Count - 1; i >= 0; i--)
            {
                var z = listeners[i];
                if (z == null) { listeners.RemoveAt(i); continue; }
                Vector3 d = z.transform.position - pos;
                // sound carries worse between floors
                d.y *= 2.5f;
                if (d.sqrMagnitude <= r2) z.HearNoise(pos);
            }
        }

        public static void Clear() => listeners.Clear();
    }
}
