# VisionFlow

**基于 C# + HALCON 的流程树视觉引擎** —— 把一套检测方案描述成一棵可编辑的流程树：拖入算子、连上变量、点运行。

[![.NET](https://img.shields.io/badge/.NET_Framework-4.8-512BD4)](#环境与运行)
[![HALCON](https://img.shields.io/badge/HALCON-halcondotnet-0057B8)](#环境与运行)
[![Platform](https://img.shields.io/badge/platform-Windows_x64-6B7280)](#环境与运行)

---

## 简介

做视觉项目时，一个检测工位的逻辑往往散落在窗体的事件函数里：参数写死、换一个型号就要改代码、出了问题只能打断点逐行看。本项目把这部分逻辑拆成两层：

- **算子（Operator）** 只负责"给一张图 / 一个区域，算出结果"，实现统一接口，不关心流程和界面；
- **流程树（Flow Tree）** 负责执行顺序、父子分组和变量传递；
- **界面** 从算子元数据自动生成参数面板，新增算子不需要画控件。

目前覆盖了图像处理链路上最常用的一批算子（29 个），可以在界面内跑通
**取图 → 预处理 → 分割 / 定位 → 测量 / 识别 → 判定 → 输出** 的完整闭环，并把方案存成 JSON 配方文件反复复用。

---

## 功能特性

| 能力 | 状态 |
| --- | --- |
| 流程树可视化编排：拖拽/双击添加、拖拽排序、父子嵌套、启停节点 | ✅ |
| 29 个算子，覆盖 输入 / 预处理 / 分割 / 形态学 / 分析 / 定位 / 测量 / 识别 / 逻辑 / 输出 | ✅ |
| 元数据驱动：端口定义、参数类型、默认值、取值范围、文件弹窗全部由 `OperatorMetadata` 生成 | ✅ |
| 变量黑板：节点之间按变量名传 `HObject` / `HTuple`，替换与清空时自动释放旧对象 | ✅ |
| 全局变量：`[全局] xxx` 前缀可跨流程树 / 跨运行保留，适合基准值、配方信息 | ✅ |
| 运行可视化：节点状态着色、单节点耗时、变量表、图像叠加（匹配框 / 卡尺 / OK-NG 文字） | ✅ |
| 三种运行模式：自动逐节点、单步、循环 | ✅ |
| 报错定位与续跑：失败节点高亮并停下，修正参数后从该节点继续 | ✅ |
| 文件夹批量：整轮跑通才推进游标，中断后重跑同一张，不跳图 | ✅ |
| 配方持久化：流程树序列化为 JSON，可保存 / 加载（`*.json`） | ✅ |
| 节点校验：端口未绑定、参数越界等以 `!` / `?` 标记在树上 | ✅ |
| 相机采集 | 🚧 分支已预留（`Source = Camera` 抛出 `NotSupportedException`） |
| 相机标定 / 像素当量换算 | 🚧 未实现，测量结果为像素单位 |

---

## 效果展示

![主界面](docs/images/01-main-ui.png)
<p align="center"><sub>主界面：左侧算子工具箱与流程树，中部「图像 / 变量 / 日志」切换，右侧参数面板</sub></p>

![参数面板与变量表](docs/images/02-params-vars.png)
<p align="center"><sub>参数面板与变量表：基本信息、参数调节、输入输出绑定均由算子元数据生成；变量表在运行中实时刷新</sub></p>

![检测结果](docs/images/03-detect-result.png)
<p align="center"><sub>检测结果：形状匹配定位后跟随的 ROI、卡尺拟合出的直线，以及叠加显示的长度值</sub></p>

---

## 整体架构

```mermaid
flowchart TB
    subgraph V["视图层 · WinForms"]
        V1[算子工具箱] --- V2[流程树 TreeView]
        V2 --- V3[参数面板]
        V3 --- V4[图像 / 叠加渲染]
    end
    subgraph M["领域模型"]
        M1[FlowNodeModel<br/>节点 · 参数值 · 输入输出绑定]
        M2[OperatorMetadata<br/>端口 / 参数定义]
    end
    subgraph E["执行引擎"]
        E1[Runner<br/>树 → 线性序列 · 逐节点推进]
        E2[变量黑板<br/>IExecutionContext]
        E3[全局变量仓库]
    end
    subgraph O["算子层"]
        O1[OperatorRegistry<br/>29 份元数据]
        O2[OperatorExecutorRegistry<br/>类型 → 执行器]
        O3[BaseOperatorExecutor × 29]
    end
    V --> M --> E --> O
    O --> H[(HALCON / halcondotnet)]
```

一句话概括数据流：**流程树 → DFS 展平成线性序列 → 逐个算子执行 → 读写同一块变量黑板 → 结果由 `OverlayDrawCommand` 回到界面绘制。**

---

## 核心设计

**1. 算子契约足够小，扩展成本低**
执行器只有两个成员：`string OperatorType` 和 `void Execute(FlowNodeModel node, IExecutionContext ctx)`。
算子不碰 UI、不碰树，只从黑板取输入、往黑板写输出。新增一个算子的固定动作是：写一个 `BaseOperatorExecutor` 子类 → 在 `OperatorRegistry` 里补一份元数据 → 在 `OperatorExecutorRegistry` 静态构造函数里 `Register(...)`。界面侧零改动。

**2. 界面由元数据生成，而不是为每个算子画一遍**
`PortDefinition` 描述端口（名称 / 数据类型 / 是否必填 / 默认变量），`ParameterDefinition` 描述参数（类型 / 默认值 / 上下限 / 枚举项 / 文件弹窗模式）。
参数面板据此批量生成控件与校验规则，端口绑定区据此列出下拉候选。算子数量增长时不增加 UI 代码。

**3. 变量黑板 + 显式 HObject 生命周期**
节点之间只按变量名传值，不直接持有对象引用。`FlowExecutionContext.SetVariable` 在覆盖、置空、`Clear()`、`ClearExcept()` 时对旧的 `HObject` 调用 `Dispose()`；输出端口未绑定变量时会先释放再抛异常。HALCON 对象泄漏是这个技术栈里最常见的坑，所以把它收敛到一处。

**4. 执行引擎是"可观察"的，不是一把梭**
流程树先 DFS 展平成线性序列，再由定时器逐节点推进。代价是每步一次调度，换来的是：每一步都能刷新节点状态色、耗时、变量表与叠加图，也不会因为长时间计算卡死界面。
失败时记录当前位置作为续跑点；文件夹模式下由 Runner 在整轮结束时调用 `Commit()` 推进游标，保证中途出错重跑的是同一张图。

---

## 目录结构

```text
流程树试验/
├─ Models/
│  ├─ FlowModels.cs          # FlowNodeModel / PortDefinition / ParameterDefinition / OperatorMetadata
│  └─ NodeEnums.cs           # 运行状态、校验等级、拖放位置、文件弹窗模式
├─ Operators/
│  ├─ OperatorConracts.cs    # IExecutionContext / IOperatorExecutor / 变量黑板 / 叠加绘制指令
│  ├─ OperatorRegistry.cs    # 29 个算子的元数据（端口 + 参数）集中登记
│  ├─ OperatorExcutorRegistry.cs  # 算子类型 → 执行器实例的静态映射
│  ├─ GlobalVariableStore.cs # 跨流程 / 跨轮次保留的全局变量
│  └─ Implementatioons/      # 各算子实现，统一继承 BaseOperatorExecutor
├─ Views/
│  └─ UCAlgorithmView/       # 主编辑控件，按职责拆成多个 partial：
│     ├─ Runner.cs           #   执行引擎（展平、逐节点、单步、循环、续跑）
│     ├─ ParameterPanel.cs   #   元数据驱动的参数面板
│     ├─ Renderer.cs         #   图像与叠加绘制
│     ├─ DragDrop.cs         #   工具箱 / 流程树拖拽
│     ├─ Validation.cs       #   节点校验与标记
│     ├─ Layout.cs           #   三栏布局与控件构造
│     └─ Event.cs            #   交互事件、配方保存 / 加载
└─ Utils/
   ├─ TreeViewHelper.cs      # 模型 ↔ TreeView 双向同步
   └─ HalconDrawHelper.cs    # HALCON 窗口绘制辅助
```

---

## 环境与运行

| 项目 | 要求 |
| --- | --- |
| 操作系统 | Windows 10 / 11 x64 |
| 运行时 | .NET Framework 4.8 |
| IDE | Visual Studio 2022（`.slnx` 需 17.13+；低版本可直接打开 `流程树试验\流程树试验.csproj`） |
| 视觉库 | 本地已安装 HALCON，含 `halcondotnet.dll`；Debug 配置为 x64 |
| NuGet | 首次打开需还原 `packages.config` 中的 5 个包 |

**运行步骤**

1. 克隆仓库并打开 `流程树试验.slnx`；
2. 修改 `流程树试验\流程树试验.csproj` 中 `halcondotnet` 的 `HintPath`
   （仓库里是作者本机路径，改成你的 HALCON 安装目录，一般为 `%HALCONROOT%\bin\dotnet35\halcondotnet.dll`）；
3. 还原 NuGet 包，以 `Debug | AnyCPU`（内部锁定 x64）编译运行；
4. 界面操作：工具箱双击或拖拽添加算子 → 右侧参数面板选择图像路径 → 点击运行。

> HALCON 为 MVTec 公司的商业软件，需自行安装与授权，本仓库不包含其运行库与授权文件。

---

## 算子清单

| 分类 | 算子 |
| --- | --- |
| 输入 | 图像源（单图 / 文件夹轮询）、ROI（矩形 / 圆形区域框选） |
| 预处理 | 灰度化、高斯滤波、中值滤波、直方图均衡化、裁剪 |
| 分割 | 固定阈值二值化、自动阈值（按极性） |
| 形态学 | 腐蚀、膨胀、开运算、闭运算 |
| 分析 | 连通域（按特征过滤）、轮廓提取、灰度统计（均值 / 极值 / 标准差） |
| 定位 | 模板匹配（NCC，角度范围 / 金字塔层级可调）、形状匹配（可缩放 XLD 模型，支持用裁剪结果动态建型）、区域跟随（ROI 随匹配位姿迁移） |
| 测量 | 卡尺拟合直线、卡尺拟合圆（输出端点 / 圆心 / 半径 / 角度） |
| 识别 | 二维码 / 一维码识别 |
| 逻辑 | 数值比较、逻辑与或、四则与两点距离、最终判定 |
| 输出 | 结果文字叠加、图像保存、流程结束 |

**一条典型流程**

```mermaid
graph LR
    A[图像源] --> B[灰度化] --> C[形状匹配] --> D[区域跟随] --> E[裁剪]
    E --> F[自动阈值] --> G[卡尺测量] --> H[数值比较] --> I[判定] --> J[叠加显示]
```

需要分组时用父子节点表达：例如把"定位"和"测量"分成两个子树，子树内部仍按顺序执行。

---

## 当前范围与限制

这是一个面向学习与实践的裁剪实现，边界如下：

- **图像源只有文件与文件夹**，相机分支已声明但未接入任何相机 SDK；
- **单线程、逐节点执行**，没有并行、多工位调度与产线节拍控制；
- **未接入相机标定**，测量值单位是像素，没有 mm 换算与畸变校正；
- **判定是阈值式的**（比较 / 逻辑门），不含公差带、SPC 与趋势统计；
- **算子只覆盖基本盘**，缺深度学习类缺陷检测（分割 / 分类）。

## 后续计划

- [ ] 接入一种工业相机 SDK（GigE 或 USB3）
- [ ] 标定与像素当量换算
- [ ] 检测结果导出 CSV / 报表
- [ ] 参数预设：按产品型号一键切换配方
- [ ] 节点耗时统计与瓶颈定位

---

## 说明

个人学习与实践项目，用于验证"把视觉算法做成可编排引擎"这条路是否走得通，欢迎 issue 交流。
HALCON 及相关名称为 MVTec Software GmbH 的商标，本项目与其无隶属关系。

## License

[MIT](LICENSE)
