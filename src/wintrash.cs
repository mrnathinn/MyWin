namespace CustomTools.Tools.Trash
{
using System;
using System.IO;
using Microsoft.VisualBasic.FileIO;

public class Program
{
    public static void Main(string[] args)
    {
        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("Trash - Safe Recycle Bin Deletion Tool");
            return;
        }

        if (args.Length == 0)
        {
            Console.WriteLine("Usage: wintrash <file_or_folder_1> <file_or_folder_2> ...");
            Console.WriteLine("Moves files or folders to the Windows Recycle Bin safely.");
            return;
        }

        foreach (string path in args)
        {
            try
            {
                if (File.Exists(path))
                {
                    FileInfo info = new FileInfo(path);
                    string fullPath = info.FullName;
                    
                    FileSystem.DeleteFile(fullPath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                    
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.Write("TRASHED  ");
                    Console.ResetColor();
                    Console.WriteLine(fullPath);
                }
                else if (Directory.Exists(path))
                {
                    DirectoryInfo info = new DirectoryInfo(path);
                    string fullPath = info.FullName;
                    
                    FileSystem.DeleteDirectory(fullPath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                    
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.Write("TRASHED  ");
                    Console.ResetColor();
                    Console.WriteLine(fullPath);
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.Write("NOT FOUND ");
                    Console.ResetColor();
                    Console.WriteLine(path);
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Error deleting '" + path + "': " + ex.Message);
                Console.ResetColor();
            }
        }
    }
}

}
