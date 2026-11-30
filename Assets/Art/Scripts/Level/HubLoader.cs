using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElfWorkshop
{
    // Loads the hub (Assets/Scenes/Env_Hub.unity) next to the workshop, so the house is one seamless space with no
    // loading screen (Spec-Hub §1). Lives on LVL_Grand, which every Workshop.unity already has. If both scenes are
    // already open (editing them together in the Editor), it does nothing.
    public class HubLoader : MonoBehaviour
    {
        const string HubScene = "Env_Hub";

        void Awake()
        {
            if (!SceneManager.GetSceneByName(HubScene).isLoaded)
                SceneManager.LoadScene(HubScene, LoadSceneMode.Additive);
        }
    }
}
