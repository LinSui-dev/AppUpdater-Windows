## Context

集中查看更新并减少重复通知。

## Goals / Non-Goals

应用商店式列表、主题、托盘及自启设置。不安装更新。

## Decisions

采用 WPF 动态颜色资源和用户级 Run 注册表项，后台计时与自启独立，默认仅开启通知。

## Risks / Trade-offs

系统可能屏蔽通知，保留列表状态。
