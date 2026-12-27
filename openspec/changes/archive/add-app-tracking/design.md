## Context

只跟踪用户指定的 EXE，避免误报。

## Goals / Non-Goals

按文件元数据及常用软件映射查询 WinGet，保存本地列表。不安装更新。

## Decisions

采用 WinGet 精确 ID 和严格数字版本比较，JSON 原子替换，避免额外数据库依赖。

## Risks / Trade-offs

软件源可能滞后，显示来源并允许重试。
