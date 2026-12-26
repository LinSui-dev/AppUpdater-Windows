# track-apps Specification

## Purpose
将用户确认的可执行文件绑定到 WinGet 软件包，比较可识别的本机与软件源版本。

在 Windows 桌面环境下，仅针对用户授权添加的程序提供检查结果，保留用户对实际更新操作的决定权。

## Requirements

### Requirement: 只跟踪用户指定的 EXE，避免误报
系统 SHALL 支持按文件元数据及常用软件映射查询 WinGet，保存本地列表。

#### Scenario: 用户选择无法匹配的文件
- **WHEN** 用户选择无法匹配的文件
- **THEN** 拒绝添加。刷新已添加项目时，版本未知或查询失败须单独标明，只有线上版本更高才提示更新。
