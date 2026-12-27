# desktop-preferences Specification

## Purpose
在 Windows 设备上为使用软件更新管家的用户提供可验证且不改变无关设置的工作流程。登录静默启动后保持运行，简化设置文案并高亮当前外观。

## Requirements

### Requirement: 区分登录启动与后台挂起
系统 SHALL 登录静默启动后保持运行，简化设置文案并高亮当前外观。

#### Scenario: 仅开启自启并登录
- **WHEN** 仅开启自启并登录
- **THEN** 检查后留在托盘，不启动周期计时器。关闭窗口时依据后台挂起选项决定是否退出。
