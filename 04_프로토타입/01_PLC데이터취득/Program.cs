using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;

internal sealed class Options
{
    public string Ip, Variable;
    public int Port = 11169, TimeoutMs = 5000;
    public bool Mock, Diagnose, ListAdapters, Save, Help, SelfTest;

    public void Set(string key, string value)
    {
        int number;
        switch (key)
        {
            case "ip":
                IPAddress ip;
                if (!IPAddress.TryParse(value, out ip) ||
                    ip.AddressFamily != AddressFamily.InterNetwork || ip.ToString() != value)
                    throw new ArgumentException("Use a dotted decimal IPv4 address.");
                Ip = ip.ToString();
                break;
            case "port":
                if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number) ||
                    number < 1 || number > 65535) throw new ArgumentException("Port: 1..65535.");
                Port = number;
                break;
            case "timeout-ms":
                if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number) ||
                    number < 500 || number > 60000) throw new ArgumentException("Timeout: 500..60000 ms.");
                TimeoutMs = number;
                break;
            case "var":
                if (String.IsNullOrWhiteSpace(value) || value.StartsWith("--") ||
                    value.Length > 512 || value.IndexOfAny(new[] {'\r', '\n', '\t'}) >= 0)
                    throw new ArgumentException("Provide an exact global variable name.");
                Variable = value;
                break;
            default: throw new ArgumentException("Unknown option: " + key);
        }
    }

    public static Options Parse(string[] args, string path)
    {
        var o = new Options();
        // Help, tests and mock mode never require existing local settings.
        if (Array.IndexOf(args, "--help") < 0 && Array.IndexOf(args, "--self-test") < 0 &&
            Array.IndexOf(args, "--mock") < 0 && Array.IndexOf(args, "--list-adapters") < 0 &&
            path != null && File.Exists(path))
        {
            foreach (string line in File.ReadAllLines(path))
            {
                if (String.IsNullOrWhiteSpace(line)) continue;
                int eq = line.IndexOf('=');
                if (eq < 1) throw new ArgumentException("Invalid local settings; edit or remove settings.local.");
                string key = line.Substring(0, eq);
                if (key != "ip" && key != "port" && key != "timeout-ms")
                    throw new ArgumentException("Unexpected settings key: " + key);
                o.Set(key, line.Substring(eq+1));
            }
        }
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            switch (a)
            {
                case "--help": o.Help = true; break;
                case "--mock": o.Mock = true; break;
                case "--diagnose": o.Diagnose = true; break;
                case "--list-adapters": o.ListAdapters = true; break;
                case "--save-settings": o.Save = true; break;
                case "--self-test": o.SelfTest = true; break;
                case "--ip": case "--port": case "--timeout-ms": case "--var":
                    if (++i >= args.Length || args[i].StartsWith("--"))
                        throw new ArgumentException("Missing value for " + a);
                    o.Set(a.Substring(2), args[i]);
                    break;
                default: throw new ArgumentException("Unknown option: " + a);
            }
        }
        int modes = (o.Mock ? 1 : 0) + (o.Diagnose ? 1 : 0) + (o.ListAdapters ? 1 : 0) +
            (o.SelfTest ? 1 : 0);
        if (modes > 1) throw new ArgumentException("Select one mode.");
        if (o.Save && (o.Mock || o.SelfTest || o.ListAdapters || o.Help))
            throw new ArgumentException("Save only with a real endpoint.");
        return o;
    }

    public void SaveTo(string path)
    {
        File.WriteAllLines(path, new[] {
            "ip=" + Ip, "port=" + Port.ToString(CultureInfo.InvariantCulture),
            "timeout-ms=" + TimeoutMs.ToString(CultureInfo.InvariantCulture)
        });
    }
}

internal static class Program
{
    private const string Help = "VHN Reader (read-only M1-A)\n" +
        "  --ip ADDRESS --port 11169 --timeout-ms 5000 [--var GLOBAL] [--save-settings]\n" +
        "  --diagnose --ip ADDRESS [--port PORT]\n" +
        "  --list-adapters | --mock [--var DEMO] | --self-test | --help\n" +
        "No variable writes, PLC configuration changes, or control commands.";

    [STAThread]
    public static int Main(string[] args)
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        string path = Path.Combine(dir, "settings.local");
        try
        {
            Options o = Options.Parse(args, path);
            if (o.Help) { Console.WriteLine(Help); return 0; }
            if (o.SelfTest) return SelfTest();
            if (o.ListAdapters) { PrintAdapters(); return 0; }
            if (o.Mock)
            {
                Console.WriteLine("[MOCK / NOT PLC DATA] {0} {1} = 42",
                    DateTimeOffset.UtcNow.ToString("o"), o.Variable ?? "DemoCounter");
                return 0;
            }
            if (o.Ip == null)
            {
                Console.WriteLine(Help);
                throw new ArgumentException("Supply --ip or saved settings.");
            }
            if (!o.Diagnose && o.Port != 11169)
                throw new ArgumentException("PVI nonstandard port API not yet verified; use 11169 or --diagnose.");
            if (o.Save)
            {
                o.SaveTo(path);
                Console.WriteLine("[LOCAL SETTINGS] saved.");
            }
            if (o.Diagnose) return TcpDiagnostic(o);
#if PVI
            SetupInstalledAssemblyResolution(dir);
            return RunPvi(o);
#else
            Console.Error.WriteLine("[SDK] Mock-only build. Build with installed PVI DLL to connect.");
            return 4;
#endif
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine("[INPUT] " + ex.Message); return 2;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[ERROR] " + ex.GetType().Name + ": " + ex.Message); return 4;
        }
    }

    private static void PrintAdapters()
    {
        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
            foreach (UnicastIPAddressInformation ip in nic.GetIPProperties().UnicastAddresses)
                if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                    Console.WriteLine("{0} | {1} | {2}/{3}", nic.Name, nic.OperationalStatus, ip.Address, ip.IPv4Mask);
    }

    private static int TcpDiagnostic(Options o)
    {
        try
        {
            using (var client = new TcpClient(AddressFamily.InterNetwork))
            {
                IAsyncResult result = client.BeginConnect(IPAddress.Parse(o.Ip), o.Port, null, null);
                using (var wait = result.AsyncWaitHandle)
                {
                    if (!wait.WaitOne(o.TimeoutMs))
                    {
                        Console.Error.WriteLine("[TCP] Timeout; PVI not tested."); return 3;
                    }
                    client.EndConnect(result);
                }
                Console.WriteLine("[TCP] Reachable; PVI session/variable NOT tested.");
                return 0;
            }
        }
        catch (SocketException ex)
        {
            Console.Error.WriteLine("[TCP] " + ex.SocketErrorCode + "; PVI not tested."); return 3;
        }
    }

    private static int SelfTest()
    {
        Options valid = Options.Parse(new[] {"--ip", "192.0.2.10", "--port", "11169",
            "--timeout-ms", "3000", "--var", "Sample"}, null);
        if (valid.Ip != "192.0.2.10" || valid.Port != 11169 || valid.TimeoutMs != 3000 ||
            valid.Variable != "Sample") throw new InvalidOperationException("Valid parser case failed.");
        foreach (string[] invalid in new[] {
            new[] {"--ip", "999.0.0.1"}, new[] {"--ip", "127.1"},
            new[] {"--port", "65536"}, new[] {"--timeout-ms", "0"},
            new[] {"--var"}, new[] {"--unknown"}, new[] {"--mock", "--diagnose"} })
        {
            bool rejected = false;
            try { Options.Parse(invalid, null); }
            catch (ArgumentException) { rejected = true; }
            if (!rejected) throw new InvalidOperationException("Invalid parser case accepted.");
        }
        // Temporary local settings, not actual equipment details.
        string path = Path.GetTempFileName();
        try
        {
            valid.SaveTo(path);
            Options loaded = Options.Parse(new[] {"--timeout-ms", "6000"}, path);
            if (loaded.Ip != valid.Ip || loaded.Port != valid.Port ||
                loaded.TimeoutMs != 6000 || loaded.Variable != null)
                throw new InvalidOperationException("Settings round-trip / override failed.");
        }
        finally { File.Delete(path); }
        Console.WriteLine("[SELF-TEST] PASS: parser and local settings only. No PLC or SDK test.");
        return 0;
    }

#if PVI
    private static void SetupInstalledAssemblyResolution(string dir)
    {
        string sdkPath = Path.Combine(dir, "sdk.local");
        if (!File.Exists(sdkPath)) return;
        string sdkDir = File.ReadAllText(sdkPath).Trim();
        if (!Directory.Exists(sdkDir)) return;
        Environment.SetEnvironmentVariable("PATH", sdkDir + ";" + Environment.GetEnvironmentVariable("PATH"));
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e)
        {
            string candidate = Path.Combine(sdkDir, new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(candidate) ? Assembly.LoadFrom(candidate) : null;
        };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int RunPvi(Options options) { return PviProbe.Run(options); }
#endif
}
