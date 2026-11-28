using UnityEngine;

namespace ElfWorkshop
{
    // Anything wrapped onto a toy (a folded flap, a tape strip): Santa's shake rips pieces whose glue
    // is weaker than the force, and the scoring counts and ray-tests them.
    public interface IWrapPiece
    {
        bool Stuck { get; }
        float Glue { get; }
        Transform transform { get; }
        void Detach(Vector3 velocity);
    }
}
