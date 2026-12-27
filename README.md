<img src="src/Assets/AppUpdater.png" width="72" alt="AppUpdater">

# AppUpdater · 软件更新管家

为 Windows 10 和 11 设计的桌面更新管家。自己选择要跟踪的软件，在一个列表中对比本机版本和目标版本。点击「去更新」打开原应用，由你完成升级。

**[下载 v1.0.0 安装包（Windows x64）](https://github.com/LinSui-dev/AppUpdater-Windows/releases/download/v1.0.0/AppUpdater-1.0.0-x64.msi)** · [发行说明与校验值](https://github.com/LinSui-dev/AppUpdater-Windows/releases/tag/v1.0.0)

安装包包含 .NET 运行时，按当前用户安装，未进行代码签名。大多数软件通过 WinGet 查询公开版本。如果程序提示缺少 WinGet，请安装或更新微软的[应用安装程序](https://apps.microsoft.com/detail/9nblggh4nns1)。

## 开始使用

1. **添加软件**。从开始菜单打开 AppUpdater。点击「添加软件」选择可信的主程序 EXE，也可以「扫描文件夹」，勾选需要管理的软件后点击「开始匹配」。
2. **核对结果**。检查名称、路径、软件包标识和版本，再点击「确认添加」。重复或无法匹配的项目不能添加。扫描会过滤常见辅助程序，漏扫时可手动选择主程序。
3. **检查更新**。启动时自动检查，也可以随时点击「刷新」。需要更新的应用排在前面。打开原应用完成升级后，再刷新列表。
4. **管理列表**。点击「移除」只停止跟踪，保留原软件及其数据。

## 如何判断是否需要更新

优先使用本机已下载且通过产品、厂商和版本检查的更高版本更新包。没有合适的本机更新包时，使用公开正式版本。目标版本高于本机时显示「需要更新」，否则显示「无需更新」。无法比较时显示「—」，查询失败时显示「检测失败」。

| 软件 | 检查方式 |
| --- | --- |
| 夸克、Google Chrome | 检查本机待替换程序及相应版本目录 |
| Visual Studio Code 用户版、网易云音乐 | 核对本机安装包与下载记录 |
| Steam | 对比本机和官方正式版客户端清单的构建号 |
| WeGame | 显示本机版本，点击「打开 WeGame」在客户端内检查 |
| 其他已匹配软件 | 按软件包 ID 或产品名称查询 WinGet |

本机缓存超过 30 天会被忽略。AppUpdater 不执行缓存里的安装包。公开版本可能早于分批推送，也可能落后于厂商发布进度，实际可升级版本以原应用为准。

## 设置与通知

点击「设置」打开独立窗口，修改即时生效。

| 设置 | 默认值 | 开启后的行为 |
| --- | --- | --- |
| 开机自启动 | 关闭 | 登录 Windows 后静默启动，完成检查并留在托盘 |
| 后台挂起 | 关闭 | 关闭窗口后继续运行，每 6 小时检查一次 |
| 自动通知 | 开启 | 仅在本机发现符合条件的更高版本更新包时提醒，同一软件的同一版本只提醒一次 |

外观可选跟随系统、浅色或深色。需要完全退出时，使用托盘菜单中的「退出」。

## 本地数据

管理列表、程序路径、外观偏好与通知记录保存在 `%LOCALAPPDATA%\AppUpdater\settings.json`。扫描在本机进行，匹配和查询公开版本时会通过 WinGet 查询软件包 ID 或产品名。卸载管家后保留配置。

## 从源码构建

在 Windows 上安装 .NET 10 SDK，在仓库根目录使用 PowerShell 运行以下命令。

```powershell
dotnet run --project src
dotnet run --project tests -c Release
dotnet run --project smoke -c Release
./installer/build.ps1
```

- `tests` 默认运行离线测试。追加 `-- --live` 验证 WinGet 查询，追加 `-- --local` 检查已管理的软件。
- `smoke` 检查窗口、设置弹窗和滚动行为，截图保存在 `artifacts`。
- 打包脚本按需安装项目本地的 WiX 5.0.2，生成 `artifacts/bundle/AppUpdater.exe` 和 `artifacts/AppUpdater-1.0.0-x64.msi`。

## 开发与许可

日常开发使用 `dev`，重大版本由项目所有者决定何时同步至 `main`。变更使用 OpenSpec 管理，可查阅[功能规范](openspec/specs)和[变更归档](openspec/changes/archive)。

项目采用 [MIT 许可证](LICENSE)。
