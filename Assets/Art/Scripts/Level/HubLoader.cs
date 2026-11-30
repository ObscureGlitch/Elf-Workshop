using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElfWorkshop
{
    // Loads the hub (Env_Hub) and the L2 spaces (Env_L2: warehouse, paint shop, dock, courtyard, stables, attic) next to
    // the workshop, so the house is one seamless space with no loading screen (Spec-Hub §1, Map-v3). Lives on LVL_Grand,
    // which every Workshop.unity already has. A scene that's already open (editing them together) is skipped.
    public class HubLoader : MonoBehaviour
    {
        static readonly string[] Scenes = { "Env_Hub", "Env_L2" };

        void Awake()
        {
            foreach (var s in Scenes)
                if (!SceneManager.GetSceneByName(s).isLoaded && Application.CanStreamedLevelBeLoaded(s))
                    SceneManager.LoadScene(s, LoadSceneMode.Additive);
        }
    }
}
