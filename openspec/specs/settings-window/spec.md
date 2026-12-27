# settings-window Specification

## Purpose
允许用户在管理软件更新的同时查看当前列表，打开独立的设置窗口并配置开机自启动、后台挂起、自动通知及外观。

## Requirements

### Requirement: 独立设置窗口
系统 SHALL 在主窗口附近打开设置弹窗并即时应用更改。

#### Scenario: 用户点击设置
- **WHEN** 用户点击设置然后关闭窗口
- **THEN** 主列表和滚动位置保持不变，重复打开仍显示所选配置。
