// The online server as a program of its own (docs/ONLINE.md). It carries rooms, the search, the ladder and every match's
// inputs (Sim/Net/GameServer.cs); it doesn't play the matches, so a small machine is enough for a few hundred players.
//   --port 47800          the UDP port to listen on
//   --name "EUROPE"       what players see it called
//   --ladder ladder.tsv   where the ranks are kept ("none": no ranked play)
using System;
using System.Threading;
using BrawlCircuit.Sim;

static class Program
{
    static int Main(string[] args)
    {
        int port = UdpLink.DefaultPort;
        string name = "BRAWL CIRCUIT", file = "ladder.tsv";
        for (int i = 0; i + 1 < args.Length; i += 2)
        {
            if (args[i] == "--port" && int.TryParse(args[i + 1], out int p) && p > 0 && p < 65536) port = p;
            else if (args[i] == "--name") name = args[i + 1];
            else if (args[i] == "--ladder") file = args[i + 1];
            else { Console.WriteLine("don't know " + args[i] + " " + args[i + 1]); return 2; }
        }
        var ladder = file == "none" ? null : new FileLadder(file);
        var server = new GameServer(ladder, name, Environment.TickCount);
        UdpHost host;
        try { host = new UdpHost(server, port); }
        catch (Exception e) { Console.WriteLine("port " + port + " can't be used: " + e.Message); return 1; }
        Console.WriteLine(name + " is up on UDP port " + port + (ladder != null ? ", " + ladder.Players + " players on the ladder" : ", without a ladder"));

        using var stop = new ManualResetEventSlim();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Set(); };
        AppDomain.CurrentDomain.ProcessExit += (_, _) => ladder?.Save();
        int players = -1, rooms = -1;
        while (!stop.Wait(5000))
        {
            ladder?.Save();
            if (host.failed != null) { Console.WriteLine("stopped: " + host.failed); ladder?.Save(); return 1; }
            if (server.Clients == players && server.Rooms == rooms) continue;
            (players, rooms) = (server.Clients, server.Rooms);
            Console.WriteLine(DateTime.UtcNow.ToString("u") + "  " + players + " connected, " + rooms + " rooms");
        }
        host.Dispose();
        ladder?.Save();
        return 0;
    }
}
