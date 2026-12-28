# NG3RE Boss HP Manager

**[中文](#中文) · [English](#english)**

## 中文

为 Steam《忍者龙剑传 3：刀锋边缘》（大师合集）调整 Boss 血量。可单独设置 33 组参数，包含变体和独立部位。应用后直接从 Steam 启动游戏，工具无需常驻。

### 下载安装

1. 从仓库右侧的 **Releases** 打开 **v1.1-beta**，在 Assets 中下载 **NG3RE-1.1-beta.zip**。GitHub 自动生成的 Source code 压缩包仅包含源码。
2. 退出游戏和其他修改工具，备份存档及已有 Mod。游戏盘建议预留至少 3 GB 空间。
3. 解压后运行 **NG3RE-Manager.exe**。程序未签名，需 Windows x64 和 .NET Framework 4.8。如果没有自动定位游戏，请手动选择游戏 EXE。
4. 查看“冲突”页，选择预设或拖动滑块，在“待应用”页确认后应用。退出游戏后可点“还原血量”。请保留工具创建的备份和状态文件。

### 可调范围与限制

- 大部分组可设为原版的 25%–200%，每档 5%。特殊坦克上限为 100%。
- 半血和双倍预设调整前 24 组，并将另外 9 组重置为原版。单独设置 Doku 为 25% 会保留其他待应用值。
- 工具会跳过检测到冲突的整组参数。目标为 Steam 构建 6998163 兼容的封包布局，其他 Mod 的运行时覆盖可能无法检测。
- **Beta** 版尚未逐场验证所有倍率。发生过场异常、阶段跳过或部位无法破坏时，请先将对应组调回 100%。

详见 [使用与还原说明](GUIDE.txt) 和 [原版血量表](BossHP.csv)。

## English

Adjust boss HP in the Steam Master Collection version of **Ninja Gaiden 3: Razor’s Edge**. The manager edits the game archive locally. No background process is required while playing.

### Getting started

1. Open **Releases → v1.1-beta → Assets** and download **NG3RE-1.1-beta.zip**. The automatic source archives do not include the executable.
2. Close the game and other patchers. Back up saves and mods and allow at least one archive’s worth of free space on the game drive (3 GB recommended).
3. Extract the ZIP, run **NG3RE-Manager.exe** and select English. The app is unsigned and requires Windows x64 and .NET Framework 4.8. Select the game executable if prompted.
4. Review **Conflicts**, choose a preset or adjust individual sliders, check **Pending** and apply. Launch through Steam. To revert, close the game and use **Undo HP**. Keep the backup and state files.

### Scope and limitations

- 33 HP groups include variants and individual parts. Most range from 25% to 200% in 5% steps. Special tanks are capped at 100%.
- Half HP and Double HP affect 24 groups and reset the other 9 to stock. Doku 25% leaves other pending changes alone.
- Conflicting groups are skipped. The tool targets archives compatible with Steam build 6998163. Runtime overrides may go undetected.
- This beta has not been tested at every multiplier in every fight. If phases, part breaks or cutscenes behave unexpectedly, reset the affected group to 100%.

See the [guide](GUIDE.txt), [stock HP table](BossHP.csv) and [build and test instructions](src/BUILD.txt). No game archives are included.

### Feedback

Please open an issue with the game build, installed mods and their order, the affected fight, HP settings and the exact error. Remove private paths from screenshots. Please do not upload game data.

**WildTea** (Bilibili) · Developed with OpenAI Codex, including code generation and debugging.
