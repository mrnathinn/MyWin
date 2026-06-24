namespace CustomTools.Tools.Psx
{
using System;
using System.IO;
using System.Management;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

public class Program
{
    // Restart Manager P/Invoke Definitions for File Lock Finder
    [StructLayout(LayoutKind.Sequential)]
    public struct RM_UNIQUE_PROCESS
    {
        public int dwProcessId;
        public System.Runtime.InteropServices.ComTypes.FILETIME ProcessStartTime;
    }

    public enum RM_APP_TYPE
    {
        RmUnknownApp = 0,
        RmMainWindow = 1,
        RmOtherWindow = 2,
        RmService = 3,
        RmExplorer = 4,
        RmConsole = 5,
        RmCritical = 1000
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct RM_PROCESS_INFO
    {
        public RM_UNIQUE_PROCESS Process;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string strAppName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string strServiceShortName;
        public RM_APP_TYPE ApplicationType;
        public uint AppStatus;
        public uint dwTSSessionId;
        [MarshalAs(UnmanagedType.Bool)]
        public bool bAppGraceful;
    }

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    public static extern int RmStartSession(out uint pSessionHandle, uint dwSessionFlags, string strSessionKey);

    [DllImport("rstrtmgr.dll")]
    public static extern int RmEndSession(uint pSessionHandle);

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    public static extern int RmRegisterResources(uint pSessionHandle, uint nFiles, string[] rgsFileNames,
                                                 uint nApplications, RM_UNIQUE_PROCESS[] rgApplications,
                                                 uint nServices, string[] rgsServiceNames);

    [DllImport("rstrtmgr.dll")]
    public static extern int RmGetList(uint pSessionHandle, out uint pnProcInfoNeeded,
                                       ref uint pnProcInfo, [In, Out] RM_PROCESS_INFO[] rgAffectApps,
                                       ref uint lpdwRebootReasons);

    public static void Main(string[] args)
    {
        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("Advanced Process Explorer & Lock Finder");
            return;
        }

        if (args.Length == 0)
        {
            PrintHelp();
            return;
        }

        string cmd = args[0].ToLower();

        if (cmd == "tree")
        {
            ShowProcessTree();
        }
        else if (cmd == "find")
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: winpsx find <name_or_pid>");
                return;
            }
            FindProcess(args[1]);
        }
        else if (cmd == "lock")
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: winpsx lock <file_path>");
                return;
            }
            FindFileLocks(args[1]);
        }
        else if (cmd == "kill")
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: winpsx kill <pid>");
                return;
            }
            int pid;
            if (int.TryParse(args[1], out pid))
            {
                KillProcessTree(pid);
            }
            else
            {
                Console.WriteLine("Error: Invalid PID format.");
            }
        }
        else
        {
            PrintHelp();
        }
    }

    // 1. Show Process Tree
    static void ShowProcessTree()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("Generating Active Process Tree... (This may take a second)");
        Console.ResetColor();

        var processes = new Dictionary<int, string>();
        var childMap = new Dictionary<int, List<int>>();
        var rootList = new List<int>();

        try
        {
            // Query all processes via WMI to build the hierarchy
            using (var searcher = new ManagementObjectSearcher("Select ProcessId, ParentProcessId, Name from Win32_Process"))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    int pid = Convert.ToInt32(obj["ProcessId"]);
                    int ppid = Convert.ToInt32(obj["ParentProcessId"]);
                    string name = obj["Name"].ToString();

                    processes[pid] = name;

                    if (pid != ppid)
                    {
                        if (!childMap.ContainsKey(ppid))
                        {
                            childMap[ppid] = new List<int>();
                        }
                        childMap[ppid].Add(pid);
                    }
                }
            }

            // Identify root processes (processes whose parent ID is not in active process dict)
            foreach (var kvp in processes)
            {
                int pid = kvp.Key;
                // Find parent id by checking WMI parent chain
                bool hasParent = false;
                foreach (var parentKvp in childMap)
                {
                    if (parentKvp.Key != pid && parentKvp.Value.Contains(pid) && processes.ContainsKey(parentKvp.Key))
                    {
                        hasParent = true;
                        break;
                    }
                }

                if (!hasParent)
                {
                    rootList.Add(pid);
                }
            }

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine(string.Format("{0,-10} | {1}", "PID", "Process Tree"));
            Console.WriteLine(new string('-', 60));
            Console.ResetColor();

            // Recursively print tree
            for (int i = 0; i < rootList.Count; i++)
            {
                PrintNode(rootList[i], "", true, childMap, processes);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Failed to generate process tree: " + ex.Message);
        }
    }

    static void PrintNode(int pid, string indent, bool isLast, Dictionary<int, List<int>> childMap, Dictionary<int, string> processes)
    {
        if (!processes.ContainsKey(pid)) return;

        string procName = processes[pid];
        string marker = isLast ? "└── " : "├── ";

        Console.Write(string.Format("{0,-10} | ", pid));
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write(indent);
        Console.ForegroundColor = pid < 100 ? ConsoleColor.Red : ConsoleColor.White;
        Console.Write(marker);
        Console.ResetColor();
        Console.WriteLine(procName);

        if (childMap.ContainsKey(pid))
        {
            List<int> children = childMap[pid];
            string nextIndent = indent + (isLast ? "   " : "│  ");
            for (int i = 0; i < children.Count; i++)
            {
                PrintNode(children[i], nextIndent, i == children.Count - 1, childMap, processes);
            }
        }
    }

    // 2. Find Process
    static void FindProcess(string query)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(string.Format("Searching active processes for: '{0}'", query));
        Console.WriteLine(string.Format("{0,-10} | {1,-35} | {2}", "PID", "Process Name", "Memory Working Set (MB)"));
        Console.WriteLine(new string('-', 65));
        Console.ResetColor();

        int searchPid = -1;
        int.TryParse(query, out searchPid);

        Process[] processes = null;
        try
        {
            processes = Process.GetProcesses();
            int matches = 0;

            foreach (Process p in processes)
            {
                bool match = false;
                if (p.Id == searchPid) match = true;
                else if (p.ProcessName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) match = true;

                if (match)
                {
                    matches++;
                    double memMb = 0;
                    try { memMb = p.WorkingSet64 / (1024.0 * 1024.0); } catch { }
                    Console.WriteLine(string.Format("{0,-10} | {1,-35} | {2:F2} MB", p.Id, p.ProcessName + ".exe", memMb));
                }
            }
            Console.WriteLine(string.Format("\nTotal matches found: {0}", matches));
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
    }

    // 3. Find File Locks (Restart Manager)
    static void FindFileLocks(string path)
    {
        string fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath) && !Directory.Exists(fullPath))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: File or directory does not exist - " + fullPath);
            Console.ResetColor();
            return;
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("Checking file lock status for: " + fullPath);
        Console.ResetColor();

        uint sessionHandle;
        string sessionKey = Guid.NewGuid().ToString();
        int res = RmStartSession(out sessionHandle, 0, sessionKey);
        if (res != 0)
        {
            Console.WriteLine("Failed to initialize Restart Manager session.");
            return;
        }

        try
        {
            string[] resources = new string[] { fullPath };
            res = RmRegisterResources(sessionHandle, (uint)resources.Length, resources, 0, null, 0, null);
            if (res != 0)
            {
                Console.WriteLine("Failed to register resource for checking.");
                return;
            }

            uint procInfoNeeded = 0;
            uint procInfo = 0;
            uint rebootReasons = 0;

            // First call to determine size
            res = RmGetList(sessionHandle, out procInfoNeeded, ref procInfo, null, ref rebootReasons);
            if (res == 0xEA) // ERROR_MORE_DATA
            {
                RM_PROCESS_INFO[] affectedApps = new RM_PROCESS_INFO[procInfoNeeded];
                procInfo = procInfoNeeded;
                res = RmGetList(sessionHandle, out procInfoNeeded, ref procInfo, affectedApps, ref rebootReasons);
                if (res == 0)
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine(string.Format("\nFound {0} process(es) locking the resource:", procInfo));
                    Console.WriteLine(string.Format("{0,-10} | {1,-30} | {2}", "PID", "App Name", "App Type"));
                    Console.WriteLine(new string('-', 55));
                    Console.ResetColor();

                    for (int i = 0; i < procInfo; i++)
                    {
                        Console.WriteLine(string.Format("{0,-10} | {1,-30} | {2}", 
                            affectedApps[i].Process.dwProcessId, 
                            affectedApps[i].strAppName, 
                            affectedApps[i].ApplicationType));
                    }
                    return;
                }
            }

            if (res == 0 && procInfo == 0)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("\n[FREE] No active process is locking this file.");
                Console.ResetColor();
            }
            else
            {
                Console.WriteLine("Failed to retrieve locking processes list. Error: " + res);
            }
        }
        finally
        {
            RmEndSession(sessionHandle);
        }
    }

    // 4. Kill Process Tree
    static void KillProcessTree(int pid)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(string.Format("Initiating termination of PID {0} and all its children...", pid));
        Console.ResetColor();

        try
        {
            Process target = Process.GetProcessById(pid);
            KillChildProcesses(pid);
            target.Kill();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(string.Format("Successfully killed target PID {0} and its process tree.", pid));
            Console.ResetColor();
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(string.Format("Error killing process tree: {0}", ex.Message));
            Console.ResetColor();
        }
    }

    static void KillChildProcesses(int parentPid)
    {
        try
        {
            using (var searcher = new ManagementObjectSearcher("Select ProcessId from Win32_Process Where ParentProcessId=" + parentPid))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    int childPid = Convert.ToInt32(obj["ProcessId"]);
                    // Recursive kill
                    KillChildProcesses(childPid);
                    try
                    {
                        Process.GetProcessById(childPid).Kill();
                        Console.WriteLine(string.Format(" -> Killed child PID {0}", childPid));
                    }
                    catch { }
                }
            }
        }
        catch { }
    }

    static void PrintHelp()
    {
        Console.WriteLine("Usage: winpsx <command>");
        Console.WriteLine("Commands:");
        Console.WriteLine("  tree          Display all running processes in a hierarchical tree");
        Console.WriteLine("  find <q>      Search process by name or PID");
        Console.WriteLine("  lock <path>   Scan which processes are locking a file or directory");
        Console.WriteLine("  kill <pid>    Terminate a process and all its child processes recursively");
        Console.WriteLine("  --info, -v    Show version and author info");
    }
}

}
