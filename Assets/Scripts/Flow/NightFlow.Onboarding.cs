using UnityEngine;
using UnityEngine.InputSystem;

namespace ElfWorkshop
{
    // Onboarding M1 (vault/Design/Spec-Onboarding.md): the guided first round (night 1, round 1, Block Tower, no clocks,
    // no emergency), one instruction at a time; the next-step arrow that fades as the player gets good; one-time prompts.
    // Texts are drafts (UI Text.md keys to come). Saved in SaveGame: tutorialDone, shownPrompts, cleanGifts.
    public partial class NightFlow
    {
        public event System.Action<int> TutorialStep;   // (step 0-9) for Netcode / the TV ("Mo: step 4 of 9")
        public bool Guided => guided;

        bool guided, tutSkip, tutTaped, tutHooked, stageOverPar, tutRunHint;
        int tutStep = -1;
        float tutStepStart, lastProgress;
        Vector3 tutStartPos; float tutStartYaw;
        int progressSig = -1;

        // One-time prompts (bit in SaveGame.shownPrompts).
        const int PromptEmergency = 0, PromptPileUp = 1, PromptRun = 2, PromptShop = 3, PromptClocks = 4;

        static readonly string[] TutHead =
        {
            "Welcome, elf! Let's make your first toy.", "Find the parts!", "{0} of {1} parts found",
            "All parts found! Back to your bench.", "Build it at your bench!", "Now wrap it!", "Tape holds it tight.",
            "Send it to Santa!", "Carry it to your belt.", "+{0} coins! That's how we hit the quota.",
        };
        static string[] TutHint => new[]
        {
            "Look around with the mouse. <b>WASD</b> to move.", "Follow the arrow and beams", $"<b>{Controls.Key(Controls.Interact)}</b> to pick up",
            "Your bench is the one with the ghost", $"<b>{Controls.Key(Controls.Interact)}</b> at your bench to place the next part", $"<b>{Controls.Key(Controls.Fold)}</b> each flap to fold it",
            $"Press <b>{Controls.Key(Controls.Tape)}</b>, hold <b>{Controls.Key(Controls.Fold)}</b> and drag across a flap, release to cut", $"<b>{Controls.Key(Controls.Interact)}</b> to pick up your gift",
            $"<b>{Controls.Key(Controls.Interact)}</b> to drop it on your belt", "",
        };

        bool GuidedRound(int round) => night == 1 && round == 1 && !SaveGame.Current.tutorialDone;

        bool Once(int bit)
        {
            var d = SaveGame.Current;
            if ((d.shownPrompts & (1 << bit)) != 0) return false;
            d.shownPrompts |= 1 << bit; SaveGame.Save();
            return true;
        }

        void TutBegin()
        {
            tutSkip = tutTaped = false;
            tutRunHint = Once(PromptRun); // "hold Shift to run", shown during step 0 once per player
            if (!tutHooked) { tutHooked = true; wrapStation.FlapTaped += _ => tutTaped = true; }
            tutStartPos = elf.transform.position; tutStartYaw = elf.transform.eulerAngles.y;
            TutSet(0);
        }

        void TutSet(int step)
        {
            tutStep = step; tutStepStart = Time.time;
            SessionLog.Log("tutorial_step", $"step {step}", Time.timeSinceLevelLoad);
            TutorialStep?.Invoke(step);
            if (tv && step < 9) tv.Flash(Head(step));
        }

        string Head(int step) => step == 2 ? string.Format(TutHead[2], currentToy.Placed + bag.Count, currentToy.Required) : TutHead[step];

        // Every frame of the guided round, after the stage hints: advance the step and show only its hint.
        void TutTick()
        {
            if (!guided || tutStep < 0 || tutStep > 8 || !currentToy) return;
            int have = currentToy.Placed + bag.Count;
            bool done = tutStep switch
            {
                0 => Time.time - tutStepStart > 3f && (Vector3.Distance(elf.transform.position, tutStartPos) > 1f
                         || Mathf.Abs(Mathf.DeltaAngle(elf.transform.eulerAngles.y, tutStartYaw)) > 30f),
                1 => have > 0,
                2 => have >= currentToy.Required,
                3 => Vector3.Distance(elf.transform.position, toySpot.position) < 2f || currentToy.Complete,
                4 => currentToy.Complete,
                5 => wrapStation.FlapCount > 0 && wrapStation.FlapsFolded == wrapStation.FlapCount,
                6 => tutTaped,
                7 => carryingGift,
                _ => false, // 8 ends with the hand-in (TutFinish)
            };
            if (done) { TutSet(tutStep + 1); return; }
            if (tutStep == 2 && tv && Time.frameCount % 30 == 0) tv.Flash(Head(2)); // re-count after each pickup

            float idle = Time.time - tutStepStart;
            string hint = TutHint[tutStep] + (tutStep == 0 && tutRunHint ? $"   ·   hold <b>{Controls.Key(Controls.Sprint)}</b> to run" : "");
            if (idle > 30f) hint += "\n<b>Need a hand? Follow the arrow</b>";
            if (events && events.Blocking) return; // an emergency's line wins (none in the guided round, but just in case)
            hintText.text = CaptureHint + $"<b>{Head(tutStep)}</b>\n" + hint;
            hintText.transform.localScale = Vector3.one * (idle > 15f ? 1f + 0.06f * Mathf.Abs(Mathf.Sin(Time.time * 4f)) : 1f);
        }

        // Step 9: the gift was sent; the coins and the quota bar get a 4 s spotlight. The tutorial is then done.
        System.Collections.IEnumerator TutFinish(int coins)
        {
            hintText.transform.localScale = Vector3.one;
            if (!guided) yield break;
            SaveGame.Current.tutorialDone = true; SaveGame.Save();
            guided = false;
            if (tutSkip) { SessionLog.Log("tutorial_skipped", "in round 1", tutStep); yield break; }
            TutSet(9);
            string head = string.Format(TutHead[9], coins);
            if (tv) tv.Flash(head);
            hintText.text = CaptureHint + $"<b>{head}</b>";
            var bar = quotaBar ? quotaBar.transform : null;
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                if (bar) bar.localScale = Vector3.one * (1f + 0.12f * Mathf.Abs(Mathf.Sin(t * 5f)));
                yield return null;
            }
            if (bar) bar.localScale = Vector3.one;
            hintText.text = "";
        }

        // Title (first launch) or the pause menu during the guided round. In the round: jump to round 2, round 1 pays 0.
        public void SkipTutorial()
        {
            SaveGame.Current.tutorialDone = true; SaveGame.Save();
            if (guided && InRound) { tutSkip = true; SetPaused(false); }
            else SessionLog.Log("tutorial_skipped", "title", 0);
        }

        // ---- the next-step arrow: fades with cleanGifts (0-2 full, 3-5 half, 6+ hidden unless stuck 10 s) ----
        float GuideAlpha()
        {
            if (guided) return 1f;
            switch (GameSettings.Current.guide)
            {
                case 0: return 1f;   // always on
                case 2: return 0f;   // off
            }
            int clean = SaveGame.Current.cleanGifts;
            if (clean <= 2) return 1f;
            if (clean <= 5) return 0.5f;
            return Time.time - lastProgress > 10f ? 1f : 0f; // the stuck cue
        }

        // Called every round frame via UpdatePartArrow: anything that moves the gift along counts as progress.
        void TrackProgress()
        {
            int sig = (int)CurrentStage * 1000 + (currentToy ? currentToy.Placed * 100 : 0) + bag.Count * 10 + wrapStation.FlapsFolded;
            if (sig != progressSig) { progressSig = sig; lastProgress = Time.time; }
        }

        // A gift finished with every stage inside its par, without the arrow's help, counts toward fading it.
        void CountCleanGift(bool autoSent)
        {
            bool clean = !guided && clocks && !autoSent && !stageOverPar && elapsed - stageStart <= Tuning.Par(CurrentStage, currentToy.Required);
            if (clean) { SaveGame.Current.cleanGifts++; SaveGame.Save(); }
            stageOverPar = false;
        }
    }
}
