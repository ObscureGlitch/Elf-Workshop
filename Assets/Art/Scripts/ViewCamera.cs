using UnityEngine;

namespace ElfWorkshop
{
    // The camera the player is looking through. Camera.main is the tagged overview camera, and it is null in
    // first person (the elf's eye camera is untagged), so fall back to the enabled camera with the highest depth.
    public static class ViewCamera
    {
        public static Camera Get()
        {
            var main = Camera.main;
            if (main && main.isActiveAndEnabled) return main;
            Camera best = null;
            foreach (var c in Camera.allCameras) if (!best || c.depth > best.depth) best = c;
            return best;
        }
    }
}
