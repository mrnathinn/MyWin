namespace CustomTools.Tools.Ports
{
using System;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Security.Principal;

public class Program
{
    public static void Main(string[] args)
    {
        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("Port Status & Process Revealer");
            return;
        }

        if (args.Length > 1 && args[0] == "-k")
        {
            KillProcessOnPort(args[1]);
            return;
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("==================================================");
        Console.WriteLine("          Port Status & Process Revealer          ");
        Console.WriteLine("          Created by mr.nath1nn (v" + AboutInfo.CurrentVersion + ")          ");
        Console.WriteLine("==================================================");
        Console.ResetColor();

        // Check Admin privilege
        bool isAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write("Access Privilege: ");
        if (isAdmin)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Administrator (Elevated)");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Standard User (Non-Elevated)");
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("[Warning: Run as Administrator to reveal all process names and kill ports]");
        }
        Console.ResetColor();
        Console.WriteLine();

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("{0,-10} {1,-15} {2,-10} {3}", "Protocol", "Local Port", "PID", "Process Name");
        Console.WriteLine(new string('-', 60));
        Console.ResetColor();

        try
        {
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

                foreach (string line in lines)
                {
                    string trimmed = line.Trim();
                    Match tcpMatch = Regex.Match(trimmed, @"^TCP\s+(?<local>\S+)\s+(?<foreign>\S+)\s+(?<state>\S+)\s+(?<pid>\d+)$", RegexOptions.IgnoreCase);
                    Match udpMatch = Regex.Match(trimmed, @"^UDP\s+(?<local>\S+)\s+(?<foreign>\S+)\s+(?<pid>\d+)$", RegexOptions.IgnoreCase);

                    if (tcpMatch.Success)
                    {
                        string localAddr = tcpMatch.Groups["local"].Value;
                        string foreignAddr = tcpMatch.Groups["foreign"].Value;
                        string pidStr = tcpMatch.Groups["pid"].Value;

                        // Heuristic: Listening ports have 0 (or *) as foreign port
                        if (foreignAddr == "0.0.0.0:0" || foreignAddr == "[::]:0" || foreignAddr.EndsWith(":0") || foreignAddr.EndsWith("*"))
                        {
                            string port = localAddr.Substring(localAddr.LastIndexOf(':') + 1);
                            string processName = GetProcessName(pidStr);
                            Console.WriteLine("{0,-10} {1,-15} {2,-10} {3}", "TCP", port, pidStr, processName);
                        }
                    }
                    else if (udpMatch.Success)
                    {
                        string localAddr = udpMatch.Groups["local"].Value;
                        string pidStr = udpMatch.Groups["pid"].Value;

                        string port = localAddr.Substring(localAddr.LastIndexOf(':') + 1);
                        string processName = GetProcessName(pidStr);
                        Console.WriteLine("{0,-10} {1,-15} {2,-10} {3}", "UDP", port, pidStr, processName);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: " + ex.Message);
            Console.ResetColor();
        }
    }

    static string GetProcessName(string pidStr)
    {
        string processName = "Unknown";
        try
        {
            int pid = int.Parse(pidStr);
            processName = Process.GetProcessById(pid).ProcessName + ".exe";
        }
        catch { }
        return processName;
    }

    static void KillProcessOnPort(string port)
    {
        Console.WriteLine("Searching process on port: " + port);
        try
        {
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

                foreach (string line in lines)
                {
                    string trimmed = line.Trim();
                    Match tcpMatch = Regex.Match(trimmed, @"^TCP\s+(?<local>\S+)\s+(?<foreign>\S+)\s+(?<state>\S+)\s+(?<pid>\d+)$", RegexOptions.IgnoreCase);
                    Match udpMatch = Regex.Match(trimmed, @"^UDP\s+(?<local>\S+)\s+(?<foreign>\S+)\s+(?<pid>\d+)$", RegexOptions.IgnoreCase);

                    string foundPidStr = null;
                    string foundProto = null;

                    if (tcpMatch.Success)
                    {
                        string localAddr = tcpMatch.Groups["local"].Value;
                        string foreignAddr = tcpMatch.Groups["foreign"].Value;
                        string localPort = localAddr.Substring(localAddr.LastIndexOf(':') + 1);

                        if (localPort == port && (foreignAddr == "0.0.0.0:0" || foreignAddr == "[::]:0" || foreignAddr.EndsWith(":0") || foreignAddr.EndsWith("*")))
                        {
                            foundPidStr = tcpMatch.Groups["pid"].Value;
                            foundProto = "TCP";
                        }
                    }
                    else if (udpMatch.Success)
                    {
                        string localAddr = udpMatch.Groups["local"].Value;
                        string localPort = localAddr.Substring(localAddr.LastIndexOf(':') + 1);

                        if (localPort == port)
                        {
                            foundPidStr = udpMatch.Groups["pid"].Value;
                            foundProto = "UDP";
                        }
                    }

                    if (foundPidStr != null)
                    {
                        int pid = int.Parse(foundPidStr);
                        string procName = "Unknown";
                        try { procName = Process.GetProcessById(pid).ProcessName; } catch { }

                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine("Killing Process: {0} (PID: {1}) binding on {2} port {3}...", procName, pid, foundProto, port);
                        Console.ResetColor();

                        Process.GetProcessById(pid).Kill();
                        
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine("Successfully terminated!");
                        Console.ResetColor();
                        return;
                    }
                }
            }
            Console.WriteLine("No active process found listening on port " + port);
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Failed to terminate process: " + ex.Message);
            Console.ResetColor();
        }
    }
}

}
