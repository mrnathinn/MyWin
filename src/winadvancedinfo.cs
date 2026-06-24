namespace CustomTools.Tools.AdvancedInfo
{
using System;
using System.Management;
using System.IO;

public class Program
{
    public static void Main(string[] args)
    {
        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("Advanced Hardware Diagnostics Suite");
            return;
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("==================================================================");
        Console.WriteLine("              Advanced Hardware Diagnostics Suite                 ");
        Console.WriteLine("                Created by mr.nath1nn (v" + AboutInfo.CurrentVersion + ")                    ");
        Console.WriteLine("==================================================================");
        Console.ResetColor();
        Console.WriteLine();

        // 1. CPU Info
        PrintSectionHeader("CPU (CENTRAL PROCESSOR)");
        try
        {
            var searcher = new ManagementObjectSearcher("Select * from Win32_Processor");
            foreach (ManagementObject obj in searcher.Get())
            {
                PrintRow("Model", obj["Name"]);
                PrintRow("Cores / Threads", string.Format("{0} Cores / {1} Threads", obj["NumberOfCores"], obj["NumberOfLogicalProcessors"]));
                PrintRow("Max Clock Speed", string.Format("{0} MHz", obj["MaxClockSpeed"]));
                PrintRow("L2 / L3 Cache", string.Format("{0} KB / {1} MB", obj["L2CacheSize"], Convert.ToDouble(obj["L3CacheSize"] ?? 0) / 1024.0));
            }
        }
        catch (Exception ex) { PrintError("CPU", ex.Message); }

        // 2. GPU Info (Multi-GPU Support)
        PrintSectionHeader("GPU (GRAPHICS PROCESSING UNIT)");
        try
        {
            var searcher = new ManagementObjectSearcher("Select * from Win32_VideoController");
            int gpuIndex = 1;
            foreach (ManagementObject obj in searcher.Get())
            {
                if (gpuIndex > 1) Console.WriteLine(new string('-', 50));
                
                double ramGb = Convert.ToDouble(obj["AdapterRAM"] ?? 0) / (1024.0 * 1024.0 * 1024.0);
                // Windows sometimes reports negative or huge RAM values for some GPUs due to 32-bit uint overflow.
                // Let's handle it gracefully: if negative, display in MB or format.
                string ramStr = ramGb > 0 ? string.Format("{0:F2} GB", ramGb) : "Dynamic / Shared";
                if (ramGb < 0)
                {
                    double ramMb = Convert.ToDouble(obj["AdapterRAM"] ?? 0) / (1024.0 * 1024.0);
                    ramStr = string.Format("{0:F0} MB", Math.Abs(ramMb));
                }

                PrintRow(string.Format("GPU [{0}] Name", gpuIndex), obj["Name"]);
                PrintRow("  Processor", obj["VideoProcessor"]);
                PrintRow("  Driver Version", obj["DriverVersion"]);
                PrintRow("  Dedicated RAM", ramStr);
                gpuIndex++;
            }
            if (gpuIndex == 1)
            {
                Console.WriteLine("No GPU controller identified.");
            }
        }
        catch (Exception ex) { PrintError("GPU", ex.Message); }

        // 3. Motherboard & BIOS Info
        PrintSectionHeader("SYSTEM MOTHERBOARD & BIOS");
        try
        {
            var searcherBb = new ManagementObjectSearcher("Select * from Win32_BaseBoard");
            foreach (ManagementObject obj in searcherBb.Get())
            {
                PrintRow("Motherboard", string.Format("{0} ({1})", obj["Product"], obj["Manufacturer"]));
                PrintRow("Serial Number", obj["SerialNumber"]);
            }

            var searcherBios = new ManagementObjectSearcher("Select * from Win32_BIOS");
            foreach (ManagementObject obj in searcherBios.Get())
            {
                PrintRow("BIOS Name", obj["Name"]);
                PrintRow("BIOS Version", obj["Version"]);
                string releaseDate = obj["ReleaseDate"] != null ? obj["ReleaseDate"].ToString() : "";
                if (releaseDate.Length >= 8)
                {
                    releaseDate = string.Format("{0}-{1}-{2}", releaseDate.Substring(0, 4), releaseDate.Substring(4, 2), releaseDate.Substring(6, 2));
                }
                PrintRow("BIOS Date", releaseDate);
            }
        }
        catch (Exception ex) { PrintError("Motherboard/BIOS", ex.Message); }

        // 4. Physical Memory Slots
        PrintSectionHeader("RAM PHYSICAL MEMORY SLOTS");
        try
        {
            var searcher = new ManagementObjectSearcher("Select * from Win32_PhysicalMemory");
            double totalRamGb = 0;
            int slotCount = 0;
            foreach (ManagementObject obj in searcher.Get())
            {
                double capGb = Convert.ToDouble(obj["Capacity"] ?? 0) / (1024.0 * 1024.0 * 1024.0);
                totalRamGb += capGb;
                slotCount++;

                PrintRow(string.Format("Slot {0} Locator", slotCount), obj["DeviceLocator"]);
                PrintRow("  Capacity", string.Format("{0:F1} GB", capGb));
                PrintRow("  Speed", string.Format("{0} MHz", obj["Speed"]));
                PrintRow("  Manufacturer", obj["Manufacturer"]);
            }
            Console.WriteLine(new string('-', 50));
            PrintRow("Total Memory Installed", string.Format("{0:F1} GB across {1} slot(s)", totalRamGb, slotCount));
        }
        catch (Exception ex) { PrintError("RAM Memory", ex.Message); }

        // 5. Disk Drives & S.M.A.R.T. Health
        PrintSectionHeader("DISK STORAGE & S.M.A.R.T. HEALTH");
        try
        {
            var searcher = new ManagementObjectSearcher("Select * from Win32_DiskDrive");
            int diskIdx = 1;
            foreach (ManagementObject obj in searcher.Get())
            {
                double sizeGb = Convert.ToDouble(obj["Size"] ?? 0) / (1024.0 * 1024.0 * 1024.0);
                string status = obj["Status"] != null ? obj["Status"].ToString() : "Unknown";

                PrintRow(string.Format("Disk [{0}] Model", diskIdx), obj["Model"]);
                PrintRow("  Capacity", string.Format("{0:F1} GB", sizeGb));
                PrintRow("  Interface", obj["InterfaceType"]);
                
                Console.Write("  S.M.A.R.T. Status  : ");
                string statusStr = status.Equals("OK", StringComparison.OrdinalIgnoreCase) ? "HEALTHY (OK)" : "WARNING (" + status + ")";
                Console.ForegroundColor = status.Equals("OK", StringComparison.OrdinalIgnoreCase) ? ConsoleColor.Green : ConsoleColor.Red;
                foreach (char c in statusStr)
                {
                    Console.Write(c);
                    System.Threading.Thread.Sleep(5);
                }
                Console.WriteLine();
                Console.ResetColor();
                diskIdx++;
            }
        }
        catch (Exception ex) { PrintError("Storage Drives", ex.Message); }

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("==================================================================");
        Console.ResetColor();
    }

    static void PrintSectionHeader(string title)
    {
        System.Threading.Thread.Sleep(100); // Gradual reveal transition delay
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(string.Format("\n[ {0} ]", title));
        Console.WriteLine(new string('=', title.Length + 4));
        Console.ResetColor();
    }

    static void PrintRow(string label, object value)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write(string.Format("{0,-25}: ", label));
        Console.ResetColor();
        string valStr = value != null ? value.ToString().Trim() : "N/A";
        foreach (char c in valStr)
        {
            Console.Write(c);
            System.Threading.Thread.Sleep(5); // Typewriter speed
        }
        Console.WriteLine();
    }

    static void PrintError(string section, string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(string.Format("Failed to retrieve {0} details: {1}", section, message));
        Console.ResetColor();
    }
}

}
