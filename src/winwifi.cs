using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Net;

namespace CustomTools.Tools.Wifi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            try
            {
                ServicePointManager.Expect100Continue = true;
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
            }
            catch { }
            if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
            {
                AboutInfo.Print("WiFi Password Revealer Tool");
                return;
            }

            if (args.Length > 0 && (args[0] == "-h" || args[0] == "--help"))
            {
                PrintHelp();
                return;
            }

            bool showQrHelp = false;
            string targetSsid = null;
            if (args.Length > 1 && (args[0] == "-qr" || args[0] == "--qr"))
            {
                showQrHelp = true;
                targetSsid = args[1];
            }

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("==================================================");
            Console.WriteLine("           WiFi Password Revealer Tool            ");
            Console.WriteLine("              Created by mr.nath1nn               ");
            Console.WriteLine("==================================================");
            Console.ResetColor();

            try
            {
                List<string> profiles = GetWifiProfiles();
                if (profiles.Count == 0)
                {
                    Console.WriteLine("No saved WiFi profiles found.");
                    return;
                }

                if (showQrHelp && targetSsid != null)
                {
                    ShowQrInfo(targetSsid);
                    return;
                }

                Console.WriteLine(string.Format("{0,-30} | {1}", "WiFi Network (SSID)", "Password / Security Key"));
                Console.WriteLine(new string('-', 60));

                foreach (string profile in profiles)
                {
                    string password = GetWifiPassword(profile);
                    Console.WriteLine(string.Format("{0,-30} | {1}", profile, password));
                }
                
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine("Tip: Run 'wifi -qr <SSID>' to generate connection info for your phone.");
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Error: " + ex.Message);
                Console.ResetColor();
            }
        }

        static List<string> GetWifiProfiles()
        {
            List<string> list = new List<string>();
            ProcessStartInfo psi = new ProcessStartInfo("netsh", "wlan show profiles")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (Process p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd();
                string[] lines = output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    string lowerLine = line.ToLower();
                    if (lowerLine.Contains("profile") || lowerLine.Contains("profil") || lowerLine.Contains("профил") || lowerLine.Contains("perfil"))
                    {
                        int colonIdx = line.IndexOf(':');
                        if (colonIdx != -1)
                        {
                            string ssid = line.Substring(colonIdx + 1).Trim();
                            if (!string.IsNullOrEmpty(ssid))
                            {
                                list.Add(ssid);
                            }
                        }
                    }
                }
            }
            return list;
        }

        static string GetWifiPassword(string ssid)
        {
            ProcessStartInfo psi = new ProcessStartInfo("netsh", string.Format("wlan show profile name=\"{0}\" key=clear", ssid))
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (Process p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd();
                string[] lines = output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    string lowerLine = line.ToLower();
                    if (lowerLine.Contains("key content") || 
                        lowerLine.Contains("konten kunci") || 
                        lowerLine.Contains("schluesselinhalt") || 
                        lowerLine.Contains("schlüsselinhalt") || 
                        lowerLine.Contains("содержимое ключа") || 
                        lowerLine.Contains("contenido de la clave") || 
                        lowerLine.Contains("contenu de la clé") ||
                        lowerLine.Contains("conteúdo da chave") ||
                        lowerLine.Contains("contenuto chiave"))
                    {
                        int colonIdx = line.IndexOf(':');
                        if (colonIdx != -1)
                        {
                            return line.Substring(colonIdx + 1).Trim();
                        }
                    }
                }
            }
            return "[Open Network / Password Not Found]";
        }

        static void ShowQrInfo(string ssid)
        {
            string password = GetWifiPassword(ssid);
            string qrPayload;
            if (password == "[Open Network / Password Not Found]" || string.IsNullOrEmpty(password))
            {
                password = "";
                qrPayload = string.Format("WIFI:S:{0};T:nopass;;", ssid);
            }
            else
            {
                qrPayload = string.Format("WIFI:S:{0};T:WPA;P:{1};;", ssid, password);
            }
            Console.WriteLine();
            Console.WriteLine("WiFi Target: " + ssid);
            Console.WriteLine("Key Content: " + (string.IsNullOrEmpty(password) ? "[None]" : password));
            Console.WriteLine();
            Console.WriteLine("WiFi connection string payload:");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine(qrPayload);
            Console.ResetColor();
            Console.WriteLine();

            Console.WriteLine("Generating QR Code in console...");
            try
            {
                using (var client = new System.Net.WebClient())
                {
                    client.Headers.Add("user-agent", "curl");
                    string qrText = client.DownloadString("https://qrenco.de/" + Uri.EscapeDataString(qrPayload));
                    Console.WriteLine(qrText);
                }
            }
            catch
            {
                Console.WriteLine("[Offline / Error rendering console QR Code]");
                Console.WriteLine("You can generate the QR code using this link:");
                Console.WriteLine(string.Format("https://api.qrserver.com/v1/create-qr-code/?size=300x300&data={0}", Uri.EscapeDataString(qrPayload)));
            }
            Console.WriteLine();
        }



        static void PrintHelp()
        {
            Console.WriteLine("Usage: winwifi [options]");
            Console.WriteLine("Options:");
            Console.WriteLine("  -h, --help        Show this help screen");
            Console.WriteLine("  --info, -v        Show author and version information");
            Console.WriteLine("  -qr <SSID>        Show QR connection payload and link for a saved network");
        }
    }
}
