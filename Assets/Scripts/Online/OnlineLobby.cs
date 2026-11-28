using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace ElfWorkshop
{
    // Online night for players on their own devices. Only the night is shared, not physics:
    // the host creates a game with a join code and starts it with a seed (same toys for everyone);
    // each device plays its own 5 rounds and posts its round scores; everyone reads everyone's
    // totals, and the finale waits until all players are done.
    // When the night starts the host also opens a Relay network on the session (Net/) so elves see each other
    // and share emergencies; the lobby itself never depends on it.
    public class OnlineLobby : MonoBehaviour
    {
        const string StateKey = "state", SeedKey = "seed", ScoresKey = "scores", NameKey = "name";
        const float PollSeconds = 3f; // the session refresh is rate limited; 2 s already tripped it

        ISession session;
        float nextPoll;

        public bool InSession => session != null;
        public bool IsHost => session != null && session.IsHost;
        public string Code => session?.Code ?? "";
        public bool Started => Prop(StateKey) == "playing";
        public int Seed => int.TryParse(Prop(SeedKey), out var s) ? s : 0;
        public int PlayerCount => session?.PlayerCount ?? 0;
        public string Error { get; private set; } = "";

        // One entry per player in join order; LocalIndex is this device's entry.
        public struct Standing { public string id; public int[] rounds; public bool done; }
        public List<Standing> Standings { get; } = new List<Standing>();
        public int LocalIndex { get; private set; } = -1;

        async Task<bool> SignIn()
        {
            try
            {
                // A fresh sign-in profile per launch: two tabs (or a rejoin) count as separate elves,
                // otherwise the service sees the same anonymous player and refuses the join.
                // shortcut: no persistent identity; add a saved profile if progress ever needs to follow a player.
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync(new InitializationOptions().SetProfile("elf" + UnityEngine.Random.Range(0, int.MaxValue)));
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
                return true;
            }
            catch (Exception e) { Error = "Couldn't reach Unity services: " + e.GetBaseException().Message; return false; }
        }

        public async Task<bool> Host()
        {
            Error = "";
            if (!await SignIn()) return false;
            try
            {
                session = await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions { MaxPlayers = 4, IsPrivate = true });
                var host = session.AsHost();
                host.SetProperty(StateKey, new SessionProperty("lobby", VisibilityPropertyOptions.Member));
                await host.SavePropertiesAsync();
                Refresh();
                return true;
            }
            catch (Exception e) { Error = "Couldn't host: " + e.GetBaseException().Message; session = null; return false; }
        }

        public async Task<bool> Join(string code)
        {
            Error = "";
            if (!await SignIn()) return false;
            try
            {
                session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpperInvariant());
                Refresh();
                return true;
            }
            catch (Exception e) { Error = "Couldn't join " + code + ": " + e.GetBaseException().Message; session = null; return false; }
        }

        // Host only: lock the room and start everyone with the same seed.
        public async Task StartNight()
        {
            if (!IsHost) return;
            var host = session.AsHost();
            host.IsLocked = true;
            host.SetProperty(SeedKey, new SessionProperty(UnityEngine.Random.Range(1, int.MaxValue).ToString(), VisibilityPropertyOptions.Member));
            host.SetProperty(StateKey, new SessionProperty("playing", VisibilityPropertyOptions.Member));
            try { await host.SavePropertiesAsync(); }
            catch (System.Exception e) { Error = "Couldn't start the night: " + e.Message; Debug.LogWarning(e); return; }
            _ = StartNetwork(host); // netcode hook
        }

        // Netcode hook: start Relay only now that everyone is in, so a network that blocks Relay
        // (some firewalls do) only loses the synced elves, never the lobby, seed or scores.
        // Joined players connect by themselves when the session's network appears.
        static async Task StartNetwork(IHostSession host)
        {
            try { await host.Network.StartRelayNetworkAsync(new RelayNetworkOptions()); }
            catch (Exception e) { Debug.LogWarning("Elves won't sync (Relay unreachable): " + e.GetBaseException().Message); return; }
            // Relay can also fail a minute later (blocked ports): withdraw the network from the session,
            // otherwise every joined player retries the dead join code on each lobby poll.
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (!nm) return;
            Action withdraw = null;
            withdraw = async () =>
            {
                nm.OnTransportFailure -= withdraw; // one shot
                try { host.SetProperty("_session_network", null); await host.SavePropertiesAsync(); } // Multiplayer Services' network key
                catch (Exception e) { Debug.LogWarning("Couldn't withdraw the failed network: " + e.GetBaseException().Message); }
            };
            nm.OnTransportFailure += withdraw;
        }

        // After each round: post this device's scores so far, e.g. "540,501" (+"|done" at the end).
        public async Task PostScores(IReadOnlyList<int> rounds, bool done)
        {
            if (session == null) return;
            var value = string.Join(",", rounds) + (done ? "|done" : "");
            session.CurrentPlayer.SetProperty(ScoresKey, new PlayerProperty(value, VisibilityPropertyOptions.Member));
            try { await session.SaveCurrentPlayerDataAsync(); }
            catch (Exception e) { Error = "Score didn't send: " + e.GetBaseException().Message; }
        }

        public async Task Leave()
        {
            var s = session; session = null; Standings.Clear(); LocalIndex = -1;
            if (s != null) try { await s.LeaveAsync(); } catch { /* already gone */ }
        }

        void Update()
        {
            if (session == null || Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + PollSeconds;
            _ = Poll();
        }

        async Task Poll()
        {
            try { await session.RefreshAsync(); Refresh(); Error = ""; }
            catch (Exception e)
            {
                var msg = e.GetBaseException().Message;
                if (msg.Contains("rate_limited")) { nextPoll = Time.unscaledTime + PollSeconds * 2; return; } // just back off
                Error = "Connection trouble: " + msg;
            }
        }

        void Refresh()
        {
            if (session == null) return;
            Standings.Clear();
            LocalIndex = -1;
            foreach (var p in session.Players)
            {
                var st = new Standing { id = p.Id, rounds = Array.Empty<int>() };
                if (p.Properties != null && p.Properties.TryGetValue(ScoresKey, out var prop) && !string.IsNullOrEmpty(prop.Value))
                    (st.rounds, st.done) = ParseScores(prop.Value);
                if (p.Id == session.CurrentPlayer.Id) LocalIndex = Standings.Count;
                Standings.Add(st);
            }
        }

        public static (int[] rounds, bool done) ParseScores(string value)
        {
            bool done = value.EndsWith("|done");
            var body = done ? value.Substring(0, value.Length - 5) : value;
            if (body.Length == 0) return (Array.Empty<int>(), done);
            var parts = body.Split(',');
            var rounds = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++) int.TryParse(parts[i], out rounds[i]);
            return (rounds, done);
        }

        public static int Total(Standing s) { int t = 0; foreach (var r in s.rounds) t += r; return t; }

        string Prop(string key) =>
            session != null && session.Properties != null && session.Properties.TryGetValue(key, out var p) ? p.Value : null;

        void OnDestroy() { _ = Leave(); }
    }
}
