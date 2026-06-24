namespace CustomTools.Tools.Dns
{
using System;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text;

public class Program
{
    private static readonly Dictionary<string, string> DnsServers = new Dictionary<string, string>
    {
        { "Cloudflare", "1.1.1.1" },
        { "Google DNS", "8.8.8.8" },
        { "Quad9 DNS", "9.9.9.9" },
        { "AdGuard DNS", "94.140.14.14" }
    };

    private static readonly Dictionary<string, ushort> RecordTypes = new Dictionary<string, ushort>
    {
        { "A", 1 },
        { "NS", 2 },
        { "CNAME", 5 },
        { "MX", 15 },
        { "TXT", 16 },
        { "AAAA", 28 }
    };

    public static void Main(string[] args)
    {
        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("Domain Name Lookup & DNS Speed Benchmarker");
            return;
        }

        if (args.Length == 0)
        {
            PrintHelp();
            return;
        }

        string cmd = args[0].ToLower();

        if (cmd == "resolve")
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: windns resolve <domain> [record_type]");
                return;
            }
            string domain = args[1];
            string type = args.Length > 2 ? args[2].ToUpper() : "ALL";
            ResolveDns(domain, type);
        }
        else if (cmd == "bench")
        {
            string domain = args.Length > 1 ? args[1] : "google.com";
            BenchmarkDns(domain);
        }
        else
        {
            PrintHelp();
        }
    }

    static void ResolveDns(string domain, string type)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(string.Format("Resolving DNS records for: {0} ({1})", domain, type));
        Console.ResetColor();

        bool hasOutput = false;

        List<string> queryTypes = new List<string>();
        if (type == "ALL")
        {
            queryTypes.AddRange(RecordTypes.Keys);
        }
        else if (RecordTypes.ContainsKey(type))
        {
            queryTypes.Add(type);
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: Unsupported record type: " + type);
            Console.ResetColor();
            return;
        }

        foreach (string t in queryTypes)
        {
            ushort typeNum = RecordTypes[t];
            List<string> records = QueryDnsResolver(domain, typeNum);
            if (records.Count > 0)
            {
                foreach (string val in records)
                {
                    PrintRecord(t, val);
                    hasOutput = true;
                }
            }
        }

        if (!hasOutput)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("No records resolved or domain not found.");
            Console.ResetColor();
        }
    }

    static List<string> QueryDnsResolver(string domain, ushort recordType)
    {
        var results = new List<string>();
        try
        {
            byte[] request = BuildDnsRequest(domain, recordType);
            using (var udp = new UdpClient())
            {
                udp.Client.SendTimeout = 2500;
                udp.Client.ReceiveTimeout = 2500;
                
                // Primary: Cloudflare
                var ep = new IPEndPoint(IPAddress.Parse("1.1.1.1"), 53);
                udp.Send(request, request.Length, ep);

                var response = udp.Receive(ref ep);
                results = ParseDnsResponse(response, recordType);
            }
        }
        catch
        {
            // Fallback: Google DNS
            try
            {
                byte[] request = BuildDnsRequest(domain, recordType);
                using (var udp = new UdpClient())
                {
                    udp.Client.SendTimeout = 2500;
                    udp.Client.ReceiveTimeout = 2500;
                    
                    var ep = new IPEndPoint(IPAddress.Parse("8.8.8.8"), 53);
                    udp.Send(request, request.Length, ep);

                    var response = udp.Receive(ref ep);
                    results = ParseDnsResponse(response, recordType);
                }
            }
            catch { }
        }
        return results;
    }

    static byte[] BuildDnsRequest(string domain, ushort recordType)
    {
        List<byte> packet = new List<byte>();

        // Header Section
        packet.Add(0x12); packet.Add(0x34); // Transaction ID
        packet.Add(0x01); packet.Add(0x00); // Flags: Standard Query, Recursion Desired
        packet.Add(0x00); packet.Add(0x01); // Questions: 1
        packet.Add(0x00); packet.Add(0x00); // Answer RRs: 0
        packet.Add(0x00); packet.Add(0x00); // Authority RRs: 0
        packet.Add(0x00); packet.Add(0x00); // Additional RRs: 0

        // Question Section: Query Name
        string[] labels = domain.Split('.');
        foreach (string label in labels)
        {
            packet.Add((byte)label.Length);
            foreach (char c in label)
            {
                packet.Add((byte)c);
            }
        }
        packet.Add(0x00); // Terminate query name

        // Query Type
        packet.Add((byte)((recordType >> 8) & 0xFF));
        packet.Add((byte)(recordType & 0xFF));
        
        // Query Class: IN (1)
        packet.Add(0x00); packet.Add(0x01);

        return packet.ToArray();
    }

    static List<string> ParseDnsResponse(byte[] response, ushort targetType)
    {
        var results = new List<string>();
        try
        {
            if (response.Length < 12) return results;

            // Read QDCOUNT and ANCOUNT
            int qdCount = (response[4] << 8) | response[5];
            int anCount = (response[6] << 8) | response[7];

            int pos = 12;

            // Skip Question Section
            for (int q = 0; q < qdCount; q++)
            {
                pos = SkipName(response, pos);
                pos += 4; // Skip Type (2) and Class (2)
            }

            // Read Answers Section
            for (int a = 0; a < anCount; a++)
            {
                pos = SkipName(response, pos); // Skip answer name
                if (pos + 10 > response.Length) break;

                ushort type = (ushort)((response[pos] << 8) | response[pos + 1]);
                ushort rdLength = (ushort)((response[pos + 8] << 8) | response[pos + 9]);

                pos += 10;

                if (pos + rdLength > response.Length) break;

                if (type == targetType)
                {
                    string data = ParseRecordData(response, type, pos, rdLength);
                    if (!string.IsNullOrEmpty(data))
                    {
                        results.Add(data);
                    }
                }

                pos += rdLength;
            }
        }
        catch { }
        return results;
    }

    static int SkipName(byte[] response, int pos)
    {
        while (pos < response.Length)
        {
            byte len = response[pos];
            if (len == 0) return pos + 1;
            if ((len & 0xC0) == 0xC0) // Compressed name pointer
            {
                return pos + 2;
            }
            pos += 1 + len;
        }
        return pos;
    }

    static string ParseRecordData(byte[] response, ushort type, int pos, int rdLength)
    {
        if (type == 1) // A record (IPv4)
        {
            if (rdLength == 4)
            {
                return string.Format("{0}.{1}.{2}.{3}", response[pos], response[pos + 1], response[pos + 2], response[pos + 3]);
            }
        }
        else if (type == 28) // AAAA record (IPv6)
        {
            if (rdLength == 16)
            {
                var ipBytes = new byte[16];
                Buffer.BlockCopy(response, pos, ipBytes, 0, 16);
                return new IPAddress(ipBytes).ToString();
            }
        }
        else if (type == 2 || type == 5) // NS or CNAME record
        {
            return ReadDnsName(response, pos);
        }
        else if (type == 15) // MX record (Preference + Exchange)
        {
            if (rdLength > 2)
            {
                ushort pref = (ushort)((response[pos] << 8) | response[pos + 1]);
                string exchange = ReadDnsName(response, pos + 2);
                return string.Format("[Preference: {0}] {1}", pref, exchange);
            }
        }
        else if (type == 16) // TXT record
        {
            int p = pos;
            var sb = new StringBuilder();
            while (p < pos + rdLength)
            {
                byte len = response[p++];
                if (p + len > pos + rdLength) break;
                sb.Append(Encoding.ASCII.GetString(response, p, len));
                p += len;
            }
            return sb.ToString();
        }
        return null;
    }

    static string ReadDnsName(byte[] response, int pos)
    {
        var sb = new StringBuilder();
        int maxLoops = 100; // Prevent infinite loops on corrupt pointers

        while (pos < response.Length && maxLoops-- > 0)
        {
            byte len = response[pos];
            if (len == 0)
            {
                break;
            }
            if ((len & 0xC0) == 0xC0) // Pointer
            {
                if (pos + 1 >= response.Length) break;
                int offset = ((len & 0x3F) << 8) | response[pos + 1];
                pos = offset;
                continue;
            }

            pos++;
            if (pos + len > response.Length) break;
            if (sb.Length > 0) sb.Append(".");
            sb.Append(Encoding.ASCII.GetString(response, pos, len));
            pos += len;
        }

        return sb.ToString();
    }

    static void PrintRecord(string type, string value)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write(string.Format("{0,-10}: ", type));
        Console.ResetColor();
        Console.WriteLine(value);
    }

    static void BenchmarkDns(string domain)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(string.Format("Benchmarking DNS Server Latencies for domain: {0}", domain));
        Console.WriteLine(string.Format("{0,-15} | {1,-15} | {2}", "DNS Provider", "IP Address", "Latency (ms)"));
        Console.WriteLine(new string('-', 50));
        Console.ResetColor();

        byte[] requestPacket = BuildDnsRequest(domain, 1); // Query A record

        foreach (var server in DnsServers)
        {
            Console.Write(string.Format("{0,-15} | {1,-15} | ", server.Key, server.Value));
            long latency = MeasureUdpDnsLatency(server.Value, requestPacket);
            if (latency >= 0)
            {
                if (latency < 50) Console.ForegroundColor = ConsoleColor.Green;
                else if (latency < 150) Console.ForegroundColor = ConsoleColor.Yellow;
                else Console.ForegroundColor = ConsoleColor.Red;

                Console.WriteLine(string.Format("{0} ms", latency));
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("TIMEOUT / FAILED");
            }
            Console.ResetColor();
        }
    }

    static long MeasureUdpDnsLatency(string serverIp, byte[] request)
    {
        try
        {
            using (UdpClient udp = new UdpClient())
            {
                udp.Client.ReceiveTimeout = 2000;
                udp.Connect(serverIp, 53);

                Stopwatch sw = Stopwatch.StartNew();
                udp.Send(request, request.Length);

                IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                byte[] response = udp.Receive(ref remote);
                sw.Stop();

                if (response != null && response.Length > 0)
                {
                    return sw.ElapsedMilliseconds;
                }
            }
        }
        catch { }
        return -1;
    }

    static void PrintHelp()
    {
        Console.WriteLine("Usage: windns <command>");
        Console.WriteLine("Commands:");
        Console.WriteLine("  resolve <domain> [type]   Lookup DNS records (A, AAAA, MX, TXT, NS, CNAME)");
        Console.WriteLine("  bench [domain]            Benchmark response speeds of major DNS resolvers");
        Console.WriteLine("  --info, -v                Show version and author details");
    }
}

}
