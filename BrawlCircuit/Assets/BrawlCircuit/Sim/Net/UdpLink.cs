// =============================================================================
// UdpLink.cs - packets over the network: UdpLink is a socket that never waits (the game's end), UdpHost runs a GameServer on
// a thread of its own (a room on this network, or tools/server's program), FindServers asks who is there on this network.
// =============================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace BrawlCircuit.Sim
{
    public sealed class UdpLink : IDisposable
    {
        public const int DefaultPort = 47800;
        readonly Socket socket;
        readonly byte[] buffer = new byte[2048];
        EndPoint from = new IPEndPoint(IPAddress.Any, 0);

        public UdpLink(int port = 0, bool broadcast = false)
        {
            socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, EnableBroadcast = broadcast };
            // (Windows: one address that isn't listening must not break the socket for the others)
            try { socket.IOControl(-1744830452, new byte[] { 0 }, null); } catch (Exception) { }
            try { socket.ReceiveBufferSize = socket.SendBufferSize = 1 << 20; } catch (SocketException) { }
            socket.Bind(new IPEndPoint(IPAddress.Any, port));
        }

        public int Port => ((IPEndPoint)socket.LocalEndPoint).Port;

        public void Send(byte[] data, EndPoint to)
        {
            try { socket.SendTo(data, to); } catch (SocketException) { } // (lost, like any packet can be)
        }

        // The next packet that has come, or false. The bytes are only good until the next call.
        public bool Take(out byte[] data, out int length, out IPEndPoint sender)
        {
            data = buffer;
            length = 0;
            sender = null;
            for (int tries = 0; tries < 8; tries++)
                try
                {
                    if (socket.Available == 0 && !socket.Poll(0, SelectMode.SelectRead)) return false;
                    length = socket.ReceiveFrom(buffer, ref from);
                    sender = (IPEndPoint)from;
                    return true;
                }
                catch (SocketException) { } // (too long for us, or an old address's complaint: the next one)
            return false;
        }

        // Until something comes, or the time is up.
        public void Wait(int milliseconds)
        {
            try { socket.Poll(milliseconds * 1000, SelectMode.SelectRead); } catch (SocketException) { }
        }

        public void Dispose() => socket.Dispose();

        // "play.example.com", "192.168.1.20:47801": where it is, or null.
        public static IPEndPoint Resolve(string address)
        {
            if (string.IsNullOrWhiteSpace(address)) return null;
            string host = address.Trim();
            int port = DefaultPort, colon = host.LastIndexOf(':');
            if (colon > 0 && int.TryParse(host.Substring(colon + 1), out int p) && p > 0 && p < 65536) { port = p; host = host.Substring(0, colon); }
            if (IPAddress.TryParse(host, out var ip)) return new IPEndPoint(ip, port);
            try
            {
                foreach (var a in Dns.GetHostAddresses(host)) if (a.AddressFamily == AddressFamily.InterNetwork) return new IPEndPoint(a, port);
            }
            catch (Exception) { }
            return null;
        }
    }

    public sealed class UdpHost : IDisposable
    {
        public readonly GameServer server;
        public readonly int port;
        public string failed;                  // why it stopped by itself, if it did
        readonly UdpLink link;
        readonly Thread thread;
        volatile bool stop;

        public UdpHost(GameServer server, int port)
        {
            this.server = server;
            link = new UdpLink(port, true);
            this.port = link.Port;
            thread = new Thread(Run) { IsBackground = true, Name = "Brawl Circuit server" };
            thread.Start();
        }

        void Run()
        {
            var clock = Stopwatch.StartNew();
            try
            {
                while (!stop)
                {
                    link.Wait(4);
                    for (int i = 0; i < 2000 && link.Take(out var data, out int n, out var from); i++) server.Receive(from, data, n, clock.Elapsed.TotalSeconds);
                    server.Tick(clock.Elapsed.TotalSeconds);
                    foreach (var (to, data) in server.outbox) link.Send(data, (EndPoint)to);
                    server.outbox.Clear();
                }
            }
            catch (Exception e) { if (!stop) failed = e.ToString(); }
        }

        public void Dispose()
        {
            stop = true;
            thread.Join(500);
            link.Dispose();
        }
    }

    // Which servers are on this network: Ask now and then, Found fills up.
    public sealed class FindServers : IDisposable
    {
        public readonly List<(IPEndPoint at, string name)> found = new List<(IPEndPoint, string)>();
        readonly UdpLink link = new UdpLink(0, true);

        public void Ask()
        {
            var w = NetMsg.Begin(NetMsg.Find);
            for (int p = 0; p < 3; p++)
            {
                link.Send(w.ToArray(), new IPEndPoint(IPAddress.Broadcast, UdpLink.DefaultPort + p));
                link.Send(w.ToArray(), new IPEndPoint(IPAddress.Loopback, UdpLink.DefaultPort + p));
            }
        }

        public void Tick()
        {
            while (link.Take(out var data, out int n, out var from))
            {
                if (!NetMsg.Open(data, n, out byte type, out var r) || type != NetMsg.Found) continue;
                string name = Net.Plain(r.Str(), 24);
                if (!r.ok) continue;
                // (this machine's own answers twice, from its two addresses: once is enough)
                if (!found.Exists(f => f.at.Port == from.Port && (f.at.Equals(from) || f.name == name))) found.Add((from, name));
            }
        }

        public void Dispose() => link.Dispose();
    }
}
