using System;
using System.IO;
using System.Windows.Forms;

namespace CustomTools.Tools.Pwd
{
    public class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
            {
                AboutInfo.Print("PWD - Print Working Directory Tool");
                return;
            }

            string currentPath = Directory.GetCurrentDirectory();
            Console.WriteLine(currentPath);

            if (args.Length > 0 && (args[0] == "-c" || args[0] == "--copy"))
            {
                try
                {
                    Clipboard.SetText(currentPath);
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("Path successfully copied to clipboard!");
                    Console.ResetColor();
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("Failed to copy to clipboard: " + ex.Message);
                    Console.ResetColor();
                }
            }
        }
    }
}
