using UnityEngine;

namespace Bubble3D
{
    // Starts the game automatically when you press Play, in any scene (even an empty one).
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (Object.FindAnyObjectByType<GameController>() != null) return;
            new GameObject("Bubble Shooter 3D").AddComponent<GameController>();
        }
    }
}
