using UnityEngine;

namespace BeyondApe
{
    /// <summary>The project's layers, matching ProjectSettings/TagManager.</summary>
    public static class Layers
    {
        public const int UI = 5, World = 6, SeeThrough = 7, Player = 8, OwnHead = 9, Loading = 10, Mirror = 11;
        /// <summary>Everything hands, bodies and thrown things can bump into.</summary>
        public const int Solid = (1 << World) | (1 << SeeThrough);
        /// <summary>Everything monsters and sound cannot pass through.</summary>
        public const int Opaque = 1 << World;
    }
}
