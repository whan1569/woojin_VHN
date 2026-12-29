using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Vhn.AnslDirect
{
    internal static class Program
    {
        public static int Main(string[] args)
        {
            try
            {
                Options o = Options.Parse(args);
                switch (o.Mode)
                {
                    case "--help":
                        Usage();
                        return 0;
                    case "--self-test":
                        SelfTest.Run();
                        return 0;
                    case "--sdk-inventory":
                        return SdkInventory.Run(o.Root);
                    case "--probe":
                        Console.WriteLine("[MODE] TCP-only, zero application bytes sent; no ANSL session, no variable read.");
                        Console.WriteLine("[TARGET] {0}:{1}", o.Address, o.Port);
                        ProbeResult result = TcpTransport.Probe(o.Address, o.Port, o.TimeoutMs, o.ListenMs);
                        Console.WriteLine("[TCP] Connected in {0} ms; local={1}", result.ConnectMs, result.LocalEndpoint);
                        Console.WriteLine("[RX] {0} byte(s); {1}", result.Bytes.Length, result.EndReason);
                        if (o.Hex && result.Bytes.Length > 0)
                            Console.WriteLine("[HEX] {0}", BitConverter.ToString(result.Bytes));
                        Console.WriteLine("[ANSL] NOT TESTED. [VARIABLE READ] NOT TESTED.");
                        return 0;
                    default: throw new ArgumentException("Unknown mode.");
                }
            }
            catch (ArgumentException e)
            {
                Console.Error.WriteLine("[ARG] " + e.Message);
                Usage();
                return 2;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("[ERROR] {0}: {1}", e.GetType().Name, e.Message);
                return 1;
            }
        }

        private static void Usage()
        {
            Console.WriteLine("AnslDirect.exe --self-test");
            Console.WriteLine("AnslDirect.exe --sdk-inventory [--root C:\\BrAutomation]");
            Console.WriteLine("AnslDirect.exe --probe --ip <approved test IPv4> [--port 11169] [--timeout-ms 5000] [--listen-ms 1000] [--hex]");
            Console.WriteLine("No PLC write, download, force, authentication or ANSL request implementation.");
        }
    }

    internal sealed class Options
    {
        public string Mode;
        public IPAddress Address;
        public int Port = 11169;
        public int TimeoutMs = 5000;
        public int ListenMs = 1000;
        public bool Hex;
        public string Root = @"C:\BrAutomation";

        public static Options Parse(string[] args)
        {
            var o = new Options();
            o.Mode = args.Length == 0 ? "--help" : args[0];
            if (o.Mode != "--help" && o.Mode != "--self-test" &&
                o.Mode != "--sdk-inventory" && o.Mode != "--probe")
                throw new ArgumentException("Unknown mode: " + o.Mode);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 1; i < args.Length; i++)
            {
                string key = args[i];
                if (!seen.Add(key)) throw new ArgumentException("Duplicate option: " + key);
                if (o.Mode == "--probe" && key == "--hex") { o.Hex = true; continue; }
                if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    throw new ArgumentException("Missing value for " + key);
                string value = args[++i];
                if (o.Mode == "--sdk-inventory" && key == "--root")
                    o.Root = value;
                else if (o.Mode == "--probe")
                {
                    switch (key)
                    {
                        case "--ip":
                            IPAddress ip;
                            if (!IPAddress.TryParse(value, out ip) ||
                                ip.AddressFamily != AddressFamily.InterNetwork ||
                                ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.Broadcast) ||
                                ip.GetAddressBytes()[0] >= 224)
                                throw new ArgumentException("Enter a specific IPv4 address.");
                            o.Address = ip;
                            break;
                        case "--port": o.Port = Number(value, 1, 65535, key); break;
                        case "--timeout-ms": o.TimeoutMs = Number(value, 100, 30000, key); break;
                        case "--listen-ms": o.ListenMs = Number(value, 100, 5000, key); break;
                        default: throw new ArgumentException("Invalid probe option: " + key);
                    }
                }
                else throw new ArgumentException("Invalid option for " + o.Mode + ": " + key);
            }
            if (o.Mode == "--probe" && o.Address == null)
                throw new ArgumentException("--ip is required; no automatic device discovery.");
            return o;
        }

        private static int Number(string value, int min, int max, string key)
        {
            int n;
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n < min || n > max)
                throw new ArgumentException(key + " must be between " + min + " and " + max);
            return n;
        }
    }

    internal sealed class ProbeResult
    {
        public string LocalEndpoint;
        public long ConnectMs;
        public byte[] Bytes;
        public string EndReason;
    }

    // Single bounded connection, receive-only. No socket send API is invoked.
    internal static class TcpTransport
    {
        private const int MaxReceiveBytes = 4096;

        public static ProbeResult Probe(IPAddress ip, int port, int timeoutMs, int listenMs)
        {
            using (var tcp = new TcpClient(AddressFamily.InterNetwork))
            {
                var timer = Stopwatch.StartNew();
                IAsyncResult pending = tcp.BeginConnect(ip, port, null, null);
                using (WaitHandle wait = pending.AsyncWaitHandle)
                {
                    if (!wait.WaitOne(timeoutMs))
                        throw new TimeoutException("TCP connect timed out; ANSL not attempted.");
                    tcp.EndConnect(pending);
                }
                var r = new ProbeResult();
                r.ConnectMs = timer.ElapsedMilliseconds;
                r.LocalEndpoint = tcp.Client.LocalEndPoint.ToString();
                // Poll in short bounded intervals, distinguish orderly close from idle window.
                timer.Restart();
                using (var data = new MemoryStream())
                {
                    var buffer = new byte[1024];
                    r.EndReason = "idle-window-expired";
                    while (data.Length < MaxReceiveBytes)
                    {
                        long left = listenMs - timer.ElapsedMilliseconds;
                        if (left <= 0) break;
                        if (!tcp.Client.Poll((int)Math.Min(left * 1000L, 100000L), SelectMode.SelectRead))
                            continue;
                        int count = (int)Math.Min(buffer.Length, MaxReceiveBytes - data.Length);
                        int n = tcp.Client.Receive(buffer, 0, count, SocketFlags.None);
                        if (n == 0) { r.EndReason = "peer-closed"; break; }
                        data.Write(buffer, 0, n);
                    }
                    if (data.Length == MaxReceiveBytes) r.EndReason = "receive-cap-reached";
                    r.Bytes = data.ToArray();
                }
                return r;
            }
        }
    }

    // Read-only filesystem discovery. Does not load DLLs, copy headers, run scripts or access the PLC.
    internal static class SdkInventory
    {
        private const int MaxDirectories = 20000;
        private const int MaxResults = 100;
        public static int Run(string root)
        {
            root = Path.GetFullPath(root);
            if (!Directory.Exists(root)) throw new DirectoryNotFoundException(root);
            var dirs = new Queue<string>();
            foreach (string name in new[] { "PVI", "AS", "AS412" })
            {
                string p = Path.Combine(root, name);
                if (Directory.Exists(p)) dirs.Enqueue(p);
            }
            // Explicit alternate root may point directly at an extracted/installed SDK.
            if (dirs.Count == 0) dirs.Enqueue(root);
            int visited = 0, hits = 0, errors = 0, uif = 0, asServices = 0;
            Console.WriteLine("[INVENTORY] Searching candidate SDK files only; no binaries loaded.");
            while (dirs.Count > 0 && visited < MaxDirectories && hits < MaxResults)
            {
                string dir = dirs.Dequeue();
                visited++;
                try
                {
                    if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) continue;
                    foreach (string sub in Directory.GetDirectories(dir)) dirs.Enqueue(sub);
                    bool anslFolder = dir.IndexOf(Path.DirectorySeparatorChar + "Ansl", StringComparison.OrdinalIgnoreCase) >= 0;
                    foreach (string file in Directory.GetFiles(dir))
                    {
                        string name = Path.GetFileName(file);
                        string ext = Path.GetExtension(file).ToLowerInvariant();
                        bool managed = name.Equals("BR.AS.ANSLServices.dll", StringComparison.OrdinalIgnoreCase);
                        bool anslName = name.IndexOf("ansl", StringComparison.OrdinalIgnoreCase) >= 0;
                        bool relevant = ext == ".h" || ext == ".hpp" || ext == ".c" || ext == ".cpp" ||
                            ext == ".dll" || ext == ".lib" || ext == ".so" || ext == ".a" ||
                            ext == ".pdf" || ext == ".chm" || ext == ".txt" || ext == ".md";
                        if (!managed && !(relevant && (anslName || anslFolder))) continue;
                        string kind = managed ? "AS-MANAGED" : "ANSL-CANDIDATE";
                        if (managed) asServices++;
                        else if (name.IndexOf("uif", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("ansl_ui", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            kind = "UIF-CANDIDATE";
                            uif++;
                        }
                        Console.WriteLine("[{0}] {1}", kind, file);
                        if (++hits >= MaxResults) break;
                    }
                }
                catch (UnauthorizedAccessException) { errors++; }
                catch (IOException) { errors++; }
            }
            Console.WriteLine("[SUMMARY] dirs={0}, matches={1}, UIF candidates={2}, AS managed={3}, skipped/errors={4}",
                visited, hits, uif, asServices, errors);
            if (dirs.Count > 0 || hits >= MaxResults)
                Console.WriteLine("[LIMIT] Search capped. Use --root with the precise SDK folder if needed.");
            if (uif == 0)
                Console.WriteLine("[UIF] No explicitly named UIF candidate found; absence not proven.");
            else
                Console.WriteLine("[UIF] Candidate only. Confirm header, binary architecture, version and license before use.");
            return 0;
        }
    }

    internal static class SelfTest
    {
        public static void Run()
        {
            Options parsed = Options.Parse(new[] { "--probe", "--ip", "127.0.0.1", "--port", "12345" });
            Require(parsed.Port == 12345, "Option parsing");
            bool rejected = false;
            try { Options.Parse(new[] { "--probe" }); }
            catch (ArgumentException) { rejected = true; }
            Require(rejected, "Require explicit destination");
            // Loopback test only. Synthetic bytes are NOT ANSL packets.
            var fixture = new byte[] { 0x42, 0x00, 0xFE, 0x7A };
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            Exception workerError = null;
            int fromClient = -1;
            Thread worker = new Thread(delegate()
            {
                try
                {
                    using (TcpClient server = listener.AcceptTcpClient())
                    {
                        server.ReceiveTimeout = 4000;
                        NetworkStream s = server.GetStream();
                        s.Write(fixture, 0, 2);
                        s.Write(fixture, 2, 2);
                        server.Client.Shutdown(SocketShutdown.Send);
                        fromClient = s.ReadByte();
                    }
                }
                catch (Exception e) { workerError = e; }
            });
            worker.IsBackground = true;
            worker.Start();
            try
            {
                ProbeResult r = TcpTransport.Probe(IPAddress.Loopback, port, 2000, 2000);
                Require(r.EndReason == "peer-closed", "Orderly remote close");
                Require(BitConverter.ToString(r.Bytes) == BitConverter.ToString(fixture), "Binary receive");
                Require(worker.Join(4500), "Loopback server completion");
                if (workerError != null) throw workerError;
                Require(fromClient == -1, "Zero client application bytes");
            }
            finally
            {
                listener.Stop();
                worker.Join(4500);
            }
            Console.WriteLine("[SELF-TEST] PASS: argument validation, loopback binary receive and no-send check. No PLC/ANSL test.");
        }

        private static void Require(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("Self-test failed: " + name);
        }
    }
}
