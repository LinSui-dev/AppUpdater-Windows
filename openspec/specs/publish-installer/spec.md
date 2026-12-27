# publish-installer Specification

## Purpose
在 Windows 设备上为使用软件更新管家的用户提供可验证且不改变无关设置的工作流程。使用 MIT 授权、构建自包含安装包并从 dev 提交发布。

## Requirements

### Requirement: 交付可独立安装的正式版本
系统 SHALL 使用 MIT 授权、构建自包含安装包并从 dev 提交发布。

#### Scenario: 用户安装应用
- **WHEN** 用户安装应用
- **THEN** 当前用户可启动和卸载程序，保留个人设置，main 保持不变。
