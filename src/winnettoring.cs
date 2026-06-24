namespace CustomTools.Tools.Nettoring
{
using System;
using System.Net;
using System.Net.Sockets;
using System.Collections.Generic;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Net.NetworkInformation;

public class Program
{
    private static bool keepSniffing = true;
    private static string filterProto = "ALL";
    private static int filterPort = -1;
    private static bool showHexDump = false;

    public static void Main(string[] args)
    {
        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("WinNetToring - Raw Packet Sniffer Tool");
            return;
        }

        // Check for Administrator privileges
        bool isAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        if (!isAdmin)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: nettoring requires Administrator privileges to capture raw network packets.");
            Console.ResetColor();
            return;
        }

        string selectedIp = null;

        // Parse arguments
        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i].ToLower();
            if (arg == "-i" && i + 1 < args.Length)
            {
                selectedIp = args[++i];
            }
            else if (arg == "-p" && i + 1 < args.Length)
            {
                filterProto = args[++i].ToUpper();
            }
            else if (arg == "--port" && i + 1 < args.Length)
            {
                int.TryParse(args[++i], out filterPort);
            }
            else if (arg == "-x")
            {
                showHexDump = true;
            }
            else if (arg == "-h" || arg == "--help")
            {
                PrintHelp();
                return;
            }
        }

        // List active interfaces if none selected
        if (selectedIp == null)
        {
            List<string> localIps = GetLocalIPv4Addresses();
            if (localIps.Count == 0)
            {
                Console.WriteLine("No active IPv4 interfaces found.");
                return;
            }
            else if (localIps.Count == 1)
            {
                selectedIp = localIps[0];
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("Multiple active network interfaces detected:");
                Console.ResetColor();
                for (int i = 0; i < localIps.Count; i++)
                {
                    Console.WriteLine(string.Format("  [{0}] {1}", i + 1, localIps[i]));
                }
                Console.Write("\nSelect interface index to sniff: ");
                string choiceStr = Console.ReadLine();
                int choice;
                if (int.TryParse(choiceStr, out choice) && choice >= 1 && choice <= localIps.Count)
                {
                    selectedIp = localIps[choice - 1];
                }
                else
                {
                    Console.WriteLine("Invalid choice. Selecting index [1] by default.");
                    selectedIp = localIps[0];
                }
            }
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("==================================================");
        Console.WriteLine("          WinNetToring - Raw Packet Sniffer           ");
        Console.WriteLine("          Created by mr.nath1nn (v" + AboutInfo.CurrentVersion + ")          ");
        Console.WriteLine("==================================================");
        Console.ResetColor();

        Console.WriteLine(string.Format("Binding to Interface : {0}", selectedIp));
        Console.WriteLine(string.Format("Protocol Filter      : {0}", filterProto));
        Console.WriteLine(string.Format("Port Filter          : {0}", filterPort == -1 ? "ALL" : filterPort.ToString()));
        Console.WriteLine(string.Format("Hex Dump (-x)        : {0}", showHexDump ? "ENABLED" : "DISABLED"));
        
        if (GetInterfaceType(selectedIp) == NetworkInterfaceType.Wireless80211)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Warning: Sniffing on a Wi-Fi interface. Promiscuous mode raw sockets may not");
            Console.WriteLine("         capture all LAN traffic due to Windows driver restrictions.");
            Console.ResetColor();
        }

        Console.WriteLine("\nStarting capture... Press Ctrl+C to stop.");
        Console.WriteLine(new string('-', 85));

        Socket mainSocket = null;
        try
        {
            mainSocket = new Socket(AddressFamily.InterNetwork, SocketType.Raw, ProtocolType.IP);
            mainSocket.Bind(new IPEndPoint(IPAddress.Parse(selectedIp), 0));
            
            // Set promiscuous mode (SIO_RCVALL Receive All packets)
            byte[] inValue = new byte[] { 1, 0, 0, 0 };
            byte[] outValue = new byte[] { 0, 0, 0, 0 };
            mainSocket.IOControl(IOControlCode.ReceiveAll, inValue, outValue);

            // Sniffing loop
            byte[] buffer = new byte[65536];

            Console.CancelKeyPress += (sender, e) =>
            {
                e.Cancel = true;
                keepSniffing = false;
                if (mainSocket != null)
                {
                    try { mainSocket.Close(); } catch { }
                }
            };

            while (keepSniffing)
            {
                int bytesRead = mainSocket.Receive(buffer);
                if (bytesRead > 0)
                {
                    ParseIPPacket(buffer, bytesRead);
                }
            }
        }
        catch (Exception ex)
        {
            if (keepSniffing)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\nError during capture: " + ex.Message);
                Console.ResetColor();
            }
        }
        finally
        {
            if (mainSocket != null)
            {
                try { mainSocket.Close(); } catch { }
            }
            Console.WriteLine("\nCapture stopped. Cleaned up successfully.");
        }
    }

    static void ParseIPPacket(byte[] buffer, int bytesRead)
    {
        try
        {
            // Parse IPv4 Header
            byte ipVersion = (byte)(buffer[0] >> 4);
            if (ipVersion != 4) return; // IPv4 only

            int ipHeaderLength = (buffer[0] & 0x0F) * 4;
            byte protocolByte = buffer[9];

            string srcIp = string.Format("{0}.{1}.{2}.{3}", buffer[12], buffer[13], buffer[14], buffer[15]);
            string destIp = string.Format("{0}.{1}.{2}.{3}", buffer[16], buffer[17], buffer[18], buffer[19]);

            string protoName = "Unknown";
            string infoStr = "";
            int srcPort = -1;
            int destPort = -1;
            int payloadIndex = ipHeaderLength;

            if (protocolByte == 6) // TCP
            {
                protoName = "TCP";
                int offset = ipHeaderLength;
                srcPort = (buffer[offset] << 8) + buffer[offset + 1];
                destPort = (buffer[offset + 2] << 8) + buffer[offset + 3];

                byte flags = buffer[offset + 13];
                List<string> activeFlags = new List<string>();
                if ((flags & 0x02) != 0) activeFlags.Add("SYN");
                if ((flags & 0x10) != 0) activeFlags.Add("ACK");
                if ((flags & 0x01) != 0) activeFlags.Add("FIN");
                if ((flags & 0x04) != 0) activeFlags.Add("RST");
                if ((flags & 0x08) != 0) activeFlags.Add("PSH");
                if ((flags & 0x20) != 0) activeFlags.Add("URG");

                int tcpHeaderLength = ((buffer[offset + 12] & 0xF0) >> 4) * 4;
                payloadIndex = ipHeaderLength + tcpHeaderLength;
                
                infoStr = string.Format("Flags=[{0}]", string.Join(",", activeFlags.ToArray()));
            }
            else if (protocolByte == 17) // UDP
            {
                protoName = "UDP";
                int offset = ipHeaderLength;
                srcPort = (buffer[offset] << 8) + buffer[offset + 1];
                destPort = (buffer[offset + 2] << 8) + buffer[offset + 3];
                int udpLength = (buffer[offset + 4] << 8) + buffer[offset + 5];
                payloadIndex = ipHeaderLength + 8;
                infoStr = string.Format("Length={0}", udpLength);
            }
            else if (protocolByte == 1) // ICMP
            {
                protoName = "ICMP";
                int offset = ipHeaderLength;
                byte type = buffer[offset];
                byte code = buffer[offset + 1];
                payloadIndex = ipHeaderLength + 4;
                
                string icmpType = "Info";
                if (type == 8) icmpType = "Ping Request";
                else if (type == 0) icmpType = "Ping Reply";
                else if (type == 3) icmpType = "Unreachable";

                infoStr = string.Format("Type={0} ({1}), Code={2}", type, icmpType, code);
            }

            // Apply Filters
            if (filterProto != "ALL" && filterProto != protoName) return;
            if (filterPort != -1 && srcPort != filterPort && destPort != filterPort) return;

            // Output Packet Summary Line
            ConsoleColor origColor = Console.ForegroundColor;
            if (protoName == "TCP") Console.ForegroundColor = ConsoleColor.Green;
            else if (protoName == "UDP") Console.ForegroundColor = ConsoleColor.Yellow;
            else if (protoName == "ICMP") Console.ForegroundColor = ConsoleColor.Magenta;

            string srcAddress = srcPort != -1 ? string.Format("{0}:{1}", srcIp, srcPort) : srcIp;
            string destAddress = destPort != -1 ? string.Format("{0}:{1}", destIp, destPort) : destIp;

            Console.WriteLine(string.Format("[{0:HH:mm:ss.fff}] {1,-5} {2,-25} -> {3,-25} | Size={4,-4} | {5}",
                DateTime.Now, protoName, srcAddress, destAddress, bytesRead, infoStr));
            Console.ResetColor();

            // Display Hex/ASCII Dump if requested
            if (showHexDump && payloadIndex < bytesRead)
            {
                int payloadLength = bytesRead - payloadIndex;
                byte[] payload = new byte[payloadLength];
                Array.Copy(buffer, payloadIndex, payload, 0, payloadLength);
                PrintHexDump(payload);
            }
        }
        catch { }
    }

    static void PrintHexDump(byte[] data)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        int len = data.Length;
        for (int i = 0; i < len; i += 16)
        {
            // Write Offset
            Console.Write(string.Format("  {0:X4}  ", i));

            // Write HEX bytes
            for (int j = 0; j < 16; j++)
            {
                if (i + j < len)
                {
                    Console.Write(string.Format("{0:X2} ", data[i + j]));
                }
                else
                {
                    Console.Write("   ");
                }
                if (j == 7) Console.Write(" "); // Divide by 8 bytes
            }
            Console.Write(" |  ");

            // Write ASCII representation
            for (int j = 0; j < 16; j++)
            {
                if (i + j < len)
                {
                    char c = (char)data[i + j];
                    if (char.IsControl(c) || c < 32 || c > 126)
                    {
                        Console.Write(".");
                    }
                    else
                    {
                        Console.Write(c);
                    }
                }
                else
                {
                    Console.Write(" ");
                }
            }
            Console.WriteLine();
        }
        Console.WriteLine();
        Console.ResetColor();
    }

    static List<string> GetLocalIPv4Addresses()
    {
        List<string> list = new List<string>();
        try
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    list.Add(ip.ToString());
                }
            }
        }
        catch { }
        return list;
    }

    static NetworkInterfaceType GetInterfaceType(string ipAddress)
    {
        try
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                foreach (UnicastIPAddressInformation ip in ni.GetIPProperties().UnicastAddresses)
                {
                    if (ip.Address.ToString() == ipAddress)
                    {
                        return ni.NetworkInterfaceType;
                    }
                }
            }
        }
        catch { }
        return NetworkInterfaceType.Unknown;
    }

    static void PrintHelp()
    {
        Console.WriteLine("Usage: winnettoring [options]");
        Console.WriteLine("Options:");
        Console.WriteLine("  -i <ip>       IP address of interface to bind");
        Console.WriteLine("  -p <proto>    Protocol filter: TCP, UDP, ICMP, or ALL (default is ALL)");
        Console.WriteLine("  --port <num>  TCP/UDP Port number to filter");
        Console.WriteLine("  -x            Print payload as Hex/ASCII hex dump");
        Console.WriteLine("  -h, --help    Show this help screen");
        Console.WriteLine("  --info, -v    Show version and author details");
    }
}

}
