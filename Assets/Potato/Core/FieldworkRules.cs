using System;

namespace Potato
{
    // Partial watering belongs to a specific bed. Stopping the pour never undoes a row.
    public sealed class Irrigation
    {
        readonly float[] coverage = new float[3];
        public float this[int i] => coverage[i];

        public void Clear() => Array.Clear(coverage, 0, coverage.Length);

        public bool Pour(float seconds, float x)
        {
            // A broad spray lets a stationary player finish. Sweeping uses the full flow.
            int nearest = x < -.305f ? 0 : x > .305f ? 2 : 1;
            for (int i = 0; i < 3; i++)
            {
                float rate = i == nearest ? 4.8f : 1.15f;
                coverage[i] = Math.Min(1, coverage[i] + Math.Max(0, seconds) * rate);
            }
            return coverage[0] >= 1 && coverage[1] >= 1 && coverage[2] >= 1;
        }
    }

    public static class HarvestLift
    {
        public static float Strength(float seconds, float upwardDegrees)
            => Math.Min(1, Math.Max(0, seconds / .55f) + Math.Max(0, upwardDegrees / 18f));

        // Modify only the freshly unearthed crop, never the older loose items around it.
        public static void Apply(Farm f, int first, float strength, float towardX, float towardZ)
        {
            float boost = Math.Min(1, Math.Max(0, strength));
            for (int i = first; i < f.loose.Count; i++)
            {
                var p = f.loose[i];
                p.vx += towardX * boost * .56f;
                p.vz += towardZ * boost * .56f;
                p.vy += boost * 1.08f;
                p.wx *= 1 + .6f * boost;
                p.wz *= 1 + .6f * boost;
            }
        }
    }
}
