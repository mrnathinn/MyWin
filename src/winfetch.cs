namespace CustomTools.Tools.Winfetch
{
using System;
using System.Diagnostics;
using System.Management;
using System.IO;

public class Program
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern ulong GetTickCount64();
    public static void Main(string[] args)
    {
        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("System specifications flat ASCII dashboard");
            return;
        }

        string osName = "Windows 10";
        string osBuild = "Unknown Build";
        string osVersion = "";
        try
        {
            using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
            {
                if (key != null)
                {
                    osName = key.GetValue("ProductName").ToString();
                    osBuild = key.GetValue("CurrentBuild").ToString();
                    osVersion = key.GetValue("DisplayVersion") != null ? key.GetValue("DisplayVersion").ToString() : "";
                }
            }
        }
        catch { }

        string osArchitecture = Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit";
        string userName = Environment.UserName;
        string hostName = Environment.MachineName;

        // Fetch CPU model
        string cpuName = "Unknown CPU";
        try
        {
            using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
            {
                if (key != null)
                {
                    cpuName = key.GetValue("ProcessorNameString").ToString().Trim();
                }
            }
        }
        catch { }

        // Fetch GPU Name
        string gpuName = "Unknown GPU";
        try
        {
            var winGpu = new ManagementObjectSearcher("Select * from Win32_VideoController");
            foreach (var obj in winGpu.Get())
            {
                if (obj["Name"] != null)
                {
                    gpuName = obj["Name"].ToString();
                    break;
                }
            }
        }
        catch { }

        // RAM Usage
        double totalRamGb = 0;
        double freeRamGb = 0;
        try
        {
            var computerInfo = new Microsoft.VisualBasic.Devices.ComputerInfo();
            totalRamGb = computerInfo.TotalPhysicalMemory / (1024.0 * 1024.0 * 1024.0);
            freeRamGb = computerInfo.AvailablePhysicalMemory / (1024.0 * 1024.0 * 1024.0);
        }
        catch { }

        double usedRamGb = totalRamGb - freeRamGb;
        double ramPercent = totalRamGb > 0 ? (usedRamGb / totalRamGb) * 100 : 0;

        // Disk Usage
        string diskInfo = "Unknown Disk";
        try
        {
            DriveInfo d = new DriveInfo("C");
            double totalGb = d.TotalSize / (1024.0 * 1024.0 * 1024.0);
            double freeGb = d.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
            double usedGb = totalGb - freeGb;
            diskInfo = string.Format("{0:F1} GB / {1:F1} GB ({2:F0}% used)", usedGb, totalGb, (usedGb / totalGb) * 100);
        }
        catch { }

        // Uptime calculation
        ulong tickCount = GetTickCount64();
        TimeSpan uptime = TimeSpan.FromMilliseconds(tickCount);
        string uptimeStr = string.Format("{0}d {1}h {2}m", uptime.Days, uptime.Hours, uptime.Minutes);

        // Windows Logo ASCII (Clean Block Style)
        string asciiArt = 
@"   #######  ########
   #######  ########
   #######  ########
   #######  ########
   
   #######  ########
   #######  ########
   #######  ########
   #######  ########";

        string[] artLines = asciiArt.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
        string[] infoLines = new string[] {
            string.Format("{0}@{1}", userName.ToLower(), hostName.ToLower()),
            new string('-', (userName + "@" + hostName).Length),
            string.Format("OS      : {0} {1} {2}", osName, osVersion, osArchitecture),
            string.Format("Build   : {0}", osBuild),
            string.Format("Uptime  : {0}", uptimeStr),
            string.Format("CPU     : {0}", cpuName),
            string.Format("GPU     : {0}", gpuName),
            string.Format("Memory  : {0:F1} GB / {1:F1} GB ({2:F0}%)", usedRamGb, totalRamGb, ramPercent),
            string.Format("Disk (C): {0}", diskInfo)
        };

        int maxLines = Math.Max(artLines.Length, infoLines.Length);

        Console.WriteLine();
        for (int i = 0; i < maxLines; i++)
        {
            string art = i < artLines.Length ? artLines[i] : "";
            string info = i < infoLines.Length ? infoLines[i] : "";

            // Pad the art to 23 characters to guarantee a clean, consistent gap before the text
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write(art.PadRight(23));
            
            if (i == 0)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                foreach (char c in info)
                {
                    Console.Write(c);
                    System.Threading.Thread.Sleep(8);
                }
                Console.WriteLine();
            }
            else
            {
                Console.ResetColor();
                foreach (char c in info)
                {
                    Console.Write(c);
                    System.Threading.Thread.Sleep(8);
                }
                Console.WriteLine();
            }
        }
        Console.ResetColor();
        Console.WriteLine();
    }
}

}
