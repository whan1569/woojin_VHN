using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

internal static class EchoClient
{
    private const int TimeoutMs = 5000;

    private static byte[] ReadExact(NetworkStream stream, int length)
    {
        byte[] data = new byte[length];
        int offset = 0;
        while (offset < data.Length)
        {
            int n = stream.Read(data, offset, data.Length - offset);
            if (n == 0) throw new Exception("Peer closed before complete echo.");
            offset += n;
        }
        return data;
    }

    private static int Main(string[] args)
    {
        IPAddress address;
        int port;
        bool echo = args.Length == 3 && args[2] == "--echo";
        if ((args.Length != 2 && !echo) ||
            !IPAddress.TryParse(args[0], out address) ||
            address.AddressFamily != AddressFamily.InterNetwork ||
            !Int32.TryParse(args[1], out port) || port != 15020)
        {
            Console.Error.WriteLine("Usage: VhnEchoClient.exe <IPv4> 15020 [--echo]");
            Console.Error.WriteLine("Dedicated isolated VHN test server only.");
            return 2;
        }
        try
        {
            using (TcpClient client = new TcpClient(AddressFamily.InterNetwork))
            {
                IAsyncResult pending = client.BeginConnect(address, port, null, null);
                using (System.Threading.WaitHandle wait = pending.AsyncWaitHandle)
                {
                    if (!wait.WaitOne(TimeoutMs)) throw new TimeoutException("Connect timed out.");
                    client.EndConnect(pending);
                }
                client.ReceiveTimeout = TimeoutMs;
                client.SendTimeout = TimeoutMs;
                Console.WriteLine("[TCP] CONNECTED {0}:{1}", address, port);
                if (!echo)
                {
                    Console.WriteLine("[MODE] Connect only. No application bytes sent.");
                    return 0;
                }
                using (NetworkStream stream = client.GetStream())
                {
                    for (int i = 1; i <= 3; ++i)
                    {
                        byte[] tx = Encoding.ASCII.GetBytes("VHN_ECHO_" + i.ToString());
                        stream.Write(tx, 0, tx.Length);
                        Console.WriteLine("[TX] {0}", BitConverter.ToString(tx));
                        byte[] rx = ReadExact(stream, tx.Length);
                        Console.WriteLine("[RX] {0}", BitConverter.ToString(rx));
                        for (int j = 0; j < tx.Length; ++j)
                            if (tx[j] != rx[j]) throw new Exception("Echo mismatch.");
                        Console.WriteLine("[ECHO {0}] PASS ({1} bytes)", i, tx.Length);
                    }
                }
            }
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[FAIL] " + ex.Message);
            return 1;
        }
    }
}
