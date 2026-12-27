## Context

区分登录启动与后台挂起。

## Goals / Non-Goals

登录静默启动后保持运行，简化设置文案并高亮当前外观。不自动升级第三方软件。

## Decisions

检查后留在托盘，不启动周期计时器。关闭窗口时依据后台挂起选项决定是否退出。

## Risks / Trade-offs

验证范围为当前 Windows 设备，保留既有配置。