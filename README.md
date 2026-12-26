# AppUpdater · 软件更新管家

在 Windows 10 / 11 上，只检查你选中的软件。列表优先显示有更新的项目，点击「去更新」打开原应用，由你在应用内完成更新。

## 使用

1. 安装 .NET 10 桌面运行时和带 WinGet 的 Windows 应用安装程序。缺少 WinGet 时可使用界面底部的安装入口。
2. 运行 AppUpdater.exe，点击「添加软件」，选择已安装软件的主程序 EXE，核对名称和软件包 ID。请勿选择安装包或来源不明的程序。
3. 启动时自动检查，也可随时刷新。原软件更新完成后重新刷新。若没有内置更新入口，请自行通过厂商渠道更新。
4. 在设置中选择浅色、深色或跟随系统。默认开启通知，关闭自启和后台运行。仅启用自启会在登录时静默检查一次并退出。开启后台后，关闭窗口会留在托盘，每 6 小时检查一次，可从托盘菜单退出。

版本来自 WinGet 社区软件源，可能落后于厂商。微信、QQ、腾讯会议、网易云音乐、Steam、飞书有专用匹配规则，其他软件尝试精确匹配产品名。未匹配时拒绝添加。Steam 客户端与安装包可能使用不同版本体系。无法比较时请在原软件中确认。

列表、路径、主题和通知记录保存在 `%LOCALAPPDATA%\AppUpdater\settings.json`。应用通过 WinGet 查询包 ID 或产品名。移除条目不会卸载原软件。

## 本地开发

在 Windows 上使用 .NET 10 SDK，从仓库根目录执行以下命令。

```powershell
dotnet run --project src
dotnet run --project tests
dotnet run --project tests -- --live
dotnet run --project smoke -c Release
dotnet publish src -c Release -o artifacts/AppUpdater
```

`tests` 默认离线运行，`--live` 额外验证六款软件的在线查询。`smoke` 使用示例数据在 artifacts 下生成窗口截图。发布时保留输出目录里的全部文件。

## 协作

日常开发使用 dev。main 仅在项目所有者明确决定发布重大更新时同步。使用 OpenSpec 管理变更，当前规范在 openspec/specs，已完成的提案与任务在 openspec/changes/archive。

查看[首版工作报告](docs/work-report.md)了解验证范围和已知问题。
