# support-wegame Specification

## Purpose
让 Windows 用户在使用软件更新管家时能清楚辨识应用并在桌面环境高效管理软件列表。核实 WeGame 主程序的产品名与厂商，提供本机版本和客户端检查入口。

## Requirements

### Requirement: 识别腾讯 WeGame
系统 SHALL 核实 WeGame 主程序的产品名与厂商，提供本机版本和客户端检查入口。

#### Scenario: WinGet 未收录 WeGame 且官方只公开下载器版本
- **WHEN** WinGet 未收录 WeGame 且官方只公开下载器版本
- **THEN** 仍需确认后添加，不推断远端版本，不发送虚假更新通知。
