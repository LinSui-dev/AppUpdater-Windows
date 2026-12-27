## Context

批量发现本地应用。

## Goals / Non-Goals

递归检查所选目录的可访问 EXE，提供搜索和多选，用户确认前不写入列表。不自动升级第三方软件。

## Decisions

仅加入选中且能匹配的项目，跳过重复和失败项，并汇总结果。

## Risks / Trade-offs

验证范围为当前 Windows 设备，保留既有配置。