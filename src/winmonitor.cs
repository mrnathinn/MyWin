namespace CustomTools.Tools.Monitor
{
using System;
using System.Diagnostics;
using System.Threading;

public class Program
{
    public static void Main(string[] args)
    {
        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("Live System Resource Watcher");
            return;
        }

        try { Console.CursorVisible = false; } catch { }
        
        PerformanceCounter cpuCounter = null;
        try
        {
            cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            cpuCounter.NextValue();
        }
        catch { }

        try { Console.Clear(); } catch { }
        Console.WriteLine("Press Ctrl+C to exit monitor mode...");
        Thread.Sleep(500);

        while (true)
        {
            try
            {
                try { Console.SetCursorPosition(0, 0); } catch { }

                float cpuVal = 0;
                if (cpuCounter != null)
                {
                    try
                    {
                        cpuVal = cpuCounter.NextValue();
                    }
                    catch
                    {
                        cpuCounter = null;
                    }
                }

                if (cpuCounter == null)
                {
                    cpuVal = GetCpuLoadWmi();
                }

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

                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("==================================================");
                Console.WriteLine("          Live System Resource Watcher            ");
                Console.WriteLine("              Created by mr.nath1nn               ");
                Console.WriteLine("==================================================");
                Console.ResetColor();

                Console.Write(string.Format("CPU Load : [{0,-20}] {1:F1}%\n", GetProgressBar(cpuVal, 100), cpuVal));
                Console.Write(string.Format("RAM Load : [{0,-20}] {1:F1}/{2:F1} GB ({3:F0}%)\n", 
                    GetProgressBar(ramPercent, 100), usedRamGb, totalRamGb, ramPercent));

                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(string.Format("{0,-10} | {1,-30} | {2}", "PID", "Process Name", "Memory (MB)"));
                Console.WriteLine(new string('-', 55));
                Console.ResetColor();

                Process[] processes = null;
                try
                {
                    processes = Process.GetProcesses();
                    Array.Sort(processes, (p1, p2) => p2.WorkingSet64.CompareTo(p1.WorkingSet64));

                    int printed = 0;
                    for (int i = 0; i < processes.Length; i++)
                    {
                        Process p = processes[i];
                        try
                        {
                            if (printed < 10)
                            {
                                double memMb = p.WorkingSet64 / (1024.0 * 1024.0);
                                string procName = p.ProcessName;
                                if (procName.Length > 30) procName = procName.Substring(0, 27) + "...";
                                
                                Console.WriteLine(string.Format("{0,-10} | {1,-30} | {2:F1} MB", p.Id, procName, memMb));
                                printed++;
                            }
                        }
                        catch { }
                    }
                }
                finally
                {
                    if (processes != null)
                    {
                        foreach (Process p in processes)
                        {
                            try { p.Dispose(); } catch { }
                        }
                    }
                }

                Console.WriteLine(new string(' ', 60));
                Console.WriteLine(new string(' ', 60));
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
            }

            Thread.Sleep(1000);
        }
    }

    static string GetProgressBar(double val, double max)
    {
        int totalBlocks = 20;
        int filledBlocks = (int)Math.Round((val / max) * totalBlocks);
        if (filledBlocks < 0) filledBlocks = 0;
        if (filledBlocks > totalBlocks) filledBlocks = totalBlocks;
        return new string('#', filledBlocks);
    }

    static float GetCpuLoadWmi()
    {
        try
        {
            using (var searcher = new System.Management.ManagementObjectSearcher("select PercentProcessorTime from Win32_PerfFormattedData_PerfOS_Processor where Name='_Total'"))
            {
                foreach (var obj in searcher.Get())
                {
                    return Convert.ToSingle(obj["PercentProcessorTime"]);
                }
            }
        }
        catch { }
        return 0;
    }
}

}
