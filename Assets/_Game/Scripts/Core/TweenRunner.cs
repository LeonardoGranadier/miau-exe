using UnityEngine;

namespace ElGato
{
    // Hidden host for Tween coroutines. Lives in the current scene, so a scene reload stops every tween.
    public class TweenRunner : MonoBehaviour
    {
        static TweenRunner _instance;

        public static TweenRunner Instance
        {
            get
            {
                if (_instance == null) _instance = new GameObject("[Tweens]").AddComponent<TweenRunner>();
                return _instance;
            }
        }
    }
}
