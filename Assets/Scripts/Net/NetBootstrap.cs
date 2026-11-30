using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace ElfWorkshop
{
    // Builds the NetworkManager at runtime so no scene has to change. With Steam running it uses Steam's relay
    // (SteamLobby starts it); otherwise OnlineLobby's UGS session starts it over Relay. Nothing is spawned as a NetworkObject: elves and emergencies
    // travel as small named messages (ElfSync, EmergencySync); gift, paper and tape physics stay local.
    public static class NetBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            if (NetworkManager.Singleton) return;
            Application.runInBackground = true; // keep sending poses when the window loses focus
            var go = new GameObject("Net");
            go.SetActive(false);
            Object.DontDestroyOnLoad(go);
            NetworkTransport transport;
            if (SteamLobby.Init()) transport = go.AddComponent<Netcode.Transports.SteamNetworkingSocketsTransport>(); // Steam relay, P2P to the lobby owner
            else
            {
                var utp = go.AddComponent<UnityTransport>();
                utp.UseWebSockets = Application.platform == RuntimePlatform.WebGLPlayer; // matches Relay's default protocol: wss in browsers, dtls on desktop (Relay bridges them)
                transport = utp;
            }
            var nm = go.AddComponent<NetworkManager>();
            nm.NetworkConfig ??= new NetworkConfig();
            nm.NetworkConfig.NetworkTransport = transport;
            nm.NetworkConfig.EnableSceneManagement = false; // everyone already has the Workshop scene; don't let the host reload it
            nm.NetworkConfig.ConnectionApproval = false;
            go.AddComponent<ElfSync>();
            go.AddComponent<EmergencySync>();
            go.AddComponent<WalletSync>();
            go.AddComponent<CoopSync>();
            go.SetActive(true);
        }
    }
}
