using UnityEngine;

namespace KuroAka
{
    public static class RuntimeBootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            GameObject appRootPrefab = Resources.Load<GameObject>("App/AppRoot");
            GameObject rootObject = Object.Instantiate(appRootPrefab);
            rootObject.name = "AppRoot";

            Object.DontDestroyOnLoad(rootObject);
        }
    }
}
