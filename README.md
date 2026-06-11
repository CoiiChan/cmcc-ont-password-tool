# 中国移动光猫密码提取工具

一键获取中国移动九联（Unionman）系列光猫的超级管理员密码和宽带 PPPoE 拨号密码。

## 适用型号

- UNG133H
- UNG853H
- UNG153H
- 其他采用 Unionman 固件的中国移动光猫（理论兼容）

## 原理

中国移动光猫固件在 `/config/workb/backup_lastgood.xml` 中明文存储了最后一次正确的配置文件，包含：

- `aucTeleAccountName` / `aucTeleAccountPassword` — 超级管理员账号密码（用于改桥接）
- `aucUsername` / `aucPassword` — 宽带 PPPoE 拨号账号密码

本工具通过 Telnet 连接光猫，执行 `grep` 命令直接提取上述字段。

## 使用方法

### 前置步骤（仅需一次）

1. 电脑用网线连接光猫 LAN 口
2. 浏览器访问 `http://192.168.1.1`，用光猫背面的普通 `user` 账号登录
3. 访问 `http://192.168.1.1/webcmcc/telnet.html`，点击开启 Telnet

### Windows

下载 `光猫密码提取工具.exe`，双击运行，输入光猫 user 密码，回车。结果自动保存到桌面 txt 文件。

### Linux / macOS

```bash
chmod +x get_cmcc_password.py
./get_cmcc_password.py
```

## 编译 (Windows)

```bash
csc /target:exe /out:GetCMCCPassword.exe GetCMCCPassword.cs
```

Windows 自带 csc.exe（C# 编译器），无需安装任何工具。

## 安全声明

- 本工具仅通过 Telnet 读取配置文件中的密码字段，**不做任何修改操作**
- 不会删除、覆盖、修改光猫任何配置
- 获取的密码仅显示在本地终端并保存到本地文件，不会上传到任何服务器
- 请勿用于非法用途

## License

MIT
