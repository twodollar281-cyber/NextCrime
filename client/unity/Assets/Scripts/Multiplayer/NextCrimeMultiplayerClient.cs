using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using NextCrime.Story;

namespace NextCrime.Multiplayer
{
    /// <summary>
    /// Unity UDP client for the Rust authoritative movement service.
    /// A short-lived server-signed guest ticket is obtained over HTTPS before
    /// the UDP session can be created. No server signing secret is shipped in the app.
    /// </summary>
    public sealed class NextCrimeMultiplayerClient : MonoBehaviour
    {
        public static NextCrimeMultiplayerClient Instance { get; private set; }
        [Serializable] private sealed class AccountAuthRequest { public string username; public string password; }
        [Serializable] private sealed class AccountAuthResponse { public string token; public string playerId; public string displayName; public int expiresInSeconds; }
        private sealed class RemotePlayer
        {
            public GameObject gameObject;
            public Vector3 target;
            public float targetYaw;
            public float lastSeen;
        }

        [Header("Server")]
        [SerializeField] private string authBaseUrl = "https://your-domain.example";
        [SerializeField] private string udpHost = "your-domain.example";
        [SerializeField] private int udpPort = 9000;
        [SerializeField] private string guestName = "Guest";
        [Header("Replication")]
        [SerializeField] private float inputSendInterval = .05f;
        [SerializeField] private float heartbeatInterval = 1f;
        [SerializeField] private float remoteInterpolation = 12f;
        private UdpClient udp;
        private IPEndPoint serverEndpoint;
        private Transform localPlayer;
        private readonly Dictionary<ulong,RemotePlayer> remotePlayers = new Dictionary<ulong,RemotePlayer>();
        private ulong sessionId;
        private ulong inputSequence;
        private ulong lastServerTick;
        private float nextInputAt;
        private float nextHeartbeatAt;
        private float connectionDeadline;
        private float lastServerPacketAt;
        private bool connecting;
        private bool connected;
        private Coroutine connectionRoutine;
        private string accountPassword;
        private string authToken;
        private string authenticatedDisplayName = "Guest";

        public bool IsConnected => connected;
        public string Status { get; private set; } = "OFFLINE";
        public event Action<string> StatusChanged;
        public event Action<ulong,Vector3> RemotePlayerUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            guestName = PlayerPrefs.GetString("NextCrime.Multiplayer.GuestName", guestName);
        }

        public void Configure(string httpBaseUrl, string host, int port, string playerName, string password)
        {
            authBaseUrl = (httpBaseUrl ?? string.Empty).TrimEnd('/');
            udpHost = (host ?? string.Empty).Trim();
            udpPort = Mathf.Clamp(port, 1, 65535);
            guestName = SanitizeName(playerName);
            accountPassword = password ?? string.Empty;
            PlayerPrefs.SetString("NextCrime.Multiplayer.GuestName", guestName);
            PlayerPrefs.Save();
        }

        public void Connect(bool createAccount = false)
        {
            if (connecting || connected) return;
            if (string.IsNullOrWhiteSpace(authBaseUrl) || string.IsNullOrWhiteSpace(udpHost))
            {
                SetStatus("SERVER ADDRESS REQUIRED");
                return;
            }
            bool validUri = Uri.TryCreate(authBaseUrl, UriKind.Absolute, out var parsedUri);
            bool localDevelopment = validUri && parsedUri.IsLoopback;
            if (!validUri || (!string.Equals(parsedUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
                !localDevelopment))
            {
                SetStatus("HTTPS REQUIRED FOR PUBLIC AUTH");
                return;
            }
            connecting = true;
            connectionRoutine = StartCoroutine(AuthenticateAndConnect(createAccount));
        }

        private IEnumerator AuthenticateAndConnect(bool createAccount)
        {
            SetStatus("AUTHENTICATING");
            var request = new AccountAuthRequest { username = SanitizeName(guestName), password = accountPassword };
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(request));
            using (var web = new UnityWebRequest(authBaseUrl + (createAccount ? "/auth/register" : "/auth/login"), "POST"))
            {
                web.uploadHandler = new UploadHandlerRaw(body);
                web.downloadHandler = new DownloadHandlerBuffer();
                web.SetRequestHeader("Content-Type", "application/json");
                web.timeout = 12;
                yield return web.SendWebRequest();
                if (web.result != UnityWebRequest.Result.Success)
                {
                    connecting = false;
                    connectionRoutine = null;
                    accountPassword=string.Empty;
                    string detail = web.downloadHandler.text;
                    if (detail.Length > 140) detail = detail.Substring(0, 140);
                    SetStatus("AUTH FAILED: " + web.responseCode + " " + detail);
                    yield break;
                }
                AccountAuthResponse response;
                try { response = JsonUtility.FromJson<AccountAuthResponse>(web.downloadHandler.text); }
                catch { response = null; }
                if (response == null || string.IsNullOrEmpty(response.token))
                {
                    connecting = false;
                    connectionRoutine = null;
                    accountPassword = string.Empty;
                    SetStatus("INVALID AUTH RESPONSE");
                    yield break;
                }
                authToken = response.token;
                authenticatedDisplayName = string.IsNullOrWhiteSpace(response.displayName)
                    ? guestName : SanitizeName(response.displayName);
                accountPassword=string.Empty;
            }

            if (!connecting) yield break;
            IAsyncResult dnsRequest;
            try
            {
                dnsRequest = Dns.BeginGetHostAddresses(udpHost, null, null);
            }
            catch (Exception error)
            {
                connecting = false;
                connectionRoutine = null;
                accountPassword = string.Empty;
                SetStatus("NETWORK ERROR: " + error.Message);
                yield break;
            }

            float dnsDeadline = Time.realtimeSinceStartup + 8f;
            while (!dnsRequest.IsCompleted && Time.realtimeSinceStartup < dnsDeadline && connecting)
                yield return null;
            if (!connecting) yield break;

            try
            {
                if (!dnsRequest.IsCompleted) throw new TimeoutException("DNS lookup timed out");
                var addresses = Dns.EndGetHostAddresses(dnsRequest);
                if (addresses == null || addresses.Length == 0) throw new Exception("Host could not be resolved");
                var address = addresses[0];
                udp = new UdpClient(address.AddressFamily);
                serverEndpoint = new IPEndPoint(address, udpPort);
                udp.Connect(serverEndpoint);
                inputSequence = 0;
                lastServerTick = 0;
                lastServerPacketAt = Time.unscaledTime;
                connectionDeadline = Time.unscaledTime + 10f;
                SendPacket(1, 0, 0, Encoding.UTF8.GetBytes(authToken));
                connectionRoutine = null;
                SetStatus("WAITING FOR SERVER");
            }
            catch (Exception error)
            {
                connecting = false;
                connectionRoutine = null;
                accountPassword = string.Empty;
                CloseSocket();
                SetStatus("NETWORK ERROR: " + error.Message);
            }
        }

        private void Update()
        {
            if (connecting && !connected && udp != null && Time.unscaledTime >= connectionDeadline)
                FailConnection("SERVER DID NOT RESPOND");
            if (connected && Time.unscaledTime - lastServerPacketAt > 8f)
                FailConnection("CONNECTION LOST");
            if (udp != null)
            {
                ReceivePackets();
                if (connected)
                {
                    if (Time.unscaledTime >= nextInputAt)
                    {
                        nextInputAt = Time.unscaledTime + inputSendInterval;
                        SendMovement();
                    }
                    if (Time.unscaledTime >= nextHeartbeatAt)
                    {
                        nextHeartbeatAt = Time.unscaledTime + heartbeatInterval;
                        SendPacket(3, sessionId, inputSequence, Array.Empty<byte>());
                    }
                }
            }
            foreach (var pair in remotePlayers)
            {
                var remote = pair.Value;
                if (remote.gameObject != null)
                {
                    remote.gameObject.transform.position = Vector3.Lerp(
                        remote.gameObject.transform.position, remote.target,
                        1f - Mathf.Exp(-remoteInterpolation * Time.unscaledDeltaTime));
                    remote.gameObject.transform.rotation = Quaternion.Slerp(
                        remote.gameObject.transform.rotation, Quaternion.Euler(0f,remote.targetYaw,0f),
                        1f - Mathf.Exp(-remoteInterpolation * Time.unscaledDeltaTime));
                }
            }
            RemoveStalePlayers();
        }

        private void ReceivePackets()
        {
            try
            {
                while (udp != null && udp.Available > 0)
                {
                    IPEndPoint sender = new IPEndPoint(IPAddress.Any, 0);
                    byte[] packet = udp.Receive(ref sender);
                    if (packet.Length < 24 || packet[0] != (byte)'N' || packet[1] != (byte)'C' ||
                        packet[2] != (byte)'R' || packet[3] != (byte)'1' || packet[4] != 2) continue;
                    ulong packetSession = BitConverter.ToUInt64(packet, 6);
                    ulong sequence = BitConverter.ToUInt64(packet, 14);
                    int payloadLength = BitConverter.ToUInt16(packet, 22);
                    if (packet.Length != 24 + payloadLength) continue;
                    lastServerPacketAt = Time.unscaledTime;
                    byte kind = packet[5];
                    if (kind == 0x81)
                    {
                        sessionId = packetSession;
                        authToken=null;
                        connected = true;
                        connecting = false;
                        nextInputAt = Time.unscaledTime;
                        nextHeartbeatAt = Time.unscaledTime + heartbeatInterval;
                        lastServerPacketAt = Time.unscaledTime;
                        localPlayer = FindPlayer();
                        PublishRoster();
                        SetStatus("CONNECTED  /  SESSION " + sessionId);
                    }
                    else if (kind == 0x83)
                    {
                        string reason = Encoding.UTF8.GetString(packet, 24, payloadLength);
                        connecting = false;
                        connectionRoutine = null;
                        connected = false;
                        authToken = null;
                        CloseSocket();
                        SetStatus("SERVER REJECTED: " + reason);
                    }
                    else if (kind == 0x82 && connected && packetSession == sessionId)
                    {
                        if (sequence < lastServerTick) continue;
                        lastServerTick = sequence;
                        if (payloadLength % 24 != 0) continue;
                        for (int offset = 24; offset < packet.Length; offset += 24)
                        {
                            ulong playerId = BitConverter.ToUInt64(packet, offset);
                            var position = new Vector3(
                                BitConverter.ToSingle(packet, offset + 8),
                                BitConverter.ToSingle(packet, offset + 12),
                                BitConverter.ToSingle(packet, offset + 16));
                            float yaw = BitConverter.ToSingle(packet, offset + 20);
                            if (float.IsNaN(yaw) || float.IsInfinity(yaw)) continue;
                            if (float.IsNaN(position.x) || float.IsInfinity(position.x) ||
                                float.IsNaN(position.y) || float.IsInfinity(position.y) ||
                                float.IsNaN(position.z) || float.IsInfinity(position.z)) continue;
                            if (playerId == sessionId)
                            {
                                if (localPlayer == null) localPlayer = FindPlayer();
                                if (localPlayer != null)
                                {
                                    float error = Vector3.Distance(localPlayer.position, position);
                                    if (error > 2.5f) localPlayer.position = position;
                                    if (Mathf.Abs(Mathf.DeltaAngle(localPlayer.eulerAngles.y,yaw)) > 35f)
                                        localPlayer.rotation=Quaternion.Euler(0f,yaw,0f);
                                }
                            }
                            else
                            {
                                UpdateRemotePlayer(playerId, position, yaw);
                            }
                        }
                    }
                }
            }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
        }

        private void SendMovement()
        {
            if (localPlayer == null) localPlayer = FindPlayer();
            Vector2 move = AndroidMobileInput.Move;
            if (move.sqrMagnitude < .0001f)
                move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            Vector3 direction = new Vector3(move.x, 0f, move.y);
            if (direction.sqrMagnitude > 1f) direction.Normalize();
            byte[] payload = new byte[16];
            Buffer.BlockCopy(BitConverter.GetBytes(direction.x), 0, payload, 0, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(direction.y), 0, payload, 4, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(direction.z), 0, payload, 8, 4);
            float yaw=localPlayer!=null?localPlayer.eulerAngles.y:0f;
            Buffer.BlockCopy(BitConverter.GetBytes(yaw),0,payload,12,4);
            SendPacket(2, sessionId, ++inputSequence, payload);
        }

        private void UpdateRemotePlayer(ulong id, Vector3 position, float yaw)
        {
            bool created = !remotePlayers.TryGetValue(id, out var remote);
            if (created)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = "RAFI | REMOTE PLAYER " + id;
                go.tag = "Untagged";
                var collider = go.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
                var renderer = go.GetComponent<Renderer>();
                if (renderer != null) renderer.enabled = false;
                go.AddComponent<StoryProtagonistVisual>();
                go.transform.rotation=Quaternion.Euler(0f,yaw,0f);
                remote = new RemotePlayer { gameObject = go, target = position, targetYaw=yaw, lastSeen = Time.unscaledTime };
                remotePlayers.Add(id, remote);
            }
            remote.target = position;
            remote.targetYaw = yaw;
            remote.lastSeen = Time.unscaledTime;
            if (created) PublishRoster();
            RemotePlayerUpdated?.Invoke(id, position);
        }

        private void RemoveStalePlayers()
        {
            var remove = new List<ulong>();
            foreach (var pair in remotePlayers)
                if (Time.unscaledTime - pair.Value.lastSeen > 12f) remove.Add(pair.Key);
            foreach (ulong id in remove)
            {
                if (remotePlayers[id].gameObject != null) Destroy(remotePlayers[id].gameObject);
                remotePlayers.Remove(id);
            }
            if (remove.Count > 0) PublishRoster();
        }

        private void PublishRoster()
        {
            var names = new List<string>();
            if (connected)
            {
                names.Add(authenticatedDisplayName);
                foreach (var id in remotePlayers.Keys) names.Add("PLAYER " + id);
            }
            var hud = FindObjectOfType<AndroidGameHUD>();
            if (hud != null) hud.SetPlayerRoster(names.ToArray());
        }

        private void FailConnection(string reason)
        {
            connecting = false;
            connectionRoutine = null;
            connected = false;
            sessionId = 0;
            authToken = null;
            accountPassword = string.Empty;
            CloseSocket();
            foreach (var pair in remotePlayers)
                if (pair.Value.gameObject != null) Destroy(pair.Value.gameObject);
            remotePlayers.Clear();
            PublishRoster();
            SetStatus(reason);
        }

        private void SendPacket(byte kind, ulong id, ulong sequence, byte[] payload)
        {
            if (udp == null || payload == null || payload.Length > 1100) return;
            byte[] packet = new byte[24 + payload.Length];
            packet[0]=(byte)'N';packet[1]=(byte)'C';packet[2]=(byte)'R';packet[3]=(byte)'1';
            packet[4]=2;packet[5]=kind;
            Buffer.BlockCopy(BitConverter.GetBytes(id),0,packet,6,8);
            Buffer.BlockCopy(BitConverter.GetBytes(sequence),0,packet,14,8);
            Buffer.BlockCopy(BitConverter.GetBytes((ushort)payload.Length),0,packet,22,2);
            Buffer.BlockCopy(payload,0,packet,24,payload.Length);
            try { udp.Send(packet,packet.Length); }
            catch (SocketException error) { SetStatus("SEND FAILED: " + error.SocketErrorCode); }
        }

        private static Transform FindPlayer()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            return player != null ? player.transform : null;
        }

        private static string SanitizeName(string value)
        {
            if (string.IsNullOrEmpty(value)) return "Guest";
            var result = new StringBuilder(24);
            foreach (char c in value)
                if (((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) || c == '_' || c == '-') result.Append(c);
            if (result.Length < 3) return "Guest";
            if (result.Length > 24) result.Length = 24;
            return result.ToString();
        }

        private void SetStatus(string value)
        {
            Status = value;
            StatusChanged?.Invoke(value);
            Debug.Log("[NextCrime Multiplayer] " + value);
        }

        public void Disconnect()
        {
            if (udp != null && connected) SendPacket(4, sessionId, inputSequence, Array.Empty<byte>());
            connected = false;
            connecting = false;
            if (connectionRoutine != null)
            {
                StopCoroutine(connectionRoutine);
                connectionRoutine = null;
            }
            sessionId = 0;
            authToken=null;
            accountPassword=string.Empty;
            CloseSocket();
            foreach (var pair in remotePlayers) if (pair.Value.gameObject != null) Destroy(pair.Value.gameObject);
            remotePlayers.Clear();
            PublishRoster();
            SetStatus("DISCONNECTED");
        }

        private void CloseSocket()
        {
            if (udp == null) return;
            udp.Close();
            udp = null;
        }

        private void OnApplicationPause(bool paused) { if (paused && (connected || connecting)) Disconnect(); }
        private void OnApplicationQuit() { Disconnect(); }
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            CloseSocket();
        }
    }

    public static class NextCrimeMultiplayerBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (NextCrimeMultiplayerClient.Instance != null) return;
            new GameObject("NextCrime Multiplayer Client").AddComponent<NextCrimeMultiplayerClient>();
        }
    }
}