using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Threading;

class Program
{
    static void Main(string[] args)
    {
        Console.Title = "Antigravity 汉化与免 TUN 代理一键更新工具";
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("==================================================");
        Console.WriteLine("    Antigravity 汉化与免 TUN 代理一键更新工具");
        Console.WriteLine("==================================================");
        Console.ResetColor();
        Console.WriteLine("  本工具将对您的 Antigravity 客户端应用中文汉化并部署代理。");
        Console.WriteLine("  过程包括：关闭进程 -> 备份 -> 注入汉化 -> 部署免TUN代理 -> 重启。");
        Console.WriteLine("--------------------------------------------------\n");

        string installDir = DetectInstallationDir();
        if (string.IsNullOrEmpty(installDir))
        {
            installDir = PromptForPath();
        }
        else
        {
            Console.WriteLine("已自动定位到 Antigravity 安装目录：\n  -> " + installDir + "\n");
            Console.Write("是否确定对该安装目录应用更新？(Y/N, 默认Y): ");
            string confirm = Console.ReadLine();
            if (confirm.Trim().ToLower() == "n")
            {
                Console.WriteLine("用户取消了操作。程序退出。");
                Console.WriteLine("\n按任意键退出...");
                Console.ReadKey();
                return;
            }
        }

        try
        {
            // 1. 关闭客户端及子进程
            KillProcesses();

            // 2. 备份原 app.asar
            string asarPath = Path.Combine(installDir, "resources", "app.asar");
            string backupAsarPath = Path.Combine(installDir, "resources", "app.asar.bak");
            
            Console.WriteLine("[2/5] 正在检查并备份原始 app.asar 文件...");
            if (!File.Exists(backupAsarPath))
            {
                if (File.Exists(asarPath))
                {
                    File.Copy(asarPath, backupAsarPath, true);
                    Console.WriteLine("  -> 成功创建干净备份：app.asar.bak");
                }
            }
            else
            {
                Console.WriteLine("  -> 检测到已存在干净备份，跳过备份步骤。");
            }

            // 3. 释放内嵌 of 汉化 app.asar
            Console.WriteLine("[3/5] 正在释放最新版汉化数据包...");
            ExtractResource("app_asar", asarPath);
            Console.WriteLine("  -> 汉化文件应用成功。");

            // 4. 释放代理文件
            Console.WriteLine("[4/5] 正在部署免 TUN 代理劫持工具...");
            string dllPath = Path.Combine(installDir, "version.dll");
            string configPath = Path.Combine(installDir, "config.json");
            ExtractResource("version_dll", dllPath);
            Console.WriteLine("  -> 代理 DLL 写入成功：version.dll");
            ExtractResource("config_json", configPath);
            Console.WriteLine("  -> 代理配置文件写入成功：config.json");

            // 清理缓存 app 目录
            string appDirPath = Path.Combine(installDir, "resources", "app");
            if (Directory.Exists(appDirPath))
            {
                try
                {
                    Directory.Delete(appDirPath, true);
                    Console.WriteLine("  -> 成功清理缓存应用目录。");
                }
                catch {}
            }

            // 5. 重新拉起客户端
            RestartClient(installDir);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\n==================================================");
            Console.WriteLine("      更新成功！汉化与免 TUN 代理均已完美部署。");
            Console.WriteLine("==================================================");
            Console.ResetColor();
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\n【错误】部署过程中遇到异常: " + ex.Message);
            Console.ResetColor();
            Console.WriteLine("请尝试以管理员身份运行此工具。");
        }

        Console.WriteLine("\n按任意键退出该程序...");
        Console.ReadKey();
    }

    static string DetectInstallationDir()
    {
        string localAppData = Environment.GetEnvironmentVariable("LOCALAPPDATA");
        string programFiles = Environment.GetEnvironmentVariable("PROGRAMFILES");
        
        string[] searchPaths = new string[] {
            string.IsNullOrEmpty(localAppData) ? "" : Path.Combine(localAppData, "Programs", "antigravity"),
            string.IsNullOrEmpty(programFiles) ? "" : Path.Combine(programFiles, "antigravity"),
            AppDomain.CurrentDomain.BaseDirectory
        };

        foreach (string p in searchPaths)
        {
            if (string.IsNullOrEmpty(p)) continue;
            string asarPath = Path.Combine(p, "resources", "app.asar");
            if (File.Exists(asarPath))
            {
                return p;
            }
        }
        return null;
    }

    static string PromptForPath()
    {
        Console.WriteLine("未能在默认系统路径中自动定位到 Antigravity 安装目录。");
        Console.WriteLine("请输入您的 Antigravity 安装路径（通常包含 Antigravity.exe）：");
        while (true)
        {
            Console.Write("> ");
            string inputPath = Console.ReadLine();
            if (string.IsNullOrEmpty(inputPath)) continue;
            inputPath = inputPath.Trim().Trim('"', '\'');
            
            string asarPath = Path.Combine(inputPath, "resources", "app.asar");
            if (File.Exists(asarPath))
            {
                return inputPath;
            }
            
            // 拖拽 resources 文件夹兼容
            if (Path.GetFileName(inputPath).ToLower() == "resources" && File.Exists(Path.Combine(inputPath, "app.asar")))
            {
                string parent = Path.GetDirectoryName(inputPath);
                if (File.Exists(Path.Combine(parent, "Antigravity.exe")))
                {
                    return parent;
                }
            }

            Console.WriteLine("【错误】未能在该目录下找到 resources/app.asar，请确保路径正确！");
        }
    }

    static void KillProcesses()
    {
        bool killed = false;
        string[] targets = new string[] { "Antigravity", "language_server" };
        foreach (string name in targets)
        {
            Process[] processes = Process.GetProcessesByName(name);
            if (processes.Length > 0)
            {
                if (!killed)
                {
                    Console.WriteLine("[1/5] 检测到客户端或其相关服务正在运行，正在强制关闭...");
                }
                foreach (Process p in processes)
                {
                    try
                    {
                        p.Kill();
                        killed = true;
                    }
                    catch {}
                }
            }
        }
        if (killed)
        {
            Thread.Sleep(2000); // 延迟2秒让系统完全释放锁定
        }
        else
        {
            Console.WriteLine("[1/5] 未检测到运行中的客户端进程，跳过关闭。");
        }
    }

    static void ExtractResource(string resourceName, string outputPath)
    {
        Assembly assembly = Assembly.GetExecutingAssembly();
        using (Stream resourceStream = assembly.GetManifestResourceStream(resourceName))
        {
            if (resourceStream == null)
            {
                throw new Exception("无法在程序包中找到资源: " + resourceName);
            }
            using (FileStream fileStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
            {
                resourceStream.CopyTo(fileStream);
            }
        }
    }

    static void RestartClient(string installDir)
    {
        string exePath = Path.Combine(installDir, "Antigravity.exe");
        if (File.Exists(exePath))
        {
            Console.WriteLine("[5/5] 正在重新拉起 Antigravity 客户端...");
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo(exePath);
                startInfo.UseShellExecute = true;
                Process.Start(startInfo);
                Console.WriteLine("  -> 客户端已重新打开。");
            }
            catch (Exception ex)
            {
                Console.WriteLine("  -> 拉起客户端失败: " + ex.Message + "，请稍后手动启动。");
            }
        }
        else
        {
            Console.WriteLine("[5/5] 未能在安装目录中找到 Antigravity.exe，请稍后手动启动。");
        }
    }
}
