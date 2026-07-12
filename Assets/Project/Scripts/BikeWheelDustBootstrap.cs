using UnityEngine;
using UnityEngine.SceneManagement;

static class BikeWheelDustBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void RegisterSceneCallback()
    {
        SceneManager.sceneLoaded -= AttachToLoadedScene;
        SceneManager.sceneLoaded += AttachToLoadedScene;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AttachToInitialScene()
    {
        AttachToLoadedScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void AttachToLoadedScene(Scene scene, LoadSceneMode mode)
    {
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return;
        }

        GameObject[] roots = scene.GetRootGameObjects();
        for (int rootIndex = 0; rootIndex < roots.Length; rootIndex++)
        {
            BikeController[] bikes = roots[rootIndex].GetComponentsInChildren<BikeController>(true);
            for (int bikeIndex = 0; bikeIndex < bikes.Length; bikeIndex++)
            {
                if (bikes[bikeIndex].GetComponent<BikeWheelDustController>() == null)
                {
                    bikes[bikeIndex].gameObject.AddComponent<BikeWheelDustController>();
                }
            }
        }
    }
}
