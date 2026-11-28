using System;
using UnityEngine;

namespace ElfWorkshop
{
    // Owns the night: N rounds, per-player totals, Golden Hat and Coal Elf. Logic only, no UI.
    // The scoreboard UI should subscribe to the events and read Totals.
    public class RoundManager : MonoBehaviour
    {
        [SerializeField, Range(1, 4)] int playerCount = 2;
        [SerializeField, Min(1)] int roundsPerNight = 5;

        int[] totals = new int[0];
        int[] roundScores = new int[0];
        bool nightRunning;

        public int CurrentRound { get; private set; }           // 1-based, 0 before StartNight
        public int PlayerCount => playerCount;
        public int RoundsPerNight => roundsPerNight;
        public int[] Totals => (int[])totals.Clone();

        public event Action<int> RoundStarted;                   // round number
        public event Action<int[]> RoundEnded;                   // each player's score for that round
        public event Action<int, int> NightEnded;                // goldenHatPlayer, coalElfPlayer

        // Player count is picked on the title screen, so it can't only come from the Inspector.
        public void StartNight(int players)
        {
            playerCount = Mathf.Clamp(players, 1, 4); // 1 = solo (no Coal Elf)
            StartNight();
        }

        public void StartNight()
        {
            totals = new int[playerCount];
            CurrentRound = 0;
            nightRunning = true;
            StartRound();
        }

        // Call once per player when their gift has been judged.
        public void SubmitScore(int player, int score)
        {
            RequireRunning();
            if (player < 0 || player >= playerCount) throw new ArgumentOutOfRangeException(nameof(player));
            roundScores[player] = Math.Max(0, score);
        }

        // Adds the round to the totals; starts the next round or ends the night.
        public void EndRound()
        {
            RequireRunning();
            for (int i = 0; i < playerCount; i++) totals[i] += roundScores[i];
            RoundEnded?.Invoke((int[])roundScores.Clone());

            if (CurrentRound >= roundsPerNight) EndNight();
            else StartRound();
        }

        void StartRound()
        {
            CurrentRound++;
            roundScores = new int[playerCount];
            RoundStarted?.Invoke(CurrentRound);
        }

        void EndNight()
        {
            nightRunning = false;
            int best = 0, worst = 0;
            // shortcut: ties go to the lowest player index, add a tiebreak round if it ever matters
            for (int i = 1; i < playerCount; i++)
            {
                if (totals[i] > totals[best]) best = i;
                if (totals[i] < totals[worst]) worst = i;
            }
            NightEnded?.Invoke(best, worst);
        }

        void RequireRunning()
        {
            if (!nightRunning) throw new InvalidOperationException("No night in progress. Call StartNight first.");
        }
    }
}
