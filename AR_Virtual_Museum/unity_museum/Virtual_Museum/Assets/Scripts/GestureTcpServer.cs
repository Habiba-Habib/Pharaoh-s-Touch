using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace PharaohsTouch
{
    [Serializable]
    public sealed class GestureNetworkMessage
    {
        public string gesture = "idle";
        public float x = 0.5f, y = 0.5f, dx, dy, zoom, confidence, timestamp, walk;
        public float steer_x = 0.5f;
        public float turn;
        public bool active, has_steering, has_turn;
    }

    public sealed class GestureTcpServer : MonoBehaviour
    {
        [SerializeField] private int port = 5055;
        [SerializeField] private bool verboseGestureLogging;
        private readonly ConcurrentQueue<GestureNetworkMessage> messages = new();
        private Thread worker;
        private TcpListener listener;
        private TcpClient activeClient;
        private volatile bool running;
        private volatile bool connected;
        private volatile bool listening;
        private long receivedCount;
        private DateTime nextQueueWarning = DateTime.MinValue;
        private volatile string lastParsedGesture = "none";
        public bool Connected => connected;
        public bool Listening => listening;
        public long ReceivedCount => Interlocked.Read(ref receivedCount);
        public int PendingCount => messages.Count;
        public string LastParsedGesture => lastParsedGesture;

        private void Awake()
        {
            running = true;
            Debug.Log($"Gesture TCP server starting on 127.0.0.1:{port}");
            worker = new Thread(ListenLoop) { IsBackground = true, Name = "Gesture TCP Server" }; worker.Start();
        }
        private void OnDestroy()
        {
            running = false; connected = false;
            try { activeClient?.Close(); } catch (SocketException exception) { Debug.LogWarning($"Gesture client close warning: {exception.Message}"); }
            try { listener?.Stop(); } catch (SocketException exception) { Debug.LogWarning($"Gesture listener stop warning: {exception.Message}"); }
            if (worker != null && worker.IsAlive) worker.Join(300);
        }

        public bool TryDequeue(out GestureNetworkMessage message) => messages.TryDequeue(out message);

        private void ListenLoop()
        {
            try
            {
                listener = new TcpListener(IPAddress.Loopback, port); listener.Start(); listening = true;
                Debug.Log($"Gesture TCP server listening on 127.0.0.1:{port}");
                while (running)
                {
                    try
                    {
                        using TcpClient client = listener.AcceptTcpClient();
                        activeClient = client;
                        connected = true;
                        Debug.Log($"Python gesture client connected from {client.Client.RemoteEndPoint}");
                        using StreamReader reader = new StreamReader(client.GetStream(), Encoding.UTF8);
                        string lastLoggedGesture = null;
                        while (running && client.Connected)
                        {
                            string line = reader.ReadLine();
                            if (line == null) break;
                            try
                            {
                                GestureNetworkMessage parsed = JsonUtility.FromJson<GestureNetworkMessage>(line);
                                if (parsed == null) { Debug.LogWarning($"Gesture JSON produced null: {line}"); continue; }
                                lastParsedGesture = string.IsNullOrWhiteSpace(parsed.gesture) ? "idle" : parsed.gesture;
                                Interlocked.Increment(ref receivedCount);
                                messages.Enqueue(parsed);
                                if (verboseGestureLogging && parsed.gesture != lastLoggedGesture && parsed.gesture != "idle")
                                {
                                    Debug.Log($"Gesture received: {parsed.gesture}, x={parsed.x:F3}, y={parsed.y:F3}, dx={parsed.dx:F4}, dy={parsed.dy:F4}, zoom={parsed.zoom:F4}, active={parsed.active}");
                                    lastLoggedGesture = parsed.gesture;
                                }
                                if (messages.Count > 128)
                                {
                                    messages.TryDequeue(out _);
                                    if (DateTime.UtcNow >= nextQueueWarning)
                                    {
                                        Debug.LogWarning("Gesture queue exceeded 128 messages; discarded one oldest message.");
                                        nextQueueWarning = DateTime.UtcNow.AddSeconds(2);
                                    }
                                }
                            }
                            catch (ArgumentException exception) { Debug.LogError($"Gesture JSON parse error: {exception.Message}. Payload: {line}"); }
                        }
                    }
                    catch (IOException exception) { if (running) Debug.LogWarning($"Gesture client disconnected: {exception.Message}"); }
                    catch (SocketException exception) when (running) { Debug.LogWarning($"Gesture socket error: {exception.Message}"); }
                    finally { activeClient = null; connected = false; Debug.Log("Python gesture client disconnected; waiting for reconnection."); }
                }
            }
            catch (SocketException exception) { if (running) Debug.LogError($"Gesture TCP server failed: {exception.Message}"); }
            finally { listening = false; }
        }
    }
}
