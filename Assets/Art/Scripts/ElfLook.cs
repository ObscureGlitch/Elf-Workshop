using UnityEngine;

namespace ElfWorkshop
{
    // On Elf_P1..P4 (added by the model builder). Visual only:
    //   look.SetGolden(true);   // the winner: own hat hidden, glowing Golden Hat on
    //   look.SetCoal(true);     // the Coal Elf: soot smudges and a little smoke puff
    public class ElfLook : MonoBehaviour
    {
        [SerializeField] GameObject goldenHat;
        [SerializeField] GameObject coalSmudge;
        [SerializeField] GameObject[] ownHat;   // band, cone(s), bells, pom: hidden while the Golden Hat is on

        public void SetGolden(bool on)
        {
            if (goldenHat) goldenHat.SetActive(on);
            foreach (var h in ownHat) if (h) h.SetActive(!on);
        }

        public void SetCoal(bool on)
        {
            if (coalSmudge) coalSmudge.SetActive(on);
        }

        public void ResetLook() { SetGolden(false); SetCoal(false); }

        // Called by the builder so prefabs come wired.
        public void Wire(GameObject golden, GameObject coal, GameObject[] hat) { goldenHat = golden; coalSmudge = coal; ownHat = hat; }
    }
}
