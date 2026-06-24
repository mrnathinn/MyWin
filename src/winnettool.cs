namespace CustomTools.Tools.NetTool
{
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;

public class Program
{
    public static void Main(string[] args)
    {
        try
        {
            ServicePointManager.Expect100Continue = true;
            // Force TLS 1.2 (3072), TLS 1.1 (768), and TLS 1.0 (192) dynamically for C# 5 compiler compatibility
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
        }
        catch { }

        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("NetTool - Network Diagnostics Suite");
            return;
        }

        if (args.Length == 0)
        {
            PrintHelp();
            return;
        }

        string cmd = args[0].ToLower();

        try
        {
            if (cmd == "ip")
            {
                ShowIpInfo();
            }
            else if (cmd == "speed")
            {
                RunSpeedTest();
            }
            else if (cmd == "scan")
            {
                if (args.Length < 2)
                {
                    Console.WriteLine("Usage: winnettool scan <target_ip_or_host>");
                    return;
                }
                RunPortScan(args[1]);
            }
            else
            {
                PrintHelp();
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: " + ex.Message);
            Console.ResetColor();
        }
    }

    static void ShowIpInfo()
    {
        Console.WriteLine("Fetching Public IP info...");
        try
        {
            using (var client = new TimeoutWebClient())
            {
                client.Headers.Add("user-agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                
                string json = client.DownloadString("http://ip-api.com/json/").Trim();
                string ip = MatchJsonField(json, "query");
                string city = MatchJsonField(json, "city");
                string country = MatchJsonField(json, "country");
                string isp = MatchJsonField(json, "isp");

                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write("Public IP  : ");
                Console.ResetColor();
                Console.WriteLine(ip);

                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write("Location   : ");
                Console.ResetColor();
                Console.WriteLine(string.Format("{0}, {1}", city, country));

                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write("ISP        : ");
                Console.ResetColor();
                Console.WriteLine(isp);
            }
        }
        catch (WebException webEx)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Network Connection Error: " + webEx.Message);
            Console.WriteLine("Please check if your PC is connected to the internet.");
            Console.ResetColor();
        }
    }

    static string MatchJsonField(string json, string field)
    {
        string pattern = string.Format("\"{0}\"\\s*:\\s*\"([^\"]*)\"", field);
        var match = Regex.Match(json, pattern);
        return match.Success ? match.Groups[1].Value : "Unknown";
    }

    static void RunSpeedTest()
    {
        Console.WriteLine("Running Speed Test (this will take a few seconds)...");
        
        // 1. Download Speed Test (using a fast, open 5.8MB Google Android zip)
        string downloadUrl = "https://dl.google.com/android/repository/platform-tools-latest-windows.zip";
        double downloadSpeed = 0;
        double downloadTime = 0;
        double downloadMb = 0;

        try
        {
            Console.Write("Performing Download test... ");
            using (var client = new WebClient())
            {
                client.Headers.Add("user-agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                
                Stopwatch sw = Stopwatch.StartNew();
                byte[] data = client.DownloadData(downloadUrl);
                sw.Stop();

                downloadTime = sw.Elapsed.TotalSeconds;
                downloadMb = (data.Length * 8.0) / (1024.0 * 1024.0); // Size in megabits
                downloadSpeed = downloadMb / downloadTime;
                
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("DONE");
                Console.ResetColor();
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Failed (" + ex.Message + ")");
            Console.ResetColor();
        }

        // 2. Upload Speed Test (uploading a 1MB buffer to httpbin POST API)
        double uploadSpeed = 0;
        double uploadTime = 0;
        double uploadMb = 0;

        try
        {
            Console.Write("Performing Upload test...   ");
            using (var client = new WebClient())
            {
                client.Headers.Add("user-agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                
                byte[] uploadData = new byte[1 * 1024 * 1024]; // 1 Megabyte
                new Random().NextBytes(uploadData); // Fill with random data

                Stopwatch sw = Stopwatch.StartNew();
                byte[] response = client.UploadData("http://httpbin.org/post", "POST", uploadData);
                sw.Stop();

                uploadTime = sw.Elapsed.TotalSeconds;
                uploadMb = (uploadData.Length * 8.0) / (1024.0 * 1024.0); // Size in megabits
                uploadSpeed = uploadMb / uploadTime;

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("DONE");
                Console.ResetColor();
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Failed (" + ex.Message + ")");
            Console.ResetColor();
        }

        // Output results
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("Speed Test Results:");
        Console.WriteLine("-------------------");
        Console.ResetColor();

        if (downloadSpeed > 0)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(string.Format("Download Speed : {0:F2} Mbps ({1:F1} MB in {2:F2}s)", downloadSpeed, downloadMb / 8.0, downloadTime));
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Download Speed : FAILED (check connection)");
        }

        if (uploadSpeed > 0)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(string.Format("Upload Speed   : {0:F2} Mbps ({1:F1} MB in {2:F2}s)", uploadSpeed, uploadMb / 8.0, uploadTime));
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Upload Speed   : FAILED (check connection)");
        }
        Console.ResetColor();
    }

    static void RunPortScan(string target)
    {
        Console.WriteLine("Scanning common ports on target: " + target);
        int[] commonPorts = new int[] { 21, 22, 23, 25, 53, 80, 110, 135, 139, 143, 443, 445, 1433, 3306, 3389, 8080 };
        
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("{0,-10} | {1}", "Port", "Status");
        Console.WriteLine(new string('-', 30));
        Console.ResetColor();

        int finishedCount = 0;
        object lockObj = new object();

        foreach (int port in commonPorts)
        {
            int p = port;
            ThreadPool.QueueUserWorkItem(state =>
            {
                bool open = false;
                try
                {
                    using (var tcp = new TcpClient())
                    {
                        var result = tcp.BeginConnect(target, p, null, null);
                        var success = result.AsyncWaitHandle.WaitOne(1000);
                        if (success)
                        {
                            tcp.EndConnect(result);
                            open = true;
                        }
                    }
                }
                catch { }

                lock (lockObj)
                {
                    if (open)
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine(string.Format("{0,-10} | OPEN", p));
                        Console.ResetColor();
                    }
                    finishedCount++;
                }
            });
        }

        while (true)
        {
            lock (lockObj)
            {
                if (finishedCount == commonPorts.Length) break;
            }
            Thread.Sleep(50);
        }
        Console.WriteLine("Scan complete.");
    }

    static void PrintHelp()
    {
        Console.WriteLine("Usage: winnettool <command>");
        Console.WriteLine("Commands:");
        Console.WriteLine("  ip            Show public IP, geo-location, and ISP info");
        Console.WriteLine("  speed         Test internet download & upload speed (Mbps)");
        Console.WriteLine("  scan <ip>     Scan common open ports on target host");
        Console.WriteLine("  --info, -v    Show author information");
    }
}

    class TimeoutWebClient : WebClient
    {
        protected override WebRequest GetWebRequest(Uri address)
        {
            WebRequest wr = base.GetWebRequest(address);
            wr.Timeout = 5000; // 5 seconds timeout
            return wr;
        }
    }
}
