# Adjustable GeoTuner（可调等级地质调谐仪）

![Cover](preview.png)

- **Steam 创意工坊**：https://steamcommunity.com/sharedfiles/filedetails/?id=3858594541
- **GitHub 源码仓库**：https://github.com/zheng-fc/ONI-AdjustableGeoTuner

> **Powered by AI / AI 开发制作声明**：本 Mod 的代码实现、功能说明及封面图片均由 AI（人工智能）辅助设计并生成，经由人类作者审核、编译与游戏内验证。如遇任何问题或有改进建议，欢迎留言反馈。

优化《缺氧》（Oxygen Not Included）原版**地质调谐仪（GeoTuner）**：允许在游戏内自定义单台地质调谐仪的**调谐等级（`1 ~ 5` 级，默认 `5` 级）**，使**一台地质调谐仪即可让目标喷孔直接达到满额 `5/5` 级调谐**，无需再为每个喷孔重复建造 5 台调谐仪，大幅节省实验室占地与复制人操作时间。

## 核心功能

### 1. 单台 1 ~ 5 级自由调节（游戏内实时生效）
- 选中地质调谐仪后，右侧面板新增原生 **「地质调谐等级」** 滑块与数字输入框（`1 ~ 5` 级，新建默认 `5` 级）。
- 单台设为 `N` 级时，对目标喷孔提供的**喷发产量加成**与**温度加成**完全等同于 `N` 台原版调谐仪叠加效果，复制人只需在**一台机器**上操作一次即可完成多级调谐。
- **实时热更新**：调谐生效期间随时拖动滑块均可立刻刷新喷孔加成、状态栏 `(X/5)` 计数与角标；调低等级时，机器内多余实验耗材会自动退回地面，绝不浪费。
- **防溢出智能限幅**：若同一喷孔已绑定其他调谐仪（例如已占 3 级），新指向该喷孔的调谐仪会自动限制到剩余上限（2 级），严格保持总调谐不超过 `5/5`。
- 支持**复制设置**与**旧存档无缝兼容**（旧存档中已有多台指向同一喷孔的原版调谐仪会自动保持 1 级，避免超限冲突）。

### 2. 模组配置菜单自定义消耗与平衡规则
进入主界面 **「模组」→ 本 Mod 右侧「选项」**，可自由配置：
- **新建调谐仪默认调谐等级**：`1 ~ 5` 级（默认 `5` 级，建好即满调谐）。
- **按调谐等级等比消耗耗材**（默认**开启**）：
  - 开启时：`N` 级消耗 `N` 倍实验耗材（与原版建造 `N` 台总耗材完全一致，仅省空间与重复建造；同时保留单级最小配送量，方便搬运力低的复制人分趟送达）。
  - 关闭时：无论几级只消耗 1 台份耗材。
- **按调谐等级等比消耗电力**（默认**开启**）：
  - 开启时：工作功率为 `120 W × 等级`（5 级为 `600 W`，与 5 台原版总耗电一致）。
  - 关闭时：固定为原版 `120 W`。

## 兼容性说明
- 兼容《缺氧》本体及所有 DLC（`supportedContent: ALL`）。
- 直接增强原版地质调谐仪，不新增建筑，已静态打包 `PLib`，无需前置 Mod，可随时加入或安全移出存档。

## 安装与编译
- **玩家安装**：将发行包解压至 `%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\local\AdjustableGeoTuner\`，重启游戏并在模组列表中启用即可。
- **开发者编译**：
  ```powershell
  dotnet build AdjustableGeoTuner.csproj -c Release
  ```

---

## English Summary

> **Powered by AI / Code by AI**: This mod's code, documentation, and cover artwork were developed and generated with AI assistance, and reviewed/verified by the author. Feedback and bug reports are always welcome.

**Adjustable GeoTuner** lets you configure the tuning level (`1–5`, default `5`) on each individual GeoTuner in-game so **a single GeoTuner can fully amplify a geyser to 5/5 max tuning** without building 5 copies.

- **In-Game Level Slider (1–5)**: Native side-screen slider with live hot-update, automatic overflow cap (`≤ 5/5` across multiple tuners), excess material refund on downgrade, Copy Settings, and seamless existing-save compatibility.
- **Balanced Mod Options**: Toggle whether material consumption (`N×`) and power draw (`120 W × N`) scale proportionally with the chosen tuning level (both ON by default for vanilla-balanced resource cost), plus default level for new buildings.
- **Standalone & Save-Safe**: Zero dependencies, modifies vanilla GeoTuner only.
