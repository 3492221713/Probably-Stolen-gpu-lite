# GPU性能优化（yufilp.gpu_lite）

《深空当铺：可能是偷的》（Probably Stolen）的性能优化模组。目前存在的性能优化模组主要以优化物品或逻辑为主，而本模组专注于 GPU 渲染开销：在游戏“选项 → 显示”中提供三个互不影响的开关，分别用于关闭后处理（PostProcessLayer）、关闭描边系统（EPOOutline.Outliner）和关闭相机 HDR，以降低 GPU 渲染负担。

三个开关默认关闭，状态通过 `PlayerPrefs` 持久化，全局生效，关闭后会恢复对象的原始状态。模组不使用 Harmony 或反射，仅调用游戏与引擎的公开 API。

## 特性

- **关闭后处理**：禁用场景中所有 `PostProcessLayer` 组件，停止 Bloom、Vignette 等后处理。
- **关闭描边（Outliner）**：禁用场景中所有 `EPOOutline.Outliner` 组件，停止描边渲染。
- **关闭 HDR**：关闭场景中所有相机的 HDR 渲染。
- 三个开关相互独立，可以分别启用；每一项关闭时都会恢复该项进入前的原始启用状态。
- 无需额外配置文件或模组设置窗口，开关直接集成在游戏原生选项中。
- 不影响玩法、经济和存档数据。

## 开关说明

| 开关 | 作用方式 | 可能带来的画面变化 |
| --- | --- | --- |
| 关闭后处理 | 禁用所有 `PostProcessLayer` 组件 | 失去 Bloom 发光、Vignette 等后处理效果 |
| 关闭描边（Outliner） | 禁用所有 `EPOOutline.Outliner` 组件 | 交互对象的描边提示消失 |
| 关闭 HDR | 将场景中所有相机的 `allowHDR` 设为关闭 | HDR 亮度与色彩表现变化 |

## 安装

1. 关闭游戏。
2. 将整个 `yufilp.gpu_lite` 文件夹复制到游戏根目录的 `Mods` 文件夹下，确保目录结构为：

```text
<游戏目录>\Mods\yufilp.gpu_lite\manifest.xml
<游戏目录>\Mods\yufilp.gpu_lite\GpuLite.dll
```

或直接在steam创意工坊订阅本模组

3. 启动游戏，在主菜单的模组菜单中启用“GPU性能优化”，然后按提示重启游戏。

## 使用

- 打开 **选项 → 显示**。
- 根据需要打开 **关闭后处理**、**关闭描边（Outliner）** 或 **关闭HDR**。
- 点击“应用”后立即生效；关闭开关并再次应用即可恢复原版状态。
- 开关状态保存在本机 `PlayerPrefs` 中，重启游戏后仍然保留。
- 生效范围为全局：不区分店铺、博士、配给站或垃圾场，场景中的相机、PostProcessLayer 和 Outliner 都会按开关状态处理。
- 场景重新开始、读档、返回店铺或开门时会重新套用当前开关状态。

## 注意事项

- 本模组只禁用 `PostProcessLayer` 组件，不修改 `Post-Process-Volume` 资产本身。
- 关闭描边只会禁用 `Outliner` 组件，不会删除 `Outlinable` 目标或改变描边对象。
- 关闭 HDR 会影响当前场景中的所有相机，包括未激活的相机。
- 如果游戏在运行中动态创建了新的相机或相关组件，且当前没有触发任何场景事件，可能需要切换一次开关，或等待下一次场景事件后生效。
- 关闭后处理、描边或 HDR 会改变极少画面观感，这属于预期效果。

## 卸载

在主菜单禁用该模组，或删除 `Mods\yufilp.gpu_lite` 文件夹，然后重启游戏即可。开关状态会保留在 `PlayerPrefs` 中，但不会再被使用；重新安装后开关状态会继续保留。

## 文件结构

```text
yufilp.gpu_lite/
├── manifest.xml
├── GpuLite.dll
├── README.md
└── src/
    ├── ModEntry.cs
    └── AssemblyInfo.cs
```
