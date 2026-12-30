using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace xnpv1
{
    class Program
    {
        static bool isWinRE = false;
        static string targetWindowsDrive = null;

        static void Main()
        {
            Console.Title = "xnpv1 // UNIVERSAL RECOVERY TOOL";
            DetectEnvironment();

            while (true)
            {
                DrawBanner();
                Console.ForegroundColor = ConsoleColor.White;
                Console.WriteLine("  Выбери модуль:\n");

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("  [1] Диспетчер процессов (просмотр и снятие задач)");
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("  [2] Проверить общую автозагрузку (HKLM Run)");
                Console.ForegroundColor = ConsoleColor.Magenta;
                Console.WriteLine("  [3] Снять блокировку Диспетчера задач и Реестра");
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("  [4] Проверить целостность системных файлов (SFC)");

                if (!isWinRE)
                {
                    Console.ForegroundColor = ConsoleColor.Blue;
                    Console.WriteLine("  [5] Перезапустить Проводник (explorer.exe)");
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Blue;
                    Console.WriteLine("  [5] Повторно найти диск с целевой Windows");
                }

                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine("  [0] Выход\n");

                Console.ForegroundColor = ConsoleColor.White;
                Console.Write("  Ввод > ");
                string choice = Console.ReadLine();

                switch (choice)
                {
                    case "1": ProcessManager(); break;
                    case "2": CheckStartup(); break;
                    case "3": UnlockSystemTools(); break;
                    case "4": RunSfc(); break;
                    case "5":
                        if (!isWinRE) RestartExplorer();
                        else DetectEnvironment();
                        break;
                    case "0": return;
                }
            }
        }

        static void DetectEnvironment()
        {
            string sysRoot = Path.GetPathRoot(Environment.SystemDirectory);
            isWinRE = sysRoot.StartsWith("X", StringComparison.OrdinalIgnoreCase);

            if (isWinRE)
            {
                targetWindowsDrive = null;
                foreach (DriveInfo drive in DriveInfo.GetDrives())
                {
                    if (drive.IsReady && !drive.Name.StartsWith("X", StringComparison.OrdinalIgnoreCase))
                    {
                        string hivePath = Path.Combine(drive.Name, @"Windows\System32\config\SOFTWARE");
                        if (File.Exists(hivePath))
                        {
                            targetWindowsDrive = drive.Name;
                            break;
                        }
                    }
                }
            }
            else
            {
                targetWindowsDrive = sysRoot;
            }
        }

        static void DrawBanner()
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║          xnpv1 [UNIVERSAL] // LIVE & WinRE RECOVERY        ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════════╝");

            if (isWinRE)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.Write("  [РЕЖИМ: WinRE / WinPE] ");
                if (targetWindowsDrive != null)
                {
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine($"Целевая ОС: {targetWindowsDrive}\n");
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("Целевая ОС не найдена!\n");
                }
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"  [РЕЖИМ: Live Windows] Активный диск: {targetWindowsDrive}\n");
            }
        }

        static bool RunRegCommand(string args)
        {
            ProcessStartInfo psi = new ProcessStartInfo("reg.exe", args)
            {
                CreateNoWindow = true,
                UseShellExecute = false
            };
            using (Process p = Process.Start(psi))
            {
                p.WaitForExit();
                return p.ExitCode == 0;
            }
        }

        static void ProcessManager()
        {
            DrawBanner();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("  АКТИВНЫЕ ПРОЦЕССЫ:\n");

            foreach (Process p in Process.GetProcesses())
            {
                try
                {
                    if (!string.IsNullOrEmpty(p.MainWindowTitle) || p.WorkingSet64 > 30 * 1024 * 1024 || isWinRE)
                    {
                        Console.ForegroundColor = ConsoleColor.White;
                        Console.Write($"  PID: {p.Id,-6} ");
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.Write($"{p.ProcessName,-25} ");
                        Console.ForegroundColor = ConsoleColor.DarkGray;
                        Console.WriteLine($"{p.MainWindowTitle}");
                    }
                }
                catch { }
            }

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write("\n  Введи PID для завершения (или ENTER для возврата): ");
            string input = Console.ReadLine();

            if (int.TryParse(input, out int pid))
            {
                try
                {
                    Process target = Process.GetProcessById(pid);
                    target.Kill();
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"  [✔] Процесс {target.ProcessName} (PID {pid}) завершён!");
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"  [!] Ошибка: {ex.Message}");
                }
                Console.ReadKey(true);
            }
        }

        static void CheckStartup()
        {
            DrawBanner();
            if (isWinRE)
            {
                if (targetWindowsDrive == null) return;
                string hiveFile = Path.Combine(targetWindowsDrive, @"Windows\System32\config\SOFTWARE");
                if (RunRegCommand($"load HKLM\\OFFLINE_SOFT \"{hiveFile}\""))
                {
                    try
                    {
                        ReadRunKey(Registry.LocalMachine, @"OFFLINE_SOFT\Microsoft\Windows\CurrentVersion\Run");
                    }
                    finally
                    {
                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                        RunRegCommand("unload HKLM\\OFFLINE_SOFT");
                    }
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("  [!] Ошибка загрузки куста SOFTWARE.");
                }
            }
            else
            {
                ReadRunKey(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");
            }

            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("\n  Нажми любую клавишу для возврата...");
            Console.ReadKey(true);
        }

        static void ReadRunKey(RegistryKey root, string subKeyPath)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("  ЗАПИСИ В АВТОЗАГРУЗКЕ (HKLM\\...\\Run):\n");
            using (RegistryKey key = root.OpenSubKey(subKeyPath))
            {
                if (key != null)
                {
                    foreach (string val in key.GetValueNames())
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.Write($"  • {val}: ");
                        Console.ForegroundColor = ConsoleColor.White;
                        Console.WriteLine($"{key.GetValue(val)}");
                    }
                }
            }
        }

        static void UnlockSystemTools()
        {
            DrawBanner();
            if (isWinRE)
            {
                if (targetWindowsDrive == null) return;
                string hiveFile = Path.Combine(targetWindowsDrive, @"Windows\System32\config\SOFTWARE");
                if (RunRegCommand($"load HKLM\\OFFLINE_SOFT \"{hiveFile}\""))
                {
                    try
                    {
                        DeleteRestrictions(Registry.LocalMachine, @"OFFLINE_SOFT\Microsoft\Windows\CurrentVersion\Policies\System");
                    }
                    finally
                    {
                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                        RunRegCommand("unload HKLM\\OFFLINE_SOFT");
                    }
                }
            }
            else
            {
                DeleteRestrictions(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Policies\System");
                DeleteRestrictions(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System");
            }
            Console.ReadKey(true);
        }

