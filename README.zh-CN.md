# LumaDock

在 Windows 上直接调节 Apple Studio Display 的硬件背光。支持简体中文和英文，可离线使用。

[下载 Windows x64 便携版](https://github.com/1492082549zzc-hub/LumaDock/releases/latest) · [English](README.md) · [反馈问题](https://github.com/1492082549zzc-hub/LumaDock/issues)

<p align="center"><img src="docs/zh.png" width="350" alt="亮度控制面板"><img src="docs/settings.png" width="350" alt="自动范围和预设设置"></p>

## 使用

1. 将一台 Studio Display 连接到 Windows 电脑。连接线需要同时传输 USB 数据，只有画面时可能无法调光。
2. 下载发行包，解压到固定文件夹，打开 `LumaDock.exe`。目前没有代码签名，可对照发布页的 SHA-256 校验值或自己编译。
3. 点击托盘图标展开面板。红色按钮退出，黄色收起到托盘，绿色切换紧凑视图。齿轮菜单可编辑预设、自动调光上下限、语言和登录启动选项。
4. 按需打开自动调光。拖动滑块、使用亮度快捷键或选择预设，会切回手动控制。建议同时只开一个自动调光工具。

| 快捷键 | 功能 |
|---|---|
| Ctrl + Alt + K | 显示或隐藏面板 |
| Ctrl + Alt + Page Up / Page Down | 增亮或降低 5 个百分点 |

若快捷键被其他应用占用，仍可使用托盘。断线时会定期重试，也可以右键托盘选择“重新连接”。

## 支持范围

- 已在 Windows 11 x64、USB 产品 ID 为 `1118` 的 Studio Display 上验证手动调光和传感器。程序也识别 `1114`，尚未实机验证。需要 .NET Framework 4.8。当前支持单台显示器，不支持 XDR 或多台同时控制。
- 只读取苹果显示器的环境光传感器。每两秒采样一次，平滑处理读数，过滤小于三个百分点的波动，再逐步调整。无有效读数时保持当前亮度。已模拟系统唤醒事件，尚未覆盖不同扩展坞的实际插拔测试。
- 设计、游戏和夜间是可修改的亮度预设，不会更换 ICC 配置、白点或显示器参考模式。文档截图使用演示数据。
- 偏好保存在 `HKCU\Software\LumaDock`。开启登录启动会在当前用户的 Run 注册表项下增加 LumaDock。卸载时先关闭登录启动，再退出程序并删除应用目录。程序不会联网或记录显示器序列号。

## 从源码构建

Windows x64 需要 .NET Framework 4.8、Windows SDK 10.x 和 PowerShell。在项目目录执行以下命令。

```powershell
.\build.ps1 -Test
.\build.ps1
.\bin\LumaDock.exe
```

基础测试无需显示器。硬件只读测试使用 `bin\Checks.exe --read`。运行 `bin\Checks.exe --roundtrip` 会短暂改变亮度两个百分点并尝试恢复原始值。请先关闭其他自动调光软件。

使用 MIT 许可证。感谢 [asdbctl](https://github.com/juliuszint/asdbctl) 项目提供 HID 协议参考，许可信息见 [THIRD-PARTY.txt](THIRD-PARTY.txt)。本项目由社区独立开发，与 Apple 无隶属关系。

