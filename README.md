# Probably-Stolen-gpu-lite
《深空当铺：可能是偷的》（Probably Stolen）的性能优化模组模组：目前存在的性能优化模组主要以优化物品或逻辑为主，而本模组在游戏“选项 → 显示”中提供三个互不影响的开关，分别用于关闭后处理（PostProcessLayer）、关闭描边系统（EPOOutline.Outliner）和关闭相机 HDR，以降低 GPU 渲染负担。三个开关默认关闭，状态通过 PlayerPrefs 持久化，全局生效，关闭后会恢复对象的原始状态。模组不使用 Harmony 或反射，仅调用游戏与引擎的公开 API。
