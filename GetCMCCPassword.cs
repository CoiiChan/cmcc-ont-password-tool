using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Collections.Generic;

class GetCMCCPassword
{
    static string host = "192.168.1.1";
    static int port = 23;
    static string username = "user";

    [STAThread]
    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("========================================");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("  中国移动光猫密码提取工具 v1.2");
        Console.WriteLine("  适用: 九联 UNG133H/UNG853H/UNG153H 等光猫");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("========================================");
        Console.ResetColor();
        Console.WriteLine();

        Console.Write("请输入光猫 user 密码(背面标签上的): ");
        string password = ReadPassword();
        if (string.IsNullOrEmpty(password))
        {
            Console.WriteLine("密码不能为空, 按任意键退出...");
            Console.ReadKey();
            return;
        }

        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

        try
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("[*] 正在连接光猫 {0}:{1} ...", host, port);
            Console.ResetColor();

            TcpClient client = new TcpClient();
            client.ReceiveTimeout = 3000;
            client.SendTimeout = 5000;
            client.Connect(host, port);

            NetworkStream stream = client.GetStream();
            StreamReader reader = new StreamReader(stream, Encoding.ASCII);
            StreamWriter writer = new StreamWriter(stream, Encoding.ASCII);
            writer.AutoFlush = true;

            // 等待登录提示（吞掉 Telnet 协商字节和 login 提示）
            Thread.Sleep(800);
            ReadAll(reader, 2000);

            // 发送用户名
            writer.WriteLine(username);
            Thread.Sleep(600);
            ReadAll(reader, 2000);

            // 发送密码
            writer.WriteLine(password);
            Thread.Sleep(1000);
            ReadAll(reader, 2000);

            // 发送命令
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("[*] 正在提取配置文件...");
            Console.ResetColor();

            string cmd = "cat /config/workb/backup_lastgood.xml | grep -E 'aucTeleAccount|aucUsername|aucPassword'";
            writer.WriteLine(cmd);

            // 循环读取直到出现 "$" 提示符，收集中间所有行
            string allOutput = "";
            DateTime start = DateTime.Now;
            while ((DateTime.Now - start).TotalMilliseconds < 8000)
            {
                string chunk = ReadAll(reader, 2000);
                if (chunk.Length > 0)
                {
                    allOutput += chunk;
                    // 如果看到 $ 提示符且没有命令在中间，就算完成
                    if (allOutput.Contains("$") && allOutput.IndexOf("cat /") >= 0 == false)
                        break;
                }
                // 如果已经读到关键行，且最后有 $，退出
                if (allOutput.Contains("aucTeleAccount") && allOutput.EndsWith("$ "))
                    break;
                Thread.Sleep(500);
            }

            writer.WriteLine("exit");
            stream.Close();
            client.Close();

            // 提取关键行
            string[] allLines = allOutput.Split('\n');
            List<string> keyLines = new List<string>();
            foreach (string rawLine in allLines)
            {
                string t = rawLine.Trim();
                // 过滤：必须包含 Value Name 和关键字段，且不是命令回显
                if (t.Contains("Value Name=\"auc") && 
                    (t.Contains("aucTeleAccount") || t.Contains("aucUsername") || t.Contains("aucPassword")))
                {
                    keyLines.Add(t);
                }
            }

            // 显示
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("========================================");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  提取结果");
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("========================================");
            Console.ResetColor();

            if (keyLines.Count == 0)
            {
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[!] 未找到密码行，可能是命令执行失败或路径不对");
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine("--- 完整原始输出 ---");
                Console.WriteLine(allOutput);
                Console.ResetColor();
            }
            else
            {
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("--- 超级管理员(改桥接用) ---");
                Console.ResetColor();
                foreach (string line in keyLines)
                {
                    if (line.Contains("aucTeleAccount"))
                    {
                        string val = ExtractValue(line);
                        if (line.Contains("aucTeleAccountName"))
                            Console.WriteLine("  账号: {0}", val);
                        else if (line.Contains("aucTeleAccountPassword"))
                            Console.WriteLine("  密码: {0}", val);
                    }
                }

                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("--- 宽带 PPPoE 拨号 ---");
                Console.ResetColor();
                string pppoeUser = "", pppoePass = "";
                foreach (string line in keyLines)
                {
                    string val = ExtractValue(line);
                    if (val.Contains("@") && val.Length > 5)
                        pppoeUser = val;
                }
                foreach (string line in keyLines)
                {
                    if (line.Contains("aucPassword"))
                    {
                        string val = ExtractValue(line);
                        if (val.Length >= 3 && val != "cpeFpvc7DJ5" && val != pppoePass)
                            pppoePass = val;
                    }
                }
                Console.WriteLine("  账号: {0}", pppoeUser);
                Console.WriteLine("  密码: {0}", pppoePass);

                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine("--- 原始输出(供核对) ---");
                Console.ResetColor();
                foreach (string line in keyLines)
                    Console.WriteLine("  " + line);
            }

            // 保存（即使 keyLines 为空也保存原始输出供排查）
            string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string outFile = Path.Combine(desktop, "光猫密码_" + ts + ".txt");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("========================================");
            sb.AppendLine("中国移动光猫密码提取结果");
            sb.AppendLine("提取时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("========================================");
            sb.AppendLine();
            sb.AppendLine("【原始配置文件行】");
            if (keyLines.Count > 0)
                foreach (string line in keyLines) sb.AppendLine(line);
            else
                sb.Append(allOutput);
            File.WriteAllText(outFile, sb.ToString(), Encoding.UTF8);

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("结果已保存: " + outFile);
            Console.ResetColor();
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("[!] 错误: " + ex.Message);
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("[!] 请确认:");
            Console.WriteLine("    1. 网线已连接光猫 LAN 口");
            Console.WriteLine("    2. Telnet 已开启(http://192.168.1.1/webcmcc/telnet.html)");
            Console.ResetColor();
        }

        Console.WriteLine();
        Console.Write("按任意键退出...");
        Console.ReadKey();
    }

    static string ReadPassword()
    {
        string pwd = "";
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace && pwd.Length > 0)
                pwd = pwd.Substring(0, pwd.Length - 1);
            else if (key.Key != ConsoleKey.Backspace)
                pwd += key.KeyChar;
        }
        Console.WriteLine();
        return pwd;
    }

    // 读取当前所有可用数据
    static string ReadAll(StreamReader reader, int timeoutMs)
    {
        string result = "";
        DateTime start = DateTime.Now;
        while ((DateTime.Now - start).TotalMilliseconds < timeoutMs)
        {
            try
            {
                int ch = reader.Read();
                if (ch >= 0)
                    result += (char)ch;
                else
                    break;
            }
            catch
            {
                break;
            }
        }
        return result;
    }

    static string ExtractValue(string line)
    {
        int start = line.IndexOf("Value=\"");
        if (start < 0) return "";
        start += 7;
        int end = line.IndexOf("\"", start);
        if (end < 0) return "";
        return line.Substring(start, end - start);
    }
}