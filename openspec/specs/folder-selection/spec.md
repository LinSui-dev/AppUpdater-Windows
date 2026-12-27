# folder-selection Specification

## Purpose
在 Windows 设备上为使用软件更新管家的用户提供可验证且不改变无关设置的工作流程。递归检查所选目录的可访问 EXE，提供搜索和多选，用户确认前不写入列表。

## Requirements

### Requirement: 批量发现本地应用
系统 SHALL 递归检查所选目录的可访问 EXE，提供搜索和多选，用户确认前不写入列表。

#### Scenario: 用户勾选候选并提交
- **WHEN** 用户勾选候选并提交
- **THEN** 仅加入选中且能匹配的项目，跳过重复和失败项，并汇总结果。
