using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Netcode.Transports;
using Steamworks;
using Unity.Netcode;
using UnityEngine;

namespace ElfWorkshop
{
    // Steam online (OnlineLobby forwards here when Steam is running): a friends-only Steam lobby carries the
    // night (state, seed, everyone's scores); friends join through the Steam overlay invite or "Join game" in
    // the friends list; the lobby owner is the NGO host over Steam's relay (SteamNetworkingSockets transport).
    public class SteamLobby : IDisposable
    {
        const string GameKey = "game", GameId = "elfworkshop"; // app 480 is shared by every developer: only join our lobbies

        public static bool Ready { get; private set; }

        // Called once by NetBootstrap before the scene loads. False (no Steam, or -ugs) keeps the UGS path.
        public static bool Init()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-ugs") >= 0) return false;
            try
            {
                // shortcut: no SteamAPI.RestartAppIfNecessary while we're on test app 480; add it with our real app id.
                Ready = SteamAPI.Init();
            }
            catch (Exception e) { Debug.LogWarning("Steam unavailable: " + e.Message); Ready = false; }
            if (Ready) Application.quitting += SteamAPI.Shutdown;
            else Debug.Log("Steam isn't running: online uses Unity lobbies (join codes).");
            return Ready;
        }

        CSteamID lobby = CSteamID.Nil, owner = CSteamID.Nil;
        TaskCompletionSource<bool> pending;
        readonly CallResult<LobbyCreated_t> created;
        readonly CallResult<LobbyEnter_t> entered;
        readonly Callback<GameLobbyJoinRequested_t> joinRequested; // kept alive: Steam drops collected callbacks
        readonly Callback<LobbyChatUpdate_t> memberChanged;

        // The host left, crashed or the connection dropped: OnlineLobby sends everyone back to the title.
        public event Action HostLeft;

        public string Error { get; private set; } = "";
        public bool InSession => lobby.IsValid();
        public bool IsHost => InSession && SteamMatchmaking.GetLobbyOwner(lobby) == SteamUser.GetSteamID();
        public bool Started => Data("state") == "playing";
        public int Seed => int.TryParse(Data("seed"), out var s) ? s : 0;
        public int PlayerCount => InSession ? SteamMatchmaking.GetNumLobbyMembers(lobby) : 0;

        public SteamLobby()
        {
            created = CallResult<LobbyCreated_t>.Create(OnCreated);
            entered = CallResult<LobbyEnter_t>.Create(OnEntered);
            joinRequested = Callback<GameLobbyJoinRequested_t>.Create(r => _ = Join(r.m_steamIDLobby));
            memberChanged = Callback<LobbyChatUpdate_t>.Create(OnMemberChanged);
            NetworkManager.Singleton.OnClientStopped += OnClientStopped;
        }

        // OnlineLobby is rebuilt with its scene, so drop our Steam callbacks with it (old ones would still fire).
        public void Dispose()
        {
            created.Dispose(); entered.Dispose(); joinRequested.Dispose(); memberChanged.Dispose();
            if (NetworkManager.Singleton) NetworkManager.Singleton.OnClientStopped -= OnClientStopped;
        }

        const uint Gone = (uint)(EChatMemberStateChange.k_EChatMemberStateChangeLeft | EChatMemberStateChange.k_EChatMemberStateChangeDisconnected
                               | EChatMemberStateChange.k_EChatMemberStateChangeKicked | EChatMemberStateChange.k_EChatMemberStateChangeBanned);

        void OnMemberChanged(LobbyChatUpdate_t u)
        {
            if (u.m_ulSteamIDLobby == lobby.m_SteamID && u.m_ulSteamIDUserChanged == owner.m_SteamID && (u.m_rgfChatMemberStateChange & Gone) != 0) HostLost();
        }

        // A client's NGO stops without us asking: the host quit, crashed or timed out (Steam's sockets time out in ~10 s).
        void OnClientStopped(bool wasHost) { if (!wasHost) HostLost(); }

        void HostLost()
        {
            if (!InSession || owner == SteamUser.GetSteamID()) return; // Leave() clears the lobby first, so our own shutdown never lands here
            Leave();
            HostLeft?.Invoke();
        }

        public void Tick() => SteamAPI.RunCallbacks();

        // Cold start from an invite: Steam launches us with "+connect_lobby <id>".
        public void JoinFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "+connect_lobby");
            if (i >= 0 && i + 1 < args.Length && ulong.TryParse(args[i + 1], out var id)) _ = Join(new CSteamID(id));
        }

        public Task<bool> Host()
        {
            Error = "";
            pending = new TaskCompletionSource<bool>();
            created.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, 4));
            return pending.Task;
        }

        public Task<bool> Join(CSteamID id)
        {
            Error = "";
            if (InSession) return Task.FromResult(false);
            pending = new TaskCompletionSource<bool>();
            entered.Set(SteamMatchmaking.JoinLobby(id));
            return pending.Task;
        }

        void OnCreated(LobbyCreated_t r, bool ioFailure)
        {
            if (ioFailure || r.m_eResult != EResult.k_EResultOK) { Fail("Couldn't host on Steam: " + r.m_eResult); return; }
            lobby = new CSteamID(r.m_ulSteamIDLobby);
            owner = SteamUser.GetSteamID();
            SteamMatchmaking.SetLobbyData(lobby, GameKey, GameId);
            SteamMatchmaking.SetLobbyData(lobby, "state", "lobby");
            if (!NetworkManager.Singleton.StartHost()) { Fail("Couldn't start the Steam host."); return; }
            Entered();
            SteamFriends.ActivateGameOverlayInviteDialog(lobby);
        }

        void OnEntered(LobbyEnter_t r, bool ioFailure)
        {
            var id = new CSteamID(r.m_ulSteamIDLobby);
            if (ioFailure || r.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess) { Fail("Couldn't join that Steam game."); return; }
            if (SteamMatchmaking.GetLobbyData(id, GameKey) != GameId) { SteamMatchmaking.LeaveLobby(id); Fail("That isn't an Elf Workshop game."); return; }
            lobby = id;
            owner = SteamMatchmaking.GetLobbyOwner(lobby);
            var nm = NetworkManager.Singleton;
            ((SteamNetworkingSocketsTransport)nm.NetworkConfig.NetworkTransport).ConnectToSteamID = owner.m_SteamID;
            if (!nm.StartClient()) { Leave(); Fail("Couldn't connect to the host."); return; }
            Entered();
        }

        void Entered()
        {
            SteamFriends.SetRichPresence("status", "Making toys in the Workshop");
            SteamFriends.SetRichPresence("connect", "+connect_lobby " + lobby.m_SteamID); // "Join game" in the friends list
            pending?.TrySetResult(true);
        }

        void Fail(string message)
        {
            Error = message;
            pending?.TrySetResult(false);
        }

        public void Invite() { if (InSession) SteamFriends.ActivateGameOverlayInviteDialog(lobby); }

        public void StartNight()
        {
            if (!IsHost) return;
            SteamMatchmaking.SetLobbyJoinable(lobby, false);
            SteamMatchmaking.SetLobbyData(lobby, "seed", UnityEngine.Random.Range(1, int.MaxValue).ToString());
            SteamMatchmaking.SetLobbyData(lobby, "state", "playing");
        }

        public void PostScores(string value) { if (InSession) SteamMatchmaking.SetLobbyMemberData(lobby, "scores", value); }

        public void Leave()
        {
            if (!InSession) return;
            SteamMatchmaking.LeaveLobby(lobby);
            lobby = owner = CSteamID.Nil;
            SteamFriends.ClearRichPresence();
            if (NetworkManager.Singleton && NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
        }

        // Fills OnlineLobby's standings: one entry per lobby member in join order.
        public int ReadStandings(List<OnlineLobby.Standing> into)
        {
            into.Clear();
            int local = -1;
            var me = SteamUser.GetSteamID();
            for (int i = 0; i < PlayerCount; i++)
            {
                var m = SteamMatchmaking.GetLobbyMemberByIndex(lobby, i);
                var st = new OnlineLobby.Standing { id = m.m_SteamID.ToString(), rounds = Array.Empty<int>() };
                var scores = SteamMatchmaking.GetLobbyMemberData(lobby, m, "scores");
                if (!string.IsNullOrEmpty(scores)) (st.rounds, st.done) = OnlineLobby.ParseScores(scores);
                if (m == me) local = into.Count;
                into.Add(st);
            }
            return local;
        }

        string Data(string key) => InSession ? SteamMatchmaking.GetLobbyData(lobby, key) : null;
    }
}
