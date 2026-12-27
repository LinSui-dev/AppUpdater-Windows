## Context

按正式版口径核对客户端。

## Goals / Non-Goals

QQ 使用数字文件版本并修正已保存的包标识，微信区分公开包和客户端推送，Steam 比较正式清单。不自动升级第三方软件。

## Decisions

自动纠正 QQ NT 标识，微信只显示待客户端确认且不发送更新通知。

## Risks / Trade-offs

验证范围为当前 Windows 设备，保留既有配置。