#!/usr/bin/env python3
"""
中国移动光猫密码提取工具 Linux 版
适用: 九联 UNG133H/UNG853H/UNG153H 等光猫
用法: python3 get_cmcc_password.py

依赖: Python 3 (系统自带)
"""

import socket
import time
import sys
import os

HOST = "192.168.1.1"
PORT = 23
USERNAME = "user"

def telnet_connect(host, port, username, password, timeout=8):
    sock = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    sock.settimeout(timeout)
    sock.connect((host, port))

    time.sleep(0.8)
    sock.recv(4096)

    sock.send((username + "\r\n").encode())
    time.sleep(0.5)
    sock.recv(4096)

    sock.send((password + "\r\n").encode())
    time.sleep(1)
    sock.recv(4096)

    return sock

def main():
    print()
    print("\033[36m========================================\033[0m")
    print("\033[33m  中国移动光猫密码提取工具 Linux 版\033[0m")
    print("\033[33m  适用: 九联 UNG133H/UNG853H/UNG153H 等光猫\033[0m")
    print("\033[36m========================================\033[0m")
    print()

    password = input("请输入光猫 user 密码(背面标签上的): ").strip()
    if not password:
        print("密码不能为空, 退出。")
        sys.exit(1)

    try:
        print()
        print(f"\033[32m[*] 正在连接光猫 {HOST}:{PORT} ...\033[0m")
        sock = telnet_connect(HOST, PORT, USERNAME, password)

        print("\033[32m[*] 正在提取配置文件...\033[0m")
        cmd = "cat /config/workb/backup_lastgood.xml | grep -E 'aucTeleAccount|aucUsername|aucPassword'\r\n"
        sock.send(cmd.encode())
        time.sleep(3)

        result = b""
        deadline = time.time() + 5
        while time.time() < deadline:
            try:
                data = sock.recv(4096)
                if data:
                    result += data
                else:
                    break
            except socket.timeout:
                break
            time.sleep(0.2)

        sock.close()

        output = result.decode("utf-8", errors="replace")
        lines = output.split("\n")
        key_lines = [l.strip() for l in lines
                     if 'Value Name="auc' in l
                     and any(k in l for k in ("aucTeleAccount", "aucUsername", "aucPassword"))]

        print()
        print("\033[36m========================================\033[0m")
        print("\033[33m  提取结果\033[0m")
        print("\033[36m========================================\033[0m")

        if not key_lines:
            print()
            print("\033[31m[!] 未找到密码行\033[0m")
            print("\033[90m--- 完整原始输出 ---\033[0m")
            print(output)
        else:
            print()
            print("\033[33m--- 超级管理员(改桥接用) ---\033[0m")
            for line in key_lines:
                if "aucTeleAccount" in line:
                    val = extract_value(line)
                    if "aucTeleAccountName" in line:
                        print(f"  账号: {val}")
                    else:
                        print(f"  密码: {val}")

            print()
            print("\033[33m--- 宽带 PPPoE 拨号 ---\033[0m")
            pppoe_user = ""
            pppoe_pass = ""
            for line in key_lines:
                val = extract_value(line)
                if "@" in val and "." in val:
                    pppoe_user = val
            for line in key_lines:
                if "aucPassword" in line:
                    val = extract_value(line)
                    if val and len(val) >= 3 and val != "cpeFpvc7DJ5":
                        pppoe_pass = val
            print(f"  账号: {pppoe_user}")
            print(f"  密码: {pppoe_pass}")

            print()
            print("\033[90m--- 原始输出(供核对) ---\033[0m")
            for line in key_lines:
                print(f"  {line}")

        # 保存结果
        ts = time.strftime("%Y%m%d_%H%M%S")
        out_file = os.path.expanduser(f"~/光猫密码_{ts}.txt")
        with open(out_file, "w", encoding="utf-8") as f:
            f.write("========================================\n")
            f.write("中国移动光猫密码提取结果\n")
            f.write(f"提取时间: {time.strftime('%Y-%m-%d %H:%M:%S')}\n")
            f.write("========================================\n\n")
            f.write("【原始配置文件行】\n")
            if key_lines:
                f.write("\n".join(key_lines))
            else:
                f.write(output)
            f.write("\n")

        print()
        print(f"\033[32m结果已保存: {out_file}\033[0m")

    except Exception as e:
        print()
        print(f"\033[31m[!] 错误: {e}\033[0m")
        print("\033[33m[!] 请确认：")
        print("    1. 网线已连接光猫 LAN 口")
        print("    2. Telnet 已开启\033[0m")
        sys.exit(1)

def extract_value(line):
    start = line.find('Value="')
    if start < 0:
        return ""
    start += 7
    end = line.find('"', start)
    if end < 0:
        return ""
    return line[start:end]

if __name__ == "__main__":
    main()
