using System;

namespace BoomeGranate
{
    /// <summary>Burns for a random time between two limits. Every length is equally likely.</summary>
    public sealed class Fuse
    {
        public readonly float Length;
        public float Burned { get; private set; }
        public bool Paused;
        public bool Out { get { return Burned >= Length; } }

        public Fuse(float min, float max, Random random)
        {
            Length = min + (float)random.NextDouble() * (max - min);
        }

        /// <summary>Returns true on the one call that burns the last of the fuse.</summary>
        public bool Burn(float seconds)
        {
            if (Paused || Out) return false;
            Burned += seconds;
            return Out;
        }
    }
}
