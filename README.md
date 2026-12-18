# NetFlip

NetFlip 是一款适用于 Windows 10 / 11 的轻量级网络接口管理工具。你可以在同一个窗口中查看网卡状态、IPv4 地址、链路速度和 MAC 地址，并单独启用或禁用选中的网卡。

> **远程操作前请确认连接使用的网卡。** 禁用该网卡会断开远程会话。关闭程序不会自动恢复接口状态。

## 下载与运行

从 [NetFlip v1.0.1](https://github.com/hor1zon777/NetFlip/releases/tag/v1.0.1) 选择一个版本下载即可。

| 直接下载 | 使用方式 |
| --- | --- |
| [便携版 · NetFlip.exe](https://github.com/hor1zon777/NetFlip/releases/download/v1.0.1/NetFlip.exe) | 双击运行，无需安装。可单独复制到其他电脑使用。 |
| [安装版 · NetFlip-Setup.exe](https://github.com/hor1zon777/NetFlip/releases/download/v1.0.1/NetFlip-Setup.exe) | 按向导安装后从开始菜单启动，也可选择创建桌面快捷方式。 |

运行需要 .NET Framework 4.8 和管理员权限。启动时，请在 Windows 用户账户控制窗口中确认授权。也可以[从源码构建](#从源码构建)。

## 切换网卡

1. 在「以太网」列表中选择网卡。如果找不到目标，切换到「全部」查看 Windows 可见的其他网络适配器。
2. 核对接口名称、设备描述和 MAC 地址。部分 VPN 和虚拟机网卡也会出现在「以太网」列表中。
3. 点击「禁用接口」，在弹窗中核对网卡名称和设备描述。点击「确认禁用」继续，或点击「取消」、按 **Esc** 返回。
4. 需要恢复时，选中同一张网卡，点击「启用接口」。

列表每 4 秒自动刷新一次。按 **F5** 或点击「刷新」可立即更新。点击「打开网络连接」可在 Windows 控制面板中查看网卡。

### 如何判断接口状态

| 显示状态 | 含义与处理 |
| --- | --- |
| 已连接 | 接口已建立链路。能否访问互联网还取决于网络配置。 |
| 已禁用 | Windows 已停用该接口。点击「启用接口」即可重新启用。 |
| 未连接 | 接口已经启用，链路尚未建立。有线网卡可先检查网线和交换机端口。 |
| 已启用 | Windows 已启用接口，程序尚未确认链路已连接。 |
| 设备不在位、状态未知 | 程序暂时无法切换该接口。检查设备连接后按 **F5** 刷新。 |

安装版默认安装到 Program Files 下的 `NetFlip` 目录，可从 Windows 设置的「应用」中卸载。安装和卸载都不会改变网卡的启用状态。若曾安装更名前的版本，请先卸载旧版，NetFlip 会使用独立的安装目录和卸载项。

## 从源码构建

在项目根目录打开 Windows PowerShell。构建脚本使用 .NET Framework 自带的 C# 编译器和 WPF 程序集。

```powershell
powershell.exe -NoProfile -File .\build.ps1
```

构建成功后，项目根目录会生成 `NetFlip.exe`。

### 运行测试

```powershell
powershell.exe -NoProfile -File .\build.ps1 -Test
```

测试会读取本机网卡信息，使用模拟设备验证启用、禁用、取消操作和列表重排后的选择行为。测试不会切换真实网卡。

测试输出位于 `artifacts\tmp`。其中的界面预览可能包含本机 IP 和 MAC 地址，请勿随程序分发。

### 制作安装包

先构建便携版，再使用 NSIS 3 编译 `installer.nsi`。如果已将 NSIS 添加到 `PATH`，可直接运行以下命令。

```powershell
makensis.exe .\installer.nsi
```

生成的 `NetFlip-Setup.exe` 位于项目根目录。
