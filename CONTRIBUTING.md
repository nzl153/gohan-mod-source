# 参与开发 · Contributing

## 报告问题

请写明游戏分支、游戏版本、悟饭、BaseLib 和卡卡罗特的版本。补充单人或联机、悟饭所处阶段、成长路线和试炼档位。涉及读档时，请说明存档前最后一次操作。附日志前请去掉账号和本机路径。

## 修改代码与翻译

- 一次修改解决一个问题。涉及分支差异时，写明在哪个分支编译或实际运行过。
- 卡牌类名参与生成存档 ID。调整已有卡牌的效果时保留类名。
- 翻译位于 [Gohan/localization](Gohan/localization)，语言目录为 `zhs`、`eng`、`jpn`、`kor`、`rus` 和 `spa`（西班牙）。新增条目时同步六语。请保留变量名、格式标记和升级分支。
- 请勿提交游戏文件、DLL、PCK、美术、音频、个人存档或第三方依赖。

## English

Include the game branch, game and mod versions, single-player or multiplayer mode, Gohan’s age and route, and Piccolo’s Trial level. For save issues, describe the last action before saving. Remove account details and local paths from logs.

Keep changes focused. Preserve card class names because they determine save IDs. Keep keys consistent across all six locales and preserve variables, formatting and upgrade conditions. Use `spa` for Spanish (Spain). Describe what you built or tested. Leave assets, binaries, saves and third-party dependencies out of the repository.
