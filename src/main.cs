using System;
using System.IO;

namespace CustomTools
{
    public class MainRouter
    {
        public static void Main(string[] args)
        {
            // 1. Determine executing filename
            string exeName = Path.GetFileNameWithoutExtension(Environment.GetCommandLineArgs()[0]).ToLower();
            
            string command = null;
            string[] subArgs = args;

            // Check if calling executable is the router itself
            if (exeName == "mywin" || exeName == "customtools" || exeName == "tools" || exeName == "cli")
            {
                if (args.Length == 0)
                {
                    ShowHelp();
                    return;
                }
                command = args[0].ToLower();
                
                // Shift arguments: remove the command name from subArgs
                subArgs = new string[args.Length - 1];
                Array.Copy(args, 1, subArgs, 0, subArgs.Length);
            }
            else
            {
                // Symlinked or renamed execution - the file name determines the tool to run
                command = exeName;
            }

            // Route to the appropriate tool based on command name (supporting short aliases)
            switch (command)
            {
                case "clear":
                    CustomTools.Tools.Clear.Program.Main(subArgs);
                    break;
                case "winadvancedinfo":
                case "advancedinfo":
                case "info":
                    CustomTools.Tools.AdvancedInfo.Program.Main(subArgs);
                    break;
                case "winclipfind":
                case "clipfind":
                    CustomTools.Tools.ClipFind.Program.Main(subArgs);
                    break;
                case "wincrypt":
                case "crypt":
                    CustomTools.Tools.Crypt.Program.Main(subArgs);
                    break;
                case "windns":
                case "dns":
                    CustomTools.Tools.Dns.Program.Main(subArgs);
                    break;
                case "windrop":
                case "drop":
                    CustomTools.Tools.Drop.Program.Main(subArgs);
                    break;
                case "winfetch":
                case "fetch":
                    CustomTools.Tools.Winfetch.Program.Main(subArgs);
                    break;
                case "winhash":
                case "hash":
                    CustomTools.Tools.Hash.Program.Main(subArgs);
                    break;
                case "winmonitor":
                case "monitor":
                    CustomTools.Tools.Monitor.Program.Main(subArgs);
                    break;
                case "winnettool":
                case "nettool":
                case "net":
                    CustomTools.Tools.NetTool.Program.Main(subArgs);
                    break;
                case "winnettoring":
                case "nettoring":
                case "sniff":
                    CustomTools.Tools.Nettoring.Program.Main(subArgs);
                    break;
                case "winpaste":
                case "paste":
                    CustomTools.Tools.Paste.Program.Main(subArgs);
                    break;
                case "winports":
                case "ports":
                case "port":
                    CustomTools.Tools.Ports.Program.Main(subArgs);
                    break;
                case "winpsx":
                case "psx":
                case "ps":
                    CustomTools.Tools.Psx.Program.Main(subArgs);
                    break;
                case "winpwd":
                case "pwd":
                    CustomTools.Tools.Pwd.Program.Main(subArgs);
                    break;
                case "wintouch":
                case "touch":
                    CustomTools.Tools.Touch.Program.Main(subArgs);
                    break;
                case "wintrash":
                case "trash":
                    CustomTools.Tools.Trash.Program.Main(subArgs);
                    break;
                case "winuptime":
                case "uptime":
                    CustomTools.Tools.Uptime.Program.Main(subArgs);
                    break;
                case "winwifi":
                case "wifi":
                    CustomTools.Tools.Wifi.Program.Main(subArgs);
                    break;
                case "help":
                case "--help":
                case "-h":
                    ShowHelp();
                    break;
                default:
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("Error: Unknown command: " + command);
                    Console.ResetColor();
                    Console.WriteLine("Type 'mywin help' to see all available commands.");
                    break;
            }
        }

        private static void ShowHelp()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("==================================================");
            Console.WriteLine("       MyWin Unified CLI Engine (v" + AboutInfo.CurrentVersion + "-beta)");
            Console.WriteLine("           Created by " + AboutInfo.AuthorPseudonym);
            Console.WriteLine("==================================================");
            Console.ResetColor();
            Console.WriteLine("Usage: mywin <command> [arguments]");
            Console.WriteLine("Alternatively, symlink/rename the binary as <command>.exe to run directly.");
            Console.WriteLine();
            Console.WriteLine("Available Utilities (and short aliases):");
            
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  System & Diagnostics:");
            Console.ResetColor();
            Console.WriteLine("    clear              Clears the console screen buffer");
            Console.WriteLine("    winfetch / fetch   Clean ASCII dashboard of system specifications");
            Console.WriteLine("    winmonitor / monitor Live CPU, RAM load, and memory processes");
            Console.WriteLine("    winuptime / uptime Displays system uptime and boot timestamp");
            Console.WriteLine("    winadvancedinfo / info In-depth hardware diagnostics");
            
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n  File Management:");
            Console.ResetColor();
            Console.WriteLine("    wintouch / touch   Create files/folders with customizable timestamps");
            Console.WriteLine("    wintrash / trash   Move files/folders safely to the Recycle Bin");
            Console.WriteLine("    winhash / hash     Fast checksum calculator & verifier (MD5, SHA)");
            
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n  Cryptography & Clipboard:");
            Console.ResetColor();
            Console.WriteLine("    wincrypt / crypt   AES-256 and custom Counter-mode XOR file locker");
            Console.WriteLine("    winpwd / pwd       Display and copy the current directory path");
            Console.WriteLine("    winpaste / paste   Output clipboard text directly to console");
            Console.WriteLine("    winclipfind / clipfind Search clipboard text using pattern or regex");
            
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n  Networking & Processes:");
            Console.ResetColor();
            Console.WriteLine("    winnettool / net   Query public GeoIP, run speedtest, or scan ports");
            Console.WriteLine("    winports / ports   List listening ports, active connections, & PIDs");
            Console.WriteLine("    windns / dns       Native UDP DNS resolver and speed benchmarking");
            Console.WriteLine("    winwifi / wifi     Retrieve saved WiFi passwords & generate connection QRs");
            Console.WriteLine("    windrop / drop     Share files over LAN with built-in HTTP server");
            Console.WriteLine("    winpsx / ps        Inspect process hierarchy tree & kill tree processes");
            Console.WriteLine();
            Console.WriteLine("Note: Run any utility with '--info', '-v', or '-i' to display details.");
        }
    }
}
