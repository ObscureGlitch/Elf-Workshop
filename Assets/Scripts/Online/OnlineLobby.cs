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
    // THE SWITCH: when Steam is running (and no -ugs flag), everything below forwards to SteamLobby instead
    // (Steam lobby + overlay invites + Steam relay). shortcut: the UGS path stays until Steam is proven.
    public class OnlineLobby : MonoBehaviour
    {
        const string StateKey = "state", SeedKey = "seed", ScoresKey = "scores", NameKey = "name";
        const float PollSeconds = 3f; // the session refresh is rate limited; 2 s already tripped it

        ISession session;
        SteamLobby steam;
        float nextPoll;
        string error = "";

        public bool InSession => steam != null ? steam.InSession : session != null;
        public bool IsHost => steam != null ? steam.IsHost : session != null && session.IsHost;
        public string Code => steam != null ? "Steam (I = invite friends)" : session?.Code ?? "";
        public bool Started => steam != null ? steam.Started : Prop(StateKey) == "playing";
        public int Seed => steam != null ? steam.Seed : int.TryParse(Prop(SeedKey), out var s) ? s : 0;
        public int PlayerCount => steam != null ? steam.PlayerCount : session?.PlayerCount ?? 0;
        public string Error { get => steam != null && steam.Error.Length > 0 ? steam.Error : error; private set => error = value; }

        // One entry per player in join order; LocalIndex is this device's entry.
        public struct Standing { public string id; public int[] rounds; public bool done; }
        public List<Standing> Standings { get; } = new List<Standing>();
        public int LocalIndex { get; private set; } = -1;

        static string carriedMessage; // survives the reload below, shown on the fresh title

        void Awake()
        {
            if (carriedMessage != null) { error = carriedMessage; carriedMessage = null; }
            if (!SteamLobby.Ready) return;
            steam = new SteamLobby();
            steam.HostLeft += BackToTitle;
            NightFlow.InviteFriends = steam.Invite; // pause menu "Invite" opens the Steam overlay
        }

        // Host gone mid-lobby or mid-night: reload the scene, which resets the whole night to the title screen.
        // shortcut: reloads the active scene; once Game Dev's additive split lands, reload its root/bootstrap scene instead.
        void BackToTitle()
        {
            carriedMessage = "The host left the game, so the night ended. Host your own, or wait for an invite.";
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
        void Start() => steam?.JoinFromCommandLine();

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
            if (steam != null) { bool ok = await steam.Host(); Refresh(); return ok; }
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
            if (steam != null) { Error = "On Steam, join through a friend's invite (or Join game in your friends list)."; return false; }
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
            if (steam != null) { steam.StartNight(); return; }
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
            var value = string.Join(",", rounds) + (done ? "|done" : "");
            if (steam != null) { steam.PostScores(value); return; }
            if (session == null) return;
            session.CurrentPlayer.SetProperty(ScoresKey, new PlayerProperty(value, VisibilityPropertyOptions.Member));
            try { await session.SaveCurrentPlayerDataAsync(); }
            catch (Exception e) { Error = "Score didn't send: " + e.GetBaseException().Message; }
        }

        public async Task Leave()
        {
            steam?.Leave();
            var s = session; session = null; Standings.Clear(); LocalIndex = -1;
            if (s != null) try { await s.LeaveAsync(); } catch { /* already gone */ }
        }

        void Update()
        {
            if (steam != null)
            {
                steam.Tick();
                if (steam.InSession) { LocalIndex = steam.ReadStandings(Standings); if (!steam.Started && UnityEngine.InputSystem.Keyboard.current?.iKey.wasPressedThisFrame == true) steam.Invite(); }
                return;
            }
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
            if (steam != null) { if (steam.InSession) LocalIndex = steam.ReadStandings(Standings); return; }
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

        void OnDestroy()
        {
            _ = Leave();
            if (steam == null) return;
            if (NightFlow.InviteFriends == (Action)steam.Invite) NightFlow.InviteFriends = null;
            steam.Dispose();
        }
    }
}
