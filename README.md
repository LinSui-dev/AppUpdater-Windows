# AppUpdater · 软件更新管家

在 Windows 10 / 11 上，只检查你选中的软件。列表优先显示有更新的项目，点击「去更新」打开原应用，由你在应用内完成更新。

## 使用

1. 下载 [Windows x64 安装包](https://github.com/LinSui-dev/AppUpdater-Windows/releases/download/v0.2.0/AppUpdater-0.2.0-x64.msi)，安装后从开始菜单打开 AppUpdater。已含 .NET 运行时，安装包未签名。大多数软件需 WinGet，缺失时请安装 Windows 应用安装程序。
2. 点击「添加软件」选择主程序，或用「扫描文件夹」递归查找 EXE。扫描仅列出可访问的普通文件，略过重解析点。默认优先显示已知或与目录同名的程序。勾选「显示全部 EXE」或直接搜索可查看其他文件。仅勾选可信主程序，确认后逐项匹配。停止匹配会保留已成功添加的部分。
3. 启动或刷新时检查。点击「去更新」打开原软件，完成更新后再刷新。
4. 「开机自启动」在登录后静默启动并留在托盘。「后台挂起」控制关闭窗口后是否继续运行及每六小时检查。「自动通知」按软件和新版本去重。默认只开启通知，外观跟随系统。可从托盘菜单退出。

只比较可识别的正式版本。微信公开包可能先于客户端推送，因此仅展示版本差异，不计入可更新或发送通知。Steam 对比本地正式版清单和官方 CDN 构建号。QQ NT 自动修正旧版绑定。其他程序优先使用已知包标识，或按产品名精确匹配 WinGet。软件源可能滞后。

列表、路径、主题和通知记录保存在 `%LOCALAPPDATA%\AppUpdater\settings.json`。应用通过 WinGet 查询包 ID 或产品名。移除条目不会卸载原软件。

## 本地开发

在 Windows 上使用 .NET 10 SDK，从仓库根目录执行以下命令。

```powershell
dotnet run --project src
dotnet run --project tests
dotnet run --project tests -- --live
dotnet run --project smoke -c Release
dotnet publish src -c Release -o artifacts/AppUpdater
./installer/build.ps1
```

`tests` 默认离线运行，`--live` 验证五个 WinGet 包，--local 使用本机已添加的真实程序，--scan 后接扫描路径。`smoke` 使用示例数据在 artifacts 下生成窗口截图。发布时保留输出目录里的全部文件。

## 协作

日常开发使用 dev。main 仅在项目所有者明确决定发布重大更新时同步。使用 OpenSpec 管理变更，当前规范在 openspec/specs，已完成的提案与任务在 openspec/changes/archive。

代码按 [MIT](LICENSE) 授权。查看[0.2.0 工作报告](docs/v0.2.0.md)及[首版工作报告](docs/work-report.md)了解验证范围和已知问题。
