using UnityEngine;

// 싱글톤 템플릿

namespace KuroAka
{
    public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static T s_instance;

        public static T Instance => s_instance;
        public static bool IsInitialized => s_instance != null;
        protected virtual void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }

            s_instance = this as T;

            DontDestroyOnLoad(gameObject);
        }
        protected virtual void OnDestroy()
        {
            if (s_instance == this)
            {
                s_instance = null;
            }
        }
    }
}
