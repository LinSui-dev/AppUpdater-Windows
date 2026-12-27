# stable-versions Specification

## Purpose
在 Windows 设备上为使用软件更新管家的用户提供可验证且不改变无关设置的工作流程。QQ 使用数字文件版本并修正已保存的包标识，微信区分公开包和客户端推送，Steam 比较正式清单。

## Requirements

### Requirement: 按正式版口径核对客户端
系统 SHALL QQ 使用数字文件版本并修正已保存的包标识，微信区分公开包和客户端推送，Steam 比较正式清单。

#### Scenario: 历史 QQ 绑定错误或微信仅有更高公开包版本
- **WHEN** 历史 QQ 绑定错误或微信仅有更高公开包版本
- **THEN** 自动纠正 QQ NT 标识，微信按版本比较显示需要更新且不发送更新通知。
