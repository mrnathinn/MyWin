using System;
using System.Windows.Forms;

namespace CustomTools.Tools.Paste
{
    public class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
            {
                AboutInfo.Print("Paste - Clipboard Output Tool");
                return;
            }

            try
            {
                if (Clipboard.ContainsText())
                {
                    Console.Write(Clipboard.GetText());
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.Error.WriteLine("Failed to read clipboard: " + ex.Message);
                Console.ResetColor();
            }
        }
    }
}
