using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace Vhn.AnslTrace
{
    // Offline inspection only: no sockets, no capture control, no packet replay.
    internal static class Program
    {
        public static int Main(string[] args)
        {
            try
            {
                if (args.Length == 1 && args[0] == "--self-test") { SelfTest.Run(); return 0; }
                if (args.Length == 0 || (args.Length == 1 && args[0] == "--help"))
                {
                    Console.WriteLine("AnslTrace.exe --file <pcap-or-pcapng> --ip <test IPv4> [--port 11169] [--hex]");
                    Console.WriteLine("AnslTrace.exe --self-test");
                    return 0;
                }
                string file = null, address = null;
                int port = 11169;
                bool hex = false;
                var seen = new HashSet<string>();
                for (int i = 0; i < args.Length; i++)
                {
                    string flag = args[i];
                    if (!seen.Add(flag)) throw new ArgumentException("Duplicate option: " + flag);
                    if (flag == "--hex") { hex = true; continue; }
                    if (++i >= args.Length) throw new ArgumentException("Missing value for " + flag);
                    switch (flag)
                    {
                        case "--file": file = args[i]; break;
                        case "--ip": address = args[i]; break;
                        case "--port":
                            if (!Int32.TryParse(args[i], NumberStyles.None, CultureInfo.InvariantCulture, out port) ||
                                port < 1 || port > 65535) throw new ArgumentException("Invalid port.");
                            break;
                        default: throw new ArgumentException("Unknown option: " + flag);
                    }
                }
                IPAddress ip;
                if (String.IsNullOrEmpty(file) || !IPAddress.TryParse(address, out ip) ||
                    ip.AddressFamily != AddressFamily.InterNetwork || ip.ToString() != address)
                    throw new ArgumentException("--file and exact dotted IPv4 --ip are required.");
                var inspector = new Inspector(ip.GetAddressBytes(), port, hex, true);
                using (var input = File.OpenRead(file)) Capture.Read(input, inspector);
                inspector.Report();
                return inspector.UniquePayloadSegments == 0 ? 3 : 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("[ERROR] " + e.GetType().Name + ": " + e.Message);
                return 2;
            }
        }
    }

    internal static class Capture
    {
        private const int MaxBlock = 16 * 1024 * 1024;
        private const long MaxFile = 128L * 1024 * 1024;

        public static void Read(Stream input, Inspector observer)
        {
            if (!input.CanSeek || input.Length > MaxFile)
                throw new InvalidDataException("Use a local capture not exceeding 128 MiB.");
            byte[] magic = Exact(input, 4);
            if (magic[0] == 0x0A && magic[1] == 0x0D && magic[2] == 0x0D && magic[3] == 0x0A)
                ReadNg(input, magic, observer);
            else
                ReadClassic(input, magic, observer);
        }

        private static void ReadClassic(Stream s, byte[] magic, Inspector o)
        {
            bool little = magic[0] == 0xD4 || magic[0] == 0x4D;
            bool valid = Eq(magic, new byte[]{0xD4,0xC3,0xB2,0xA1}) ||
                         Eq(magic, new byte[]{0x4D,0x3C,0xB2,0xA1}) ||
                         Eq(magic, new byte[]{0xA1,0xB2,0xC3,0xD4}) ||
                         Eq(magic, new byte[]{0xA1,0xB2,0x3C,0x4D});
            if (!valid) throw new InvalidDataException("Not a classic PCAP or PCAPNG file.");
            byte[] h = Exact(s, 20);
            if (U16(h, 0, little) != 2) throw new InvalidDataException("Unsupported PCAP version.");
            int link = (int)(U32(h, 16, little) & 0xffff);
            while (s.Position < s.Length)
            {
                h = Exact(s, 16);
                uint cap = U32(h, 8, little);
                uint original = U32(h, 12, little);
                if (cap > MaxBlock || cap > original) throw new InvalidDataException("Invalid PCAP record length.");
                o.Packet(link, Exact(s, (int)cap), cap < original);
            }
        }

        private static void ReadNg(Stream s, byte[] firstType, Inspector o)
        {
            byte[] type = firstType;
            bool little = true, section = false;
            var links = new List<int>();
            while (true)
            {
                byte[] len = Exact(s, 4);
                bool shb = Eq(type, new byte[]{0x0A,0x0D,0x0D,0x0A});
                if (shb)
                {
                    byte[] bom = Exact(s, 4);
                    if (Eq(bom, new byte[]{0x4D,0x3C,0x2B,0x1A})) little = true;
                    else if (Eq(bom, new byte[]{0x1A,0x2B,0x3C,0x4D})) little = false;
                    else throw new InvalidDataException("Invalid PCAPNG byte-order magic.");
                    int n = BlockLength(len, little, 28);
                    byte[] tail = Exact(s, n - 12);
                    if (U32(tail, tail.Length - 4, little) != (uint)n)
                        throw new InvalidDataException("PCAPNG section length mismatch.");
                    if (U16(tail, 0, little) != 1) throw new InvalidDataException("Unsupported PCAPNG version.");
                    section = true;
                    links.Clear();
                }
                else
                {
                    if (!section) throw new InvalidDataException("PCAPNG section missing.");
                    int n = BlockLength(len, little, 12);
                    byte[] body = Exact(s, n - 8);
                    if (U32(body, body.Length - 4, little) != (uint)n)
                        throw new InvalidDataException("PCAPNG block length mismatch.");
                    uint kind = U32(type, 0, little);
                    int bodyLen = body.Length - 4;
                    if (kind == 1)
                    {
                        if (bodyLen < 8 || links.Count >= 4096) throw new InvalidDataException("Invalid interface block.");
                        links.Add(U16(body, 0, little));
                    }
                    else if (kind == 6)
                    {
                        if (bodyLen < 20) throw new InvalidDataException("Short enhanced packet block.");
                        uint id = U32(body, 0, little), cap = U32(body, 12, little), orig = U32(body, 16, little);
                        if (id >= links.Count || cap > MaxBlock || cap > orig || cap > bodyLen - 20)
                            throw new InvalidDataException("Invalid enhanced packet block.");
                        var packet = new byte[(int)cap];
                        Buffer.BlockCopy(body, 20, packet, 0, packet.Length);
                        o.Packet(links[(int)id], packet, cap < orig);
                    }
                    else if (kind == 2 || kind == 3) o.UnsupportedRecords++;
                }
                if (s.Position == s.Length) return;
                type = Exact(s, 4);
            }
        }

        private static int BlockLength(byte[] b, bool little, int min)
        {
            uint n = U32(b, 0, little);
            if (n < min || n > MaxBlock || (n & 3) != 0)
                throw new InvalidDataException("Invalid PCAPNG block length.");
            return (int)n;
        }
        private static byte[] Exact(Stream s, int n)
        {
            var b = new byte[n];
            int i = 0;
            while (i < n)
            {
                int k = s.Read(b, i, n - i);
                if (k == 0) throw new EndOfStreamException("Truncated capture.");
                i += k;
            }
            return b;
        }
        public static bool Eq(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
        public static ushort U16(byte[] b, int p, bool le)
        {
            return (ushort)(le ? (b[p] | b[p+1] << 8) : (b[p] << 8 | b[p+1]));
        }
        public static uint U32(byte[] b, int p, bool le)
        {
            return le ? (uint)b[p] | (uint)b[p+1] << 8 | (uint)b[p+2] << 16 | (uint)b[p+3] << 24 :
                (uint)b[p] << 24 | (uint)b[p+1] << 16 | (uint)b[p+2] << 8 | (uint)b[p+3];
        }
    }

    internal sealed class Inspector
    {
        private readonly byte[] target;
        private readonly int port;
        private readonly bool hex, print;
        private readonly Dictionary<string, int> flows = new Dictionary<string, int>();
        private readonly HashSet<string> duplicates = new HashSet<string>();
        private readonly Dictionary<int, uint> bases = new Dictionary<int, uint>();
        public int TotalPackets, MatchingPackets, UnsupportedRecords, TruncatedRecords, DuplicateSegments;
        public int UniquePayloadSegments, OutboundSegments, InboundSegments;
        public long OutboundBytes, InboundBytes;
        private int shown;
        private const int DisplayLimit = 100;
        private const int MaxUnique = 100000;

        public Inspector(byte[] target, int port, bool hex, bool print)
        {
            this.target = target;
            this.port = port;
            this.hex = hex;
            this.print = print;
        }

        public void Packet(int link, byte[] b, bool truncated)
        {
            TotalPackets++;
            if (truncated) TruncatedRecords++;
            int p, protocol;
            if (link == 1)
            {
                if (b.Length < 14) return;
                p = 14; protocol = Capture.U16(b, 12, false);
                while (protocol == 0x8100 || protocol == 0x88A8 || protocol == 0x9100)
                {
                    if (b.Length < p + 4) return;
                    protocol = Capture.U16(b, p + 2, false); p += 4;
                }
                if (protocol != 0x0800) return;
            }
            else if (link == 101 || link == 228) p = 0;
            else if (link == 113)
            {
                if (b.Length < 16 || Capture.U16(b,14,false) != 0x0800) return;
                p = 16;
            }
            else if (link == 276)
            {
                if (b.Length < 20 || Capture.U16(b,0,false) != 0x0800) return;
                p = 20;
            }
            else { UnsupportedRecords++; return; }
            if (b.Length < p + 20 || (b[p] >> 4) != 4 || b[p+9] != 6) return;
            int ihl = (b[p] & 15) * 4;
            int ipLen = Capture.U16(b, p+2, false);
            if (ihl < 20 || ipLen < ihl + 20 || b.Length < p + ipLen) return;
            if ((Capture.U16(b, p+6, false) & 0x3FFF) != 0) return; // No IP fragment reassembly.
            int tcp = p + ihl;
            int src = Capture.U16(b,tcp,false), dst = Capture.U16(b,tcp+2,false);
            bool rx = EqualIp(b,p+12) && src == port;
            bool tx = EqualIp(b,p+16) && dst == port;
            if (rx == tx) return;
            int thl = (b[tcp+12] >> 4) * 4;
            if (thl < 20 || ipLen < ihl + thl) return;
            int peer = rx ? p+16 : p+12;
            string key = b[peer] + "." + b[peer+1] + "." + b[peer+2] + "." + b[peer+3] +
                         ":" + (rx ? dst : src);
            int flow;
            if (!flows.TryGetValue(key, out flow))
            {
                if (flows.Count >= 4096) throw new InvalidDataException("Too many TCP endpoints; use a short targeted capture.");
                flow = flows.Count + 1; flows.Add(key, flow);
            }
            MatchingPackets++;
            int count = ipLen - ihl - thl;
            int flags = b[tcp+13];
            if (count == 0)
            {
                if (print && shown < DisplayLimit && (flags & 0x07) != 0)
                {
                    Console.WriteLine("[FLOW {0:D2}] {1} control={2:X2}; payload=0", flow, rx ? "RX" : "TX", flags);
                    shown++;
                }
                return;
            }
            int start = tcp + thl;
            uint seq = Capture.U32(b,tcp+4,false);
            // Deduplicate exact TCP payload segment copies, not applications or partially overlapping segments.
            string digest;
            using (var sha = SHA256.Create()) digest = Convert.ToBase64String(sha.ComputeHash(b,start,count));
            string id = flow + ":" + rx + ":" + seq + ":" + count + ":" + digest;
            if (!duplicates.Add(id)) { DuplicateSegments++; return; }
            if (duplicates.Count > MaxUnique) throw new InvalidDataException("Too many segments; use shorter capture.");
            int lane = flow*2 + (rx ? 1 : 0);
            uint baseSeq;
            if (!bases.TryGetValue(lane,out baseSeq)) { baseSeq = seq; bases.Add(lane,seq); }
            long rel = unchecked((int)(seq-baseSeq));
            UniquePayloadSegments++;
            if (rx) { InboundSegments++; InboundBytes += count; }
            else { OutboundSegments++; OutboundBytes += count; }
            if (!print || shown >= DisplayLimit) return;
            Console.WriteLine("[FLOW {0:D2}] {1} relSeq={2} flags={3:X2} payload={4} bytes",
                flow, rx ? "RX" : "TX", rel, flags, count);
            if (hex) Console.WriteLine("  [LOCAL HEX PREVIEW] " + BitConverter.ToString(b,start,Math.Min(count,64)) +
                (count > 64 ? " ..." : ""));
            shown++;
        }
        private bool EqualIp(byte[] b, int p)
        {
            for (int i=0;i<4;i++) if (target[i] != b[p+i]) return false;
            return true;
        }
        public void Report()
        {
            Console.WriteLine("[TRACE] Offline TCP evidence only; no ANSL decoding and no PLC query.");
            Console.WriteLine("[SUMMARY] packets={0}; matched={1}; flows={2}; truncated={3}; unsupported={4}; exact duplicates={5}",
                TotalPackets,MatchingPackets,flows.Count,TruncatedRecords,UnsupportedRecords,DuplicateSegments);
            Console.WriteLine("[TX] segments={0}; segment bytes={1}",OutboundSegments,OutboundBytes);
            Console.WriteLine("[RX] segments={0}; segment bytes={1}",InboundSegments,InboundBytes);
            Console.WriteLine("[NOTE] TCP segments are NOT ANSL messages. Byte totals may include partial retransmissions. " +
                "Relative sequence offsets start at first captured payload. Display capped at 100 records.");
            if (UniquePayloadSegments == 0) Console.WriteLine("[NO PAYLOAD] Check filter, capture timing and interface.");
        }
    }

    internal static class SelfTest
    {
        public static void Run()
        {
            byte[] target = {192,0,2,10};
            byte[] packet = Packet(target,11169);
            var p = new Inspector(target,11169,false,false);
            using(var ms = new MemoryStream())
            {
                using(var w = new BinaryWriter(ms,System.Text.Encoding.UTF8,true))
                {
                    w.Write(0xa1b2c3d4U); w.Write((ushort)2); w.Write((ushort)4);
                    w.Write(0U); w.Write(0U); w.Write(65535U); w.Write(1U);
                    Record(w,packet); Record(w,packet); Record(w,Packet(target,11170));
                }
                ms.Position=0; Capture.Read(ms,p);
            }
            if (p.TotalPackets!=3 || p.MatchingPackets!=2 || p.UniquePayloadSegments!=1 ||
                p.OutboundBytes!=3 || p.DuplicateSegments!=1) throw new Exception("PCAP fixture failed.");
            p = new Inspector(target,11169,false,false);
            using(var ms = new MemoryStream())
            {
                using(var w = new BinaryWriter(ms,System.Text.Encoding.UTF8,true))
                {
                    w.Write(0x0a0d0d0aU); w.Write(28U); w.Write(0x1a2b3c4dU);
                    w.Write((ushort)1); w.Write((ushort)0); w.Write(-1L); w.Write(28U);
                    w.Write(1U);w.Write(20U);w.Write((ushort)1);w.Write((ushort)0);w.Write(65535U);w.Write(20U);
                    int padded=(packet.Length+3)&~3;
                    uint n=(uint)(32+padded);
                    w.Write(6U);w.Write(n);w.Write(0U);w.Write(0U);w.Write(1U);
                    w.Write((uint)packet.Length);w.Write((uint)packet.Length);w.Write(packet);
                    w.Write(new byte[padded-packet.Length]);w.Write(n);
                }
                ms.Position=0;Capture.Read(ms,p);
            }
            if(p.TotalPackets!=1 || p.OutboundBytes!=3) throw new Exception("PCAPNG fixture failed.");
            Console.WriteLine("[SELF-TEST] PASS: synthetic PCAP and PCAPNG parsing, port filter, duplicate segment handling.");
        }
        private static void Record(BinaryWriter w,byte[] b)
        {
            w.Write(0U);w.Write(0U);w.Write((uint)b.Length);w.Write((uint)b.Length);w.Write(b);
        }
        private static byte[] Packet(byte[] target,int port)
        {
            byte[] b=new byte[57];
            b[12]=8; b[14]=0x45; b[16]=0; b[17]=43; b[23]=6;
            b[26]=192;b[27]=0;b[28]=2;b[29]=1; Array.Copy(target,0,b,30,4);
            b[34]=0xC0;b[35]=0x01;b[36]=(byte)(port>>8);b[37]=(byte)port;
            b[41]=1;b[46]=0x50;b[47]=0x18;b[54]=1;b[55]=2;b[56]=3;
            return b;
        }
    }
}
