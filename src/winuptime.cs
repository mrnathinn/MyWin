namespace CustomTools.Tools.Uptime
{
using System;

public class Program
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern ulong GetTickCount64();
    public static void Main(string[] args)
    {
        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("Uptime - System Boot Duration Tracker");
            return;
        }

        ulong tickCount = GetTickCount64();
        TimeSpan uptime = TimeSpan.FromMilliseconds(tickCount);
        DateTime bootTime = DateTime.Now.AddMilliseconds(-(double)tickCount);
        DateTime currentTime = DateTime.Now;
        string userName = Environment.UserName;

        Console.WriteLine();

        // Print Uptime
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write("{0,-15}: ", "Uptime");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(string.Format("{0} days, {1} hours, {2} minutes, {3} seconds", 
            uptime.Days, uptime.Hours, uptime.Minutes, uptime.Seconds));

        // Print Boot Time
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write("{0,-15}: ", "Boot Time");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(bootTime.ToString("yyyy-MM-dd HH:mm:ss"));

        // Print Current Time
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write("{0,-15}: ", "Current Time");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(currentTime.ToString("yyyy-MM-dd HH:mm:ss"));

        // Print Active User
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write("{0,-15}: ", "Active User");
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine(userName);

        Console.ResetColor();
        Console.WriteLine();
    }
}

}
