# AppUpdater · 软件更新管家

在 Windows 10 / 11 上，只检查你选中的软件。列表优先显示有更新的项目，点击「去更新」打开原应用，由你在应用内完成更新。

## 使用

1. 下载 [0.2.0 Windows x64 安装包](https://github.com/LinSui-dev/AppUpdater-Windows/releases/download/v0.2.0/AppUpdater-0.2.0-x64.msi)，安装后从开始菜单打开 AppUpdater。已含 .NET 运行时，安装包未签名。大多数软件需 WinGet，缺失时请安装 Windows 应用安装程序。
2. 在 dev 版本中，点击「添加软件」选择主程序，或使用「扫描文件夹」。扫描会结合开始菜单、安装记录、软件包规则和文件属性筛选主程序，跳过无权访问的目录、重解析点和常见辅助程序。已添加项会标记。勾选后点击「开始匹配」，按名称、路径、软件包 ID 和版本核对结果，取消不需要的项目，再点击「确认添加」。停止或取消不会添加任何软件。无法匹配的项目不可选。若漏扫，请使用单文件入口。仅选择可信程序。
3. 启动或刷新时检查。点击「去更新」打开原软件，完成更新后再刷新。
4. 「开机自启动」在登录后静默启动并留在托盘。「后台挂起」控制关闭窗口后是否继续运行及每六小时检查。「自动通知」按软件和新版本去重。默认只开启通知，外观跟随系统。可从托盘菜单退出。

只比较可识别的正式版本。微信公开包可能先于客户端推送，因此仅展示版本差异，不计入可更新或发送通知。Steam 对比本地正式版清单和官方 CDN 构建号。QQ NT 自动修正旧版绑定。其他程序优先使用已知包标识，或按产品名精确匹配 WinGet。软件源可能滞后。

列表、路径、主题和通知记录保存在 `%LOCALAPPDATA%\AppUpdater\settings.json`。应用通过 WinGet 查询包 ID 或产品名。移除条目不会卸载原软件。

## dev 版 0.2.2

主窗口默认最大化，可通过标题栏还原。主列表和扫描列表的滚轮步长减半。应用图标由 `tools/draw-icon.ps1` 绘制并生成多尺寸 ICO。

WeGame 使用本机主程序的产品与厂商信息识别。在扫描或单文件添加后仍需确认。WinGet 尚无匹配包，官网公开的下载器版本与客户端版本不可比，所以只显示本机版本。点击「打开 WeGame」后在客户端检查更新，不发送自动更新提醒。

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
