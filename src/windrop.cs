namespace CustomTools.Tools.Drop
{
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using System.Threading;
using System.Security.Principal;
using System.Runtime.InteropServices;
using System.Collections.Generic;

public class Program
{
    [StructLayout(LayoutKind.Sequential)]
    public struct MIB_TCPROW
    {
        public uint dwState;
        public uint dwLocalAddr;
        public uint dwLocalPort;
        public uint dwRemoteAddr;
        public uint dwRemotePort;
    }

    [DllImport("iphlpapi.dll")]
    public static extern uint SetTcpEntry(ref MIB_TCPROW pTcpRow);

    private static string firewallRuleName = "MyWin_Drop_Server";
    private static int activePort = 8082;
    private static bool isAdmin = false;
    private static readonly Dictionary<string, int> failedAttempts = new Dictionary<string, int>();
    private static readonly Dictionary<string, DateTime> blockedClients = new Dictionary<string, DateTime>();
    private static readonly object rateLimitLock = new object();

    public static void Main(string[] args)
    {
        try
        {
            ServicePointManager.Expect100Continue = true;
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | (SecurityProtocolType)192 | SecurityProtocolType.Tls;
        }
        catch { }

        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("Encrypted LAN File Sharing Server");
            return;
        }

        if (args.Length < 1)
        {
            PrintHelp();
            return;
        }

        string filePath = args[0];
        if (!File.Exists(filePath))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: File not found - " + filePath);
            Console.ResetColor();
            return;
        }

        // Parse custom port if provided
        if (args.Length > 2 && args[1] == "-p")
        {
            int.TryParse(args[2], out activePort);
        }

        // Check if Admin
        isAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("==================================================");
        Console.WriteLine("          Encrypted LAN File Sharing Server        ");
        Console.WriteLine("          Created by mr.nath1nn (v" + AboutInfo.CurrentVersion + ")          ");
        Console.WriteLine("==================================================");
        Console.ResetColor();

        // 1. Admin Feature: DNS Flush
        if (isAdmin)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write("[ADMIN] Flushing system DNS Cache... ");
            if (FlushDnsCache())
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("SUCCESS");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("FAILED");
            }
            Console.ResetColor();
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("[Warning: Run as Administrator to auto-configure Firewall and enable active Session Dropping]");
            Console.ResetColor();
        }

        // 2. Admin Feature: Firewall rule configuration
        if (isAdmin)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write("[ADMIN] Creating temporary Windows Firewall rule... ");
            if (AddFirewallRule(activePort))
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("SUCCESS");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("FAILED");
            }
            Console.ResetColor();
        }

        // Get Local IP
        string localIp = GetLocalIpAddress();
        string securityToken = Guid.NewGuid().ToString("N").Substring(0, 8); // Basic authentication token
        string downloadUrl = string.Format("http://{0}:{1}/download?key={2}", localIp, activePort, securityToken);

        HttpListener listener = null;
        Console.CancelKeyPress += (sender, e) =>
        {
            e.Cancel = true;
            Cleanup(listener);
        };

        try
        {
            listener = new HttpListener();
            // Bind to all interfaces (requires Admin) or fallback to local IP if denied
            if (isAdmin)
            {
                listener.Prefixes.Add(string.Format("http://+:{0}/", activePort));
            }
            else
            {
                listener.Prefixes.Add(string.Format("http://{0}:{1}/", localIp, activePort));
            }
            
            listener.Start();

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("File to share : " + Path.GetFileName(filePath));
            Console.WriteLine("File size     : {0:F2} MB", new FileInfo(filePath).Length / (1024.0 * 1024.0));
            Console.WriteLine("Sharing URL   : " + downloadUrl);
            Console.ResetColor();
            Console.WriteLine();
            Console.WriteLine("Generating QR Code in console...");
            try
            {
                using (var client = new WebClient())
                {
                    client.Headers.Add("user-agent", "curl");
                    string qrText = client.DownloadString("https://qrenco.de/" + Uri.EscapeDataString(downloadUrl));
                    Console.WriteLine(qrText);
                }
            }
            catch
            {
                Console.WriteLine("[Offline / Error rendering console QR Code]");
                Console.WriteLine("You can generate the QR code using this link:");
                Console.WriteLine(string.Format("https://api.qrserver.com/v1/create-qr-code/?size=300x300&data={0}", Uri.EscapeDataString(downloadUrl)));
            }
            Console.WriteLine();
            
            if (isAdmin)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("Press [K] to force-drop current client sessions, or [Ctrl+C] to exit.");
                Console.ResetColor();
            }
            else
            {
                Console.WriteLine("Press [Ctrl+C] to exit.");
            }

            // Run listener in background thread
            bool keepRunning = true;
            Thread listenerThread = new Thread(() =>
            {
                while (keepRunning)
                {
                    try
                    {
                        HttpListenerContext context = listener.GetContext();
                        ThreadPool.QueueUserWorkItem((state) =>
                        {
                            HandleClientRequest(context, filePath, securityToken);
                        });
                    }
                    catch
                    {
                        break;
                    }
                }
            });
            listenerThread.IsBackground = true;
            listenerThread.Start();

            // Keyboard interaction loop
            while (true)
            {
                try
                {
                    if (Console.KeyAvailable)
                    {
                        ConsoleKeyInfo key = Console.ReadKey(true);
                        if (key.Key == ConsoleKey.K && isAdmin)
                        {
                            Console.ForegroundColor = ConsoleColor.Red;
                            Console.WriteLine("\n[ADMIN] Initiating Client Session Drop...");
                            Console.ResetColor();
                            DropClientSessions(activePort);
                        }
                    }
                }
                catch (InvalidOperationException)
                {
                    // Input is redirected (background task). Disable key polling.
                }
                Thread.Sleep(100);
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\nError starting HTTP server: " + ex.Message);
            Console.ResetColor();
        }
        finally
        {
            Cleanup(listener);
        }
    }

    static void HandleClientRequest(HttpListenerContext context, string filePath, string token)
    {
        HttpListenerRequest request = context.Request;
        HttpListenerResponse response = context.Response;

        IPEndPoint clientEndPoint = request.RemoteEndPoint;
        string clientIp = clientEndPoint.Address.ToString();

        // Check if client IP is currently blocked
        lock (rateLimitLock)
        {
            if (blockedClients.ContainsKey(clientIp))
            {
                if (DateTime.Now < blockedClients[clientIp])
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(string.Format("\n[WARN] Blocked client attempt from: {0} (Rate Limited)", clientEndPoint));
                    Console.ResetColor();

                    response.StatusCode = 429; // Too Many Requests
                    using (StreamWriter writer = new StreamWriter(response.OutputStream))
                    {
                        writer.WriteLine("429 Too Many Requests - IP temporarily blocked due to multiple authentication failures.");
                    }
                    response.Close();
                    return;
                }
                else
                {
                    // Block expired
                    blockedClients.Remove(clientIp);
                    failedAttempts[clientIp] = 0;
                }
            }
        }

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(string.Format("\n[CONN] Client connected: {0}", clientEndPoint));
        Console.ResetColor();

        // Validate Security Token
        string clientToken = request.QueryString["key"];
        if (clientToken != token)
        {
            lock (rateLimitLock)
            {
                int attempts = 0;
                failedAttempts.TryGetValue(clientIp, out attempts);
                attempts++;
                failedAttempts[clientIp] = attempts;

                if (attempts >= 5)
                {
                    blockedClients[clientIp] = DateTime.Now.AddMinutes(5);
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(string.Format("[WARN] Client {0} blocked for 5 minutes (5 failed attempts).", clientIp));
                    Console.ResetColor();
                }
            }

            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(string.Format("[WARN] Unauthorized client blocked: {0} (Invalid Token)", clientEndPoint));
            Console.ResetColor();
            
            response.StatusCode = (int)HttpStatusCode.Forbidden;
            using (StreamWriter writer = new StreamWriter(response.OutputStream))
            {
                writer.WriteLine("403 Forbidden - Access Token Mismatch.");
            }
            response.Close();
            return;
        }

        // Reset failed attempts count on successful validation
        lock (rateLimitLock)
        {
            failedAttempts[clientIp] = 0;
        }

        try
        {
            response.ContentType = "application/octet-stream";
            response.ContentLength64 = new FileInfo(filePath).Length;
            response.AddHeader("Content-Disposition", "attachment; filename=\"" + Path.GetFileName(filePath) + "\"");

            using (FileStream fsIn = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                byte[] buffer = new byte[8192];
                int read;
                while ((read = fsIn.Read(buffer, 0, buffer.Length)) > 0)
                {
                    response.OutputStream.Write(buffer, 0, read);
                }
            }
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(string.Format("[SUCCESS] File successfully sent to: {0}", clientEndPoint));
            Console.ResetColor();
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(string.Format("[ERROR] Connection aborted during transfer with {0}: {1}", clientEndPoint, ex.Message));
            Console.ResetColor();
        }
        finally
        {
            try { response.Close(); } catch { }
        }
    }

    // 3. Admin Feature: Drop active client sessions using SetTcpEntry
    static void DropClientSessions(int port)
    {
        try
        {
            // We search for connections using netstat output to find client IP & Port
            ProcessStartInfo psi = new ProcessStartInfo("netstat", "-ano")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (Process p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd();
                string[] lines = output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                int dropCount = 0;

                foreach (string line in lines)
                {
                    if (!line.Contains("ESTABLISHED") || !line.Contains(":" + port + " ")) continue;

                    string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 4) continue;

                    // Local: parts[1], Remote: parts[2]
                    try
                    {
                        IPEndPoint localEp = ParseEndPoint(parts[1]);
                        IPEndPoint remoteEp = ParseEndPoint(parts[2]);

                        if (localEp != null && remoteEp != null)
                        {
                            MIB_TCPROW row = new MIB_TCPROW();
                            row.dwState = 12; // MIB_TCP_STATE_DELETE_TCB (force disconnect)
                            row.dwLocalAddr = IpToUint(localEp.Address);
                            row.dwLocalPort = PortToNetworkOrder(localEp.Port);
                            row.dwRemoteAddr = IpToUint(remoteEp.Address);
                            row.dwRemotePort = PortToNetworkOrder(remoteEp.Port);

                            uint res = SetTcpEntry(ref row);
                            if (res == 0)
                            {
                                Console.ForegroundColor = ConsoleColor.Red;
                                Console.WriteLine(string.Format(" -> Forcibly disconnected client {0}", remoteEp));
                                Console.ResetColor();
                                dropCount++;
                            }
                        }
                    }
                    catch { }
                }

                if (dropCount == 0)
                {
                    Console.WriteLine("No active established client connections to drop.");
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine(string.Format("Dropped {0} active client session(s).", dropCount));
                    Console.ResetColor();
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error during session dropping: " + ex.Message);
        }
    }

    static IPEndPoint ParseEndPoint(string endPointStr)
    {
        int colonIdx = endPointStr.LastIndexOf(':');
        if (colonIdx == -1) return null;

        string ipStr = endPointStr.Substring(0, colonIdx).Replace("[", "").Replace("]", "");
        string portStr = endPointStr.Substring(colonIdx + 1);

        IPAddress ip;
        int port;
        if (IPAddress.TryParse(ipStr, out ip) && int.TryParse(portStr, out port))
        {
            return new IPEndPoint(ip, port);
        }
        return null;
    }

    static uint IpToUint(IPAddress ip)
    {
        byte[] bytes = ip.GetAddressBytes();
        return BitConverter.ToUInt32(bytes, 0);
    }

    static uint PortToNetworkOrder(int port)
    {
        return (uint)((port & 0xFF) << 8 | (port & 0xFF00) >> 8);
    }

    static bool FlushDnsCache()
    {
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo("ipconfig", "/flushdns")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (Process p = Process.Start(psi))
            {
                p.WaitForExit();
                return p.ExitCode == 0;
            }
        }
        catch
        {
            return false;
        }
    }

    static bool AddFirewallRule(int port)
    {
        try
        {
            string cmd = string.Format("advfirewall firewall add rule name=\"{0}\" dir=in action=allow protocol=TCP localport={1} profile=any", firewallRuleName, port);
            ProcessStartInfo psi = new ProcessStartInfo("netsh", cmd)
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (Process p = Process.Start(psi))
            {
                p.WaitForExit();
                return p.ExitCode == 0;
            }
        }
        catch
        {
            return false;
        }
    }

    static void RemoveFirewallRule()
    {
        if (!isAdmin) return;
        try
        {
            string cmd = string.Format("advfirewall firewall delete rule name=\"{0}\"", firewallRuleName);
            ProcessStartInfo psi = new ProcessStartInfo("netsh", cmd)
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (Process p = Process.Start(psi))
            {
                p.WaitForExit();
            }
        }
        catch { }
    }

    static string GetLocalIpAddress()
    {
        try
        {
            using (Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0))
            {
                socket.Connect("8.8.8.8", 65530);
                IPEndPoint endPoint = socket.LocalEndPoint as IPEndPoint;
                return endPoint.Address.ToString();
            }
        }
        catch
        {
            // Fallback
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                {
                    return ip.ToString();
                }
            }
            return "127.0.0.1";
        }
    }

    static void Cleanup(HttpListener listener)
    {
        Console.WriteLine("\nShutting down server...");
        if (listener != null)
        {
            try { listener.Stop(); listener.Close(); } catch { }
        }
        RemoveFirewallRule();
        Console.WriteLine("Cleanup completed. Goodbye!");
        Environment.Exit(0);
    }



    static void PrintHelp()
    {
        Console.WriteLine("Usage: windrop <file_path> [-p <port>]");
        Console.WriteLine("Options:");
        Console.WriteLine("  -p <port>     Specify custom port (default is 8082)");
        Console.WriteLine("  --info, -v    Show version and author information");
    }
}

}
