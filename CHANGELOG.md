# 变更记录（CHANGELOG）

> **记录约定（2026-11-12 定）**：以后每次改动都往这里追加一条，写清日期、改了哪些文件、怎么验证的、装机状态。
> - **平时不升版本号**：`src/Models.cs` 的 `AppInfo.Version` / `src/AssemblyInfo.cs` 停在 `v3.7.0`（2026-11-13 发版时从 3.3.1 升上来）；只有用户说「发版」时才 +1。
> - **平时不打包、不改一图说明书**：`dist\下班倒计时-*.zip` 和 `manual-poster.png` 只在发版时重出。
> - **改完仍然编译 + 跑测试 + 装机**：`.\test\build-tests.ps1` 两套全绿，再用 `.\tools\install-dev.ps1` 替换正在跑的悬浮窗。
> - 每次收尾都要把这一轮改动补进本文件，避免「改了但没人记得」。

## 当前版本：v6.0

### v6.0 · 2026-12-17 · 全局展开改用七点 PCHIP 曲线

- 原版、绢本、亏贼和 Gemini 共用 780 ms 展开动画。主卡从 224 × 68 展开至 280 × 188 DIP（含午休行），工资条增加 116 DIP，小纸条从偏移 14 DIP、完全透明到原位显示，聊天和历史页增高及提醒抽屉滑出也同步更新。减少动态效果或系统高对比度下直接显示展开终态。原有配色、Gemini 铺光和收起节奏不变。
- `src/DesktopDesign.cs` 按编辑器的 PCHIP 算法插值。0、65、474、514、540、582、780 ms 对应 0%、9.7%、26.2%、67.7%、83.2%、92.8%、100%。`src/Widget.cs` 按可见高度淡入工资条各行，避免金额提前露出。同步[设计标准](docs/UI-STANDARD.md#全局展开动画)和[分层关键帧](design/card-expansion-v6.svg)。[项目 Figma 文件](https://www.figma.com/design/ooQzNN7OM1eQSvIDn0J2uZ)受 Starter 额度限制，本版未能写入线上画板。
- `test/build-tests.ps1` 通过 714 条逻辑测试和 526 条界面与规则验收。C# 与 HTML 编辑器逐毫秒比对 781 个进度值，最大绝对误差小于 1 × 10⁻¹⁵。150% DPI 模拟数据实窗检查覆盖四套皮肤、工资条、纸条抽屉和双栏、聊天、历史页以及连续开合。
- GitHub 标签与 ZIP 使用 v6.0，应用版本为 6.0.0，Windows 文件版本为 6.0.0.0。更新应用内说明、README、一图说明书及发布校验。已核对 ZIP 内外 EXE 的 SHA-256 一致，并通过 `tools/install-dev.ps1 -NoBuild` 更新本机，重启后进程响应正常。

### v5.9.2 · 2026-12-17 · 统一全局卡片展开动画

- 原版、绢本、亏贼和 Gemini 都采用选定的 B 曲线。主卡从 224 × 68 展开到 280 × 188 DIP（含午休行），工资条向下增高 116 DIP，小纸条滑入 14 DIP 并淡入。聊天和历史面板增高、提醒自动展开主卡及提醒抽屉滑出也使用相同的 780 ms 节奏。
- 进度在 0、82、190、345、540、780 ms 分别为 0%、35.9%、67.3%、90.3%、99.1%、100%。收起、菜单、通知与 Gemini 铺光节奏保持原样。减少动态效果或高对比度下直接展开，Gemini 保留静态内晕。
- `src/DesktopDesign.cs` 统一管理时长及四次缓出函数，`Widget.cs`、`NotePanelForm.cs`、`DrawerForm.cs` 共用。删去 `GeminiSkin.cs` 旧展开曲线。绢本展开过程中直接裁切原画，到位后恢复高质量绘制。纸条输入框在面板到达最终像素位置后即可启用。
- `test/build-tests.ps1` 通过 706 条逻辑检查及 524 条界面和规则检查。核对六个采样点、逐毫秒减速、收起与减少动态效果。150% DPI 模拟数据实窗检查覆盖四套皮肤、工资条、纸条抽屉与双栏、聊天、历史页和连续开合。
- 更新应用内说明、README、说明书及打包版本。ZIP 和自动更新 EXE 的程序哈希一致。已用 `tools/install-dev.ps1 -NoBuild` 更新本机至 5.9.2.0，进程响应正常。
- [设计标准](docs/UI-STANDARD.md)已登记[全局展开分层稿](design/card-expansion-b.svg)、[曲线对比](design/gemini-curves.html)和[关键点编辑器](design/gemini-easing.html)。[项目 Figma 文件](https://www.figma.com/design/ooQzNN7OM1eQSvIDn0J2uZ)的 Starter 调用额度已满，暂无新增线上画板。

### 2026-12-17 · Gemini 展开曲线关键点编辑器

- 新增[独立编辑器](design/gemini-easing.html)，保留四版预设。可点击加点、拖动、输入时间和展开比例、删点、撤销及重做。编辑后采用保形分段三次插值。预设分别保存草稿，支持复制参数。
- 780 ms 从 224 × 68 展开至 280 × 188 DIP，起终点固定，中间点可调至 120% 模拟回弹。开启减少动态效果时默认展示展开终态，关闭自动播放与循环，可手动预览。
- 在 Chrome 核对深浅色、320 和 390 像素窄屏、桌面及会话预览。增删和拖动、精确输入、撤销与重做、预设切换和保存、慢放与减少动态效果检查通过。逐毫秒验证 100 组随机曲线，各段均未超出相邻关键点的值域。
- [设计标准](docs/UI-STANDARD.md)已登记[分层设计稿](design/gemini-easing.svg)。[项目 Figma 文件](https://www.figma.com/design/ooQzNN7OM1eQSvIDn0J2uZ)受 Starter 调用额度限制，未生成线上画板。本次仅提供编辑预览，未改动桌面程序、安装包或 Release。

### 2026-12-17 · Gemini 主卡展开曲线选型预览

- [四版 HTML 对比](design/gemini-curves.html)保持同一张主卡、同一套双色铺光和 780 ms 总时长，从 224 × 68 展开到 280 × 188 DIP。A 沿用 v5.9.1，B 快速起步，C 蓄力加速，D 在 429 ms 达到行程的 105.5% 后回落。减少动态效果时默认静止在展开终态，关闭循环，可手动播放。
- Chrome 核对了 1280 × 800 的同步中间帧与终态、390 × 800 的深色四版和浅色单版。重播、慢放、暂停拖动、单版切换、循环、单次播放和减少动态效果检查均通过。四版到达半程分别用时 304、124、479、207 ms。
- [设计标准](docs/UI-STANDARD.md)已登记[分层关键帧](design/gemini-curves.svg)。[项目 Figma 文件](https://www.figma.com/design/ooQzNN7OM1eQSvIDn0J2uZ)的 Starter 调用额度已满，未创建线上画板。本轮仅供选型，未修改桌面程序、安装包或 Release。

### v5.9.1 · 2026-12-17 · Gemini 主卡、工资条和小纸条展开铺光

- `src/GeminiSkin.cs`、`Widget.cs`、`CardGlowForm.cs` 和 `NotePanelForm.cs` 接入[展开样机](design/gemini-bloom.html)的内晕。点击时立即从当前轮廓起光，主卡 780 ms 展开，倒计时和卡内进度条随之移动。工资条沿用 430 ms 增高，纸条沿用 300 ms 滑入并从邻接边起光。聊天或历史页增高 320 ms 时从下沿重新起光。
- 光从下沿和两侧分两次提速铺向中央，1.22 秒达到最大深度，1.27 秒开始回落，2.69 秒后只留常驻内晕。减少动态效果或高对比度下不播放铺光和外晕，保留静态内晕。深浅、单双色和小卡流光设置不变。同步[设计标准](docs/UI-STANDARD.md#流光悬浮卡)和[三种卡片分层稿](design/gemini-bloom-desktop.svg)。Figma Starter 接口额度已满，未生成线上画板。
- `test/Test.cs`、`test/Check.cs` 覆盖推进曲线、五种面板尺寸的中心亮度、左右起光与回落。`test/build-tests.ps1` 通过 699 条逻辑测试和 520 条界面与规则验收。150% DPI 下用模拟数据检查主卡、工资条、纸条抽屉、双栏、聊天和历史页，以及连续展开与收起。705 × 819 像素光效单帧本机平均约 5.4 ms（80 帧，不含正文与桌面合成）。
- 更新版本、应用内说明、README 和一图说明书，打包并核对 ZIP 内外的 EXE 一致。已用 `tools/install-dev.ps1 -NoBuild` 更新并重启本机工具箱，版本 5.9.1.0，进程响应正常。

### 2026-12-17 · Gemini 展开铺光 HTML 动画

- 新增[单文件预览](design/gemini-bloom.html)。小卡彩光在 0.58 秒汇入轮廓，0.88 秒开始用 780 ms 展开。蓝紫内光从底边和两侧向中心铺开，2.10 秒扩散最深，3.57 秒回落到贴边内晕。4.55 秒开始收起，5.60 秒循环。开启减少动态效果时默认静止，点击卡片可直接切换收起和展开。
- 在 Chrome 验证收放尺寸、光色抵达中心、播放、暂停、重播、调速、拖动和换色。复核 390 像素窄屏、深浅背景和减少动态效果。检查[视频](design/gemini-bloom.mp4)的 140 帧预览和 720 × 480、25 fps 编码，并核对[分层画板](design/gemini-bloom.svg)。Figma 写入时 Starter 接口额度已满，已在[设计标准](docs/UI-STANDARD.md#流光悬浮卡)登记本地交付物。未修改桌面版或发布包。

### v5.9.0 · 2026-12-16 · Gemini 可切换桌面外观

- 在「设置 → 外观 → 皮肤风格」新增 Gemini、实时双卡预览、深浅模式、单色或双色光和 A/B 自选颜色。右键「修改主题」可直接切换深浅色。升级沿用原皮肤，原版配色与磨砂玻璃偏好保留。
- `src/GeminiSkin.cs`、`Widget.cs`、`CardGlowForm.cs` 和 `NotePanelForm.cs` 按圆角轮廓绘制。小卡从底边起光，1.65 秒后进入每圈 6 秒的循环，仅左上角额外减速 580 ms。进度条留在卡内，展开态使用五个圆角图标。主卡、工资条、纸条分别从下沿或相邻边向内晕开，880 / 780 / 960 ms 后回落，纸条增高为 840 ms。工资回落 460 ms，其余 480 ms，终态以 12 秒为周期缓慢变化。减少动态或高对比度时关闭外晕，保留小卡静态反光和展开后的静态内晕。
- `Models.cs`、`SettingsApplyPlan.cs`、`SettingsForm.cs`、`BubbleMenuForm.cs` 和 `Frost.cs` 接入保存、切换与纸条刷新。同步构建清单、应用内更新记录、README、版本号和一图说明书。见[设置画板](design/gemini-settings.svg)、[卡片分层稿](design/toolbox-light.svg)和[设计标准](docs/UI-STANDARD.md#流光悬浮卡)。Figma Starter 接口额度已满，网页未登录，未创建线上画板。
- `test/build-tests.ps1` 通过 697 条逻辑测试、504 条界面与规则验收。150% DPI 实窗检查设置、收起与展开、工资条、纸条、浅色单色和深色双色。使用 `package.ps1 -NoPublish` 打包，核对 ZIP 内外 EXE 的 SHA-256 一致。`tools/install-dev.ps1 -NoBuild` 已更新本机，文件版本 5.9.0.0，启动后响应正常。

### 2026-12-16 · 卡片内缘晕染与小卡左上角减速

- 对照 [Google Design 官方短片](https://design.google/library/google-ai-era-visual-identity) 约 20 秒处的深色清单卡，重绘[交互样机](design/toolbox-light.html)的主卡、工资和小纸条。高光贴住实际轮廓，在底边和下方圆角聚集，向卡面内侧平滑变淡。取消穿过正文的亮带，保留两次提速、单双色与深浅模式。主卡扩散 880 ms，工资 780 ms，纸条侧向打开 960 ms，增高 840 ms。工资用 460 ms 回落，其余用 480 ms 回落，常驻内光每 12 秒循环。
- 小卡从底边起光，1.65 秒后进入每圈 6 秒的循环。左上角单独减速，直边和另外三个圆角保持约 103 DIP/秒。「播放演示」在 7.8 秒后展开主卡。减少动态效果时小卡定格在 2.4 秒，展开面板直接显示静态终态，跳过扩散。
- Chrome 按轮廓取 4000 个位置验证速度，计算得到左上角约 793 ms、其余三角各约 213 ms。小卡与展开主卡的循环首尾像素分别一致。检查主卡、工资、纸条、聊天及历史从底边向内的亮度衰减，复核左右停靠、320 像素堆叠、连续收放、减少动态效果、单双色与深浅模式。检查了 SVG 渲染和 1280 × 800、60 fps 的视频解码帧。
- 更新[设计标准](docs/UI-STANDARD.md#流光悬浮卡)、[分层稿](design/toolbox-light.svg)、[展开截图](design/toolbox-light.png)和 [24 秒演示](design/toolbox-light.mp4)。Figma Starter 工具额度已满，未创建对应线上画板。仅更新本地样机、配套资源和文档，未修改、编译或安装桌面程序。

### 2026-12-16 · 展开光带起伏与变速

- [HTML 样机](design/toolbox-light.html) 的主卡、工资和小纸条继续沿原轮廓展开。光带中部有轻微起伏，亮度与宽度错开变化，拖尾随速度伸缩。推进时间约 25% 时首次提速至平均速度的 1.93 倍，46% 时放缓至 0.67 倍，67% 时再次提速至 1.27 倍，最后减速至零并贴合新边缘。
- 主卡向左、向下推进 880 ms，工资从底边下推 780 ms，纸条从相邻边推进 960 ms，对话和历史从原底边下推 840 ms。抵达后工资余光用 460 ms、其余区域用 480 ms 融入常驻内光。常驻亮峰沿内缘变速移动，12 秒一圈。开启减少动态效果时直接显示静态终态，停用重播。
- 在 Chrome 中对主卡、工资、左右纸条、对话、历史及直接展开工资态各取 41 个推进时刻，检查光带在三个位置的起止点、波动范围和方向。核对了速度曲线与位移导数、主卡 12 秒循环首尾像素、快速收放、单双色、深浅色、320 像素窄屏和减少动态效果。检查了分层稿、半速回放和 1280 × 800、60 fps 的视频解码帧。
- 更新[设计标准](docs/UI-STANDARD.md#流光悬浮卡)、[分层稿与速度曲线](design/toolbox-light.svg)、[截图](design/toolbox-light.png)和 [24 秒视频](design/toolbox-light.mp4)。Figma Starter 工具额度已满，未创建本稿线上画板。本次仅更新样机、预览资源与文档，未修改、编译或安装桌面程序。

### 2026-12-16 · 展开光晕沿原轮廓平推

- [HTML 样机](design/toolbox-light.html) 的光带从展开前的整段轮廓出发。主卡左边和底边同时外推 760 ms，工资从原底边向下推 660 ms，分别用 460 ms 和 420 ms 融入连续内光。直接从小卡打开工资态时，底边从 68 一次推至 304。保留单双色切换、卡内进度条及深浅模式。
- 小纸条从靠主卡的边缘平推 820 ms，窄屏从上沿向下推。对话及历史从上次可见的底边向下推 680 ms，抵达后均用 440 ms 回落。开启减少动态效果时跳过平推，直接展示静态终态。
- Chrome 复核主卡、工资、左右抽屉、聊天、历史、直接展开工资态和 320 像素窄屏。对光带直段的三个位置分七个时刻采样，核对起点、方向和终点。检查了减少动态效果、深浅模式、SVG 渲染及 1280 × 800、60 fps 的视频解码帧。
- 更新[设计标准](docs/UI-STANDARD.md#流光悬浮卡)、[分层稿](design/toolbox-light.svg)、[截图](design/toolbox-light.png)和 [24 秒演示](design/toolbox-light.mp4)。Figma Starter 工具额度已满，未创建对应线上画板。仅修改 HTML 样机、预览资源和文档，未改动、编译或安装桌面程序。

### 2026-12-16 · 展开光晕扩散与双色渐变

- [交互样机](design/toolbox-light.html) 恢复了从局部向卡片内部铺开的光晕。主卡从上部起光，工资从新增区域上沿起光，纸条从靠近主卡的一侧起光，分别经过 1.32、1.18 和 1.26 秒回落到连续的内缘光。亮峰每 12 秒绕行一圈。开启减少动态效果后跳过扩散，直接显示静态终态，停用「重播扩散」。
- 默认使用蓝紫双色。A、B 可独立换色，切回单色后保留 B。卡内进度、收入和纸条随配色变化。小卡仍使用多色轮廓。支持深浅色、外观记忆与手动重播。
- 用 Chrome 检查了三处展开时及回落后的画布像素。在默认深色配色下逐秒采样 12 秒，主卡和纸条的四边及四角蓝通道值均高于中心。复核了换色、刷新恢复、暂停、减少动态效果和 320 像素宽度下的堆叠显示。检查了分层 SVG 渲染和 1280 × 800、60 fps 视频的解码帧。
- 更新[设计标准](docs/UI-STANDARD.md#流光悬浮卡)、[分层设计稿](design/toolbox-light.svg)、[扩散截图](design/toolbox-light.png)和 [24 秒视频](design/toolbox-light.mp4)。Figma Starter 工具额度已满，未创建线上画板。本次仅更新 HTML 样机、配套预览和文档，未修改、编译或安装桌面程序。

### 2026-12-16 · 展开卡单色内缘光与深浅色选择

- [HTML 样机](design/toolbox-light.html) 的展开卡和工资条共用一圈内光，随尺寸变化重算四边和圆角；小纸条沿自身内缘使用同色光。亮峰每 12 秒绕行，局部提亮 920 ms 后回落。减少动态效果时定格。小卡保留原有多色流光。新增深浅色按钮、六色预设、取色器、HEX 输入和本地外观记忆。纸条快捷键改为同色线条图标。
- Chrome 复核深浅模式、预设和自选色、无效输入、刷新恢复、暂停时收放、纸条表情和双栏历史、减少动态效果及 320 / 390 像素窄屏。对深蓝色主卡和纸条按秒采样一整圈，四边与四角的蓝通道值均高于卡片中心。检查了 SVG 和 1280 × 800、60 fps 视频的解码帧。
- 更新[设计标准](docs/UI-STANDARD.md#流光悬浮卡)、[分层稿](design/toolbox-light.svg)、[截图](design/toolbox-light.png)和 [24 秒视频](design/toolbox-light.mp4)。Figma Starter 调用额度已满，线上画板未创建。仅更新本地样机和文档，未改动、编译或安装桌面程序。

### 2026-12-15 · 按桌面悬浮卡结构重做流光 HTML

- [交互样机](design/toolbox-light.html) 沿用 `Widget.cs` 的小卡、展开卡、卡内进度和向下延伸的工资区。右上角按纸飞机、工资、设置、刷新、收起排列，采用 Material 风格圆端图标。纸条按 `NotePanelForm.cs` 的联系人、聊天与历史高度切换，支持抽屉和双栏布局。窄屏空间不足时在下方展开。
- 小卡使用沿圆角矩形流动的亮边，大卡、工资和纸条分别用蓝紫、薄荷绿和暖橙玫紫动态内光。起止状态、时长及减少动态效果见 [设计标准](docs/UI-STANDARD.md#流光悬浮卡)。更新[展开截图](design/toolbox-light.png)、[六状态分层稿](design/toolbox-light.svg)与 [18 秒、60 fps 演示](design/toolbox-light.mp4)。Figma Starter 工具调用额度已满，未创建线上画板。
- Chrome 验证 1280 × 800、390 × 844 和 320 × 680。实测工资从 188 高到 304 高，顶部和右边缘保持固定。抽屉高度 124、316、510，双栏高度 332、546。检查了三个内光画布的连续采样、拖动、快速反复收放、暂停、深浅色、减少动态效果、纸条模拟发送、班次校验和日程增删。以 1 秒超时验证悬停与纸条打开时保持展开，移开或关闭后自动收起。检查 SVG 渲染和 MP4 解码帧。仅修改本地样机、设计稿及文档，未编译、安装或改动桌面程序。

### 2026-12-15 · 重绘倒计时与迷你卡的边缘流光

- 重写 [HTML 样机](design/toolbox-light.html) 的渲染与布局。按胶囊弧长和到边缘的距离计算亮芯、光晕和内侧反光。加入深浅色切换、指针高光、重播与暂停。同步调整收入、日程、纸条和弹窗。仅使用模拟数据，未改动、编译或安装桌面程序。
- 开场 1.9 秒从右下沿蓝光展开至左端全色光带，随后每 12 秒绕行一周。减少动态效果时默认停在 2.4 秒，计时继续。详见 [UI 标准](docs/UI-STANDARD.md)。[截图](design/toolbox-light.png) · [分层 SVG](design/toolbox-light.svg) · [60 fps 视频](design/toolbox-light.mp4)。Figma Starter 调用额度已满，未创建线上画板。
- Chrome 验证 1280 × 800、390 × 844、320 × 680 及迷你布局。无指针干预时，1.9 秒和 13.9 秒的光场像素完全一致。深浅色、指针跟随与淡出、暂停、重播、减少动态效果、班次校验、日程增删和模拟回复均通过。检查了 SVG 渲染和 MP4 解码帧。

### 2026-12-15 · 上班工具箱「流光」HTML 预览

- 新增 [独立样机](design/toolbox-light.html)、[截图](design/toolbox-light.png)与[分层 SVG](design/toolbox-light.svg)。覆盖倒计时、迷你卡、收入、日程、小纸条和工作设置。使用模拟时间及数据，刷新后重置。已在 [UI 标准](docs/UI-STANDARD.md) 登记动效。Figma Starter 调用额度耗尽，未创建线上画板。
- Chrome 检查 1280 × 800、390 × 844，另测 320 px 无横向溢出。验证日程增删、模拟回复、迷你卡切换、无效班次拦截、下班状态及减少动态效果下的光带静止。仅改预览与文档，未改动、编译或安装桌面程序。

### v5.8.1 · 2026-12-08 · 展开卡片右上角图标

- `src/Widget.cs` 将纸条、工资、设置、刷新和收起改为 C3 圆头短线。设置采用双滑杆，刷新采用分段圆弧，收起采用双箭头。工资符号改由路径绘制。
- [Figma 选型稿第三行](https://www.figma.com/design/ooQzNN7OM1eQSvIDn0J2uZ?node-id=43-40)；[矢量定稿](design/card-icons-c3.svg)记录了实际落地的笔画与间距。因 Figma 调用额度已满，最终路径待同步。
- 144 DPI 下，深色和象牙白主题分别验证工资面板收起及展开，图标探针 68/68 通过。五个图标的墨迹均为 14 × 14 DIP，中心误差每轴 0.5 px。
- EXE 已构建，逻辑测试 688/688，界面与规则检查 491/501。提醒关闭、进度光晕、磨砂与工资交互的 10 项失败均在修改前的代码上复现。本轮未装机。

### v5.8.0 · 2026-12-04 · 五款目标达成动效

- 设置的「目标动效」新增汐版日出、午夜翻牌、蓝晒羽化、金绒谢幕、工时收据。当天首次达标按所选方案播放，右键「预览通知 → 目标达成」可重播。
- 展开与收起分别排版，羽化、谢幕按卡面可用空间放大标题。飞沫、铜屑、鳞粉、金尘和纸纤维随主题动作出现，每次演出重新取样。收据显示达标状态，适用于不同班次。
- 入场 1.2 秒、默认停留 6 秒、退场 0.8 秒；减少动态效果或系统高对比度直接显示静态定格。[展开与收起设计稿](https://www.figma.com/design/ooQzNN7OM1eQSvIDn0J2uZ?node-id=37-40)
- 验证通过 688 项逻辑测试及 501 项界面与规则检查。安装包与独立 EXE 构建完成，本机已安装并启动 5.8.0.0。

### v5.7.0 · 2026-12-03 · 亏贼动态皮肤

- 外观页新增第三种皮肤「亏贼」，支持七套主题、独立强调色、恢复主题色及卡面实时预览。原版主题和绢本选项分别保留。
- 悬浮卡、工资区和小纸条绘制对应材质；收起与展开卡的进度条末端发射专属粒子。右键「修改主题」列出当前皮肤的七套选择。
- 工作进度带动七主题端点向全周不均匀扩散，0% 停发，满进度时喷发周期约 1.06 秒。减少动态效果或高对比度显示静态高光。见[全向粒子设计稿](https://www.figma.com/design/ooQzNN7OM1eQSvIDn0J2uZ?node-id=14-40)。
- v5.7.0 验证：逻辑测试 688/688，界面检查 466/476。七主题均通过零进度、强度递增及八方向分布检查。提醒关闭、原版光晕、磨砂与工资交互共 10 项在同环境的 v5.6.0 原样复现。
- 开发阶段已验证 Test 688 项、Check 469 项；实窗在 150% 缩放下打开已保存的玫瑰花窗并切换全部七套。开发版已装机并启动，安装程序与构建产物哈希一致。
- [设置与样卡设计稿](https://www.figma.com/design/ooQzNN7OM1eQSvIDn0J2uZ?node-id=8-275) · [动效说明](https://www.figma.com/design/ooQzNN7OM1eQSvIDn0J2uZ?node-id=8-346)

### v5.6.0 · 2026-12-03 · 桌面界面与导航动效

- 设置七页与首次引导统一操作色和辅助文字，默认卡片使用 12 DIP 圆角。悬浮卡、工资、纸条和胶囊统一文字层级；托盘操作按用途分组。
- 设置导航增加 180 ms 可中断过渡。提醒的类型与关闭按钮提高对比度，目标庆祝使用平滑缓动，修复进入退场时的时间跳变。
- 增加[桌面设计标准](docs/UI-STANDARD.md)和 [Figma 设计稿](https://www.figma.com/design/ooQzNN7OM1eQSvIDn0J2uZ)，在 AGENTS.md 中约定每次 UI 变化同步更新设计稿。
- 更新应用内版本记录、一图说明书与打包脚本默认版本。日历测试改用同步引擎的固定时钟。
- 验证：Test 688 项、Check 450 项通过；实窗核对七个设置页、绢本外观与引导。本机已安装并启动 5.6.0.0。

### 2026-12-02 · v5.5.0 · 小纸条表情连击 + Shift+回车漫画气泡（按 HTML 设计稿，120fps）

用户原话：「把小纸条的表情和漫画气泡功能，全部应用到 work countdown5.4 版本里，你搞错项目了」「小纸条表情连击与漫画旗袍（气泡）的实现和 html 还有差距，尽可能弥补以求完全一致，而且需要高帧率」。

**① 快捷表情（1B，`src/NotePanelForm.cs`）**
- 输入框上方加一行 **❤ / ❗ / ☕**（30×25 DIP，抽屉式 / 双栏 / 绢本都支持）；面板高度 +34 DIP：抽屉 282→316、历史 476→510，双栏 298→332 / 512→546。
- 表情按钮有独立命中区；点一下发一条 `kind=emoji` 事件（不进 16 条历史、不置未读），发送方面板显示「爱心 ×3」，停手 1.5 秒清掉；聊天内容改为贴底排，不再顶在正文上方。
- Shift+回车：普通回车发普通纸条，Shift+回车把这条发成漫画纸条（`kind=comic`）；输入框 Hint 写明两种回车。

**② 接收方连击（A2 / B2 / C2 三种随机，新增 `src/NoteComboFx.cs` + `src/NoteEmoji.cs`）**
- 同一发送者 + 同一表情 0.8 秒内连点累计；停手 1.5 秒结算，表情再停 2.2 秒淡出；每次新连击会话随机一种效果，整段保持同一种。
- A2：内联表情 + 状态行右移 26 DIP 让位 + 细光环 + 小计数 + 整卡边光（不压暗正文）。
- B2：16°/5° 金色射线轮盘（5 连转 15°/6° 并加亮）、轮盘外柔光、双圈扩散环、42px ×N（Bahnschrift + 深色落影，10 连白字）、「连击」渐变小旗（3 连起）；
- C2：设计稿 18 点漫画星爆（3.2px 黑边 + 半调网点）、×N 白贴纸 + 错位投影 + 「连击!」角标（2 连起）。
- B/C 连击时正文压到 12%，A 不压暗；粒子、表情抖动、5 连/3 连震卡都按设计稿节奏（收起态只留贴纸 + ×N，状态行让位 34 DIP）。

**③ Shift+回车漫画气泡（新增 `src/NoteBubbleForm.cs`）**
- 气泡画在卡片**外面**的独立分层窗：3A-1 头顶 / 3A-2 左上斜挂（−1.2° + 胶带）/ 3A-3 左侧横挂随机，贴边或自己的小纸条面板挡住时自动翻到下方 / 右侧。
- 纸面 `#fff9e8`、1.5px 主题色边、14 圆角、顶部高光、18/38 阴影、26×18 箭头；7.5px 眉标 / 13px 正文（最多 3 行）/ 8px 署名 / 18px ×，跟设计稿字号一一对应。
- 入场 `cubic-bezier(.2,1.45,.5,1)` 缩放 + 7px 上浮、退场 160ms 淡出；气泡本体（阴影 + 纸面 + 箭头 + 文字）缓存成位图，跟随卡片只推窗不重绘；8 秒自动收、点 × 或气泡收，新的漫画覆盖旧的。
- 气泡窗口不压到卡片上，不会挡右上角 ✈ / ¥ / ⚙；卡片只加一圈主题色 glow + 箭头落点的锚点小金点，正文不压暗。

**④ 高帧率（新增 `src/HighResTicker.cs`）**
- `CreateWaitableTimerEx(HIGH_RESOLUTION)` 唤醒后台线程 → Invoke 回 UI 出帧；120Hz 屏 8ms 一帧、60Hz 屏 16ms，WinForms Timer 只作兜底。连击和气泡都走它，动画直接 `RenderFrame + PushFrame`，不绕 WM_PAINT。
- 实测（本机 120Hz，420×282、150%）：连击 **117–121 fps**；单帧渲染 2.2–4.0ms、推屏 0.7ms；气泡单帧 0.9ms。
- B/C 的暗底、射线轮盘、星爆都烘成位图复用；压暗期间正文写进缓存位图（180ms 重建一次），不每帧重排整卡文字。

**⑤ 协议（`src/Models.cs` / `src/NoteRelay.cs`）**
- 消息加可选 `kind`（text / comic / emoji）与 `emoji`（heart / bang / coffee）；旧客户端不认识时按普通文字处理，老配置缺 kind 时归一化为 text；表情事件不进 16 条历史、不置未读。

**⑥ 验证**
- `test\build-tests.ps1`：**Test 687/1**（唯一失败是既有的「生产日历 adapter 走同一 seam」时间相关用例，v5.4.2 干净工作树同样失败）；**Check 439/449**，10 条失败全部是 v5.4.2 干净工作树就有的桌面会话 / 锁屏相关旧用例（工资面板动画、提醒关闭、进度条取色、磨砂玻璃），本次新增的 17 条表情 / 气泡 / 压暗 / 几何断言全绿。
- 新增 `test\NoteFxShot.cs` 离屏探针（面板表情条 / 三张连击卡 / 气泡三种挂法 / 贴边选位），`test\NoteFxPerf.cs` 帧率探针；`design\emoji\` 放设计稿 HTML 与对比图。
- `.\build.ps1` 通过；`.\tools\install-dev.ps1` 已替换到 `%LOCALAPPDATA%\Programs\WorkCountdown` 并重启悬浮窗；实机连发 7 个 ❤ 能出收起态贴纸 + ×7，Shift+回车能弹漫画气泡。

### 2026-11-30 · v5.4.2 · 修复设置页勾选框文字重叠（真窗口才看得见）

v5.4.1 没解决用户报的「设置页大量 UI 重叠」。用户录屏后定位到真正原因：不是排版坐标，而是**绢本自绘勾选框 / 单选钮的透明背景模拟**。

**根因**
- `SkinCheckBox` / `SkinRadio` 是「`BackColor = Transparent` + `UserPaint` + `OptimizedDoubleBuffer`」的部分绘制控件：只画勾选格和文字，其余像素靠 WinForms 的透明背景模拟（让父容器画进来）。
- 150% 缩放下这条路径贴错底：窗口别处的像素（左栏选中的红块、底栏「保存」按钮的文字……）会出现在勾选框区域，再叠上控件自己的文字，整页看起来就是「大量 UI 重叠」。
- 为什么之前没测出来：`DrawToBitmap` 会把每个控件单独画进位图，直接绕开透明模拟，所以离屏截图永远是干净的；只有真窗口（DWM 合成 / PrintWindow）才复现。

**修法（`src/SettingsForm.cs`）**
- 新增 `SkinPaint.CardBackdrop`：按控件在卡片里的 y 位置，用主题 `cardTop → cardBottom` 竖向渐变铺满自己（和卡片底色完全一致，看不出接缝）。
- `SyncStyle()` 在绢本下打开 `ControlStyles.Opaque`，让 WinForms 不再走透明背景模拟；原版照旧交给系统绘制（`Opaque` 关掉，`UserPaint` 不动）。
- 两个控件的 `OnPaint` 先铺底再画勾选格 / 文字；去掉了所有调试代码。

**验证**
- 新增 Check：真窗口 `PrintWindow` 与离屏 `DrawToBitmap` 对比工作日的七个勾选框区域，**差异 0%（阈值 3%）**；这类「只有真窗口才看得见」的问题以前测不出来。
- 逐页真窗口截图复查：考勤 / 固定日程 / 提醒 / 外观 / 日程 / 工资 / 纸条全部正常；在设置里切回「原版」也没有残影。
- `Test 688`；`Check 432`（本机 10 条依赖桌面会话的旧用例在锁屏下失败，与 v5.4.0 干净工作树完全一致）。

**v5.4.1 的内容仍然有效**：设置页排版挤压（对话列表 / 公共中继说明 / 外观页行距）、纸条文字垂直居中，都在这一版里。

### 2026-11-30 · v5.4.1 · 设置页排版 / 纸条文字垂直居中

用户两条需求：① 设置页大量 UI 重叠；② 小纸条对话里各种带文字的元素要垂直居中。两条都已修复并按 v5.4.1 发版。

**① 设置页排版（`src/SettingsForm.cs`）**
- 设置 → 纸条：对话列表从 y=26 挪到 34（不再贴着卡片标题的底线）；「公共中继」的说明从按钮同一行挪到按钮下面单独一行（原来压住「测试连接」下边框 9px）；「5 位数字 = 单独对话…」说明独占一行、宽度 466，不再被裁掉半句；「每台电脑一个 5 位数…」收短成一行。
- 设置 → 外观：「外观与提醒」卡行距从 2–4 DIP 放到 36 DIP 一行（150% 下原来两行几乎贴在一起），卡片 224 → 282 DIP，配置备份 / 软件更新顺延到 y=644 / 764；「皮肤风格」说明收成一行，不再挤成两行后被裁。
- 设置 → 固定日程 / 日程：「至」标签加宽不再压到结束时间输入框；四类日程名称宽度 100 → 88，不再和右边下拉框横向重叠 8 DIP。
- 验证新增 3 条：设置页七页所有卡片内控件两两不重叠、每个 Label 的文字高度装得下（不被裁掉半行）、单行文字墨迹中线 ±3px。

**② 纸条文字垂直居中（`src/NotePanelForm.cs`）**
- `DrawText` / `DrawTextMid` 原来按「基线压在中心」画（`y = centerY - ascent`），字身整体偏高约 6–9px@150%；改成按字身中线换算（`y = centerY - (ascent+descent)/2`），和右键胶囊 / 抽屉条已有的算法对齐。
- 气泡里名字色块、正文、气泡外侧时间共用同一条中线；去掉以前的 `+S(2)/S(3)/S(4)` 目测补偿；未读角标数字改成在圆点里居中。
- 联系人胶囊、对话胶囊、历史行、输入框提示、空状态提示、新建对话页的所有文字都走同一套换算。

**③ 版本与验证**
- `AppInfo.Version` / `AssemblyInfo` 升 5.4.1；`UpdateChangelog` 新增 5.4.1 条目；`package.ps1` / `tools/release.ps1` 默认版本改 5.4.1。
- `.\test\build-tests.ps1`：**Test 688 / Check 431**（新增 3 条布局体检全过；本机 10 条依赖桌面会话的旧用例在锁屏 / 无交互桌面下失败，与 v5.4.0 干净工作树跑出来完全一致，属环境限制）。
- 出图复查：`test\visual\silk-settings*.png`、`test\visual\silk-note*.png`、`test\visual\note\*.png`（150% DPI，含用户自定义「苹方 粗体」字体验证）。

### 2026-11-30 · v5.4.0 · 绢本全界面 / 右键 7 套绢样 / 纸条对齐 / 名字色块

用户四条需求：① 绢本应用后设置页没跟着 HTML 设计稿渲染；② 右键「修改主题」还是默认 39 套；③ 绢本下小纸条对齐与间距不合适；④ 对话里我和对方的名字要用主题色块区分。四条都已实现并按 v5.4.0 发版。

**① 设置窗口跟设计稿（`src/SettingsForm.cs` / `src/SilkThemePicker.cs` / `src/SilkSkin.cs` / `src/Models.cs`）**
- `Ui` 扩出绢本调色板：暖纸底 / 纸墨字 / 主题主色强调 / 金线 / 印章字 / 11 DIP 纸卡圆角；`SilkTheme` 补 `rail / card / cardTop / cardBottom / line / lineSoft / input / sealInk / shortName`。
- 顶栏改成**横贯整窗的 52 DIP 绢面条**：左边「班」印 + 软件名 + 版本，右边当前页标题 + 副标题 + 旋转 −6° 的印章（考/历/铃/绢/程/薪/笺）。左栏从标题条下面开始，不再自己画品牌区；选中项是 main→deep 的实心块 + 浅字。
- 每张卡改成暖纸渐变 + 金线 + 宋体标题 + 金色菱形，标题右边加浅色说明（`CardPanel.RightHint`）；按钮 / 勾选框 / 单选钮 / 底栏金线全部跟主题走（`SkinCheckBox` / `SkinRadio` 自绘，原版仍走系统画法）。
- 外观页「绢本主题」：7 张绢样**一行**排开（短名压在绢面下缘、选中描金环）+ 四色样张（主/暗/浅/金 + hex）；切「原版 / 绢本」整窗实时换皮。
- 新增 `UiFont.MakeSerif` / `MakeSerifNumber`（霞鹜新致宋 → 思源宋体 → 宋体兜底）。

**② 右键胶囊换绢样（`src/BubbleMenuForm.cs` / `src/Widget.cs`）**
- 绢本时主题面板列 7 张绢样（4+3、铺满视口、当前这套描金环），`RunHit("theme:i")` 走新回调 `onSilk` → `Widget.ApplyBubbleSilk` 写 `ui.silkTheme` 并提交；原版仍是 39 套 + 自建。
- 面板本身改成暖纸胶囊 + 金线，长开的这颗是「红色头部 + 纸面内容」；底部「＋ 新建主题」在绢本下换成「在设置里换主题」（打开外观页）。
- 标题右边计数：原版「N 套」/ 绢本「七套」。

**③ 小纸条对齐与间距（`src/NotePanelForm.cs`）**
- 绢本专用节奏（照 `design/theme-packs-silk` 的 `.nh / .ncon / .room / .chat / .nin`）：标题条 52、对话条 40（胶囊 26 高、上下各 7）、名字行 24（1:1 也显示「名字 + ID/对话码」）、输入框 34 高 / 左右 12 / 离底 10。
- 聊天气泡改成**贴输入框底部排**（`.chat { justify-content: flex-end }`），气泡 32 高、间距 6、圆角 9；收到的气泡是近白纸底 + 极淡描边，自己的是 main→deep 绢色块。
- 标题条重排：纸飞机 + 宋体标题 + 「我的 ID · 昵称 · N 条未读」；右边「昵称」暗色胶囊 + 金箔「＋ 新建对话」；新建对话页也有 40 高的绢面头条。
- 双栏 / 抽屉两种布局都适配；`HistoryRowsTopPx` / `ChatBubblesBottomPx` 跟着改，历史页 8 行仍不被输入框裁掉。

**④ 名字色块（`src/NotePanelForm.cs`）**
- 每条消息前面加一块名字（`DrawNameChip`）：**我 = 实心主题色块 + 浅字**（对话里显示本机昵称，没填就是「我」），**对方 = 主题淡色块 + 深字**（备注 > 昵称 > ID）。自己的气泡上再压一块浅米小片，保证红底也能读。
- 聊天气泡和历史行同步；对话码房间不再把「小满：」塞进正文（名字在色块里），正文更宽、更整齐。原版主题同样生效（用该主题的强调色）。

**⑤ 版本与文档**
- `AppInfo.Version` / `AssemblyInfo` 升 5.4.0；`UpdateChangelog` 新增 5.4.0 条目；本文件、`README.md`、`design/theme-packs-silk/README.md`、`HANDOFF.md` 同步；`package.ps1` / `tools/release.ps1` 默认版本改 5.4.0。
- 截图：`test/visual/silk-settings*.png`、`silk-note*.png`、`silk-bubble-*.png`。

**⑥ 验证**
- `.\test\build-tests.ps1`：**Test 688 / Check 428 全绿**（新增 15 条：绢本设置调色板 / 52 DIP 标题条 / 7 张绢样一行 / 四色样张、右键只有 7 套绢样 + 选中环 + 点第二张回调、纸条 52/40/26/34 几何 + 气泡贴底 + 名字块归属）。
- `.\test\build-probes.ps1`：75 个探针入口全部编译通过；`VisualCheck` 600 个渲染组合 PASS。
- 逐张看过：朱砂 / 青金 / 孔雀的设置页与考勤页、在设置里来回切原版↔绢本、抽屉 / 双栏 / 历史 / 新建对话、右键收起与长开的主题面板。


### 2026-11-30 · v5.3.0 · 绢本皮肤 / 7 套主题 / 原版·绢本开关

设置 → 外观新增「皮肤风格：原版 / 绢本」。原版保留 39 套配色和原设置界面；绢本用 7 张参考图里裁出的无字绢面（JPG 嵌入 exe），卡片 / 收起条 / 纸条头铺绢面，深色主题浅字、浅色主题深字，进度条按深浅主题换向。

**实现（`src/SilkSkin.cs` / `SilkThemePicker.cs` / `Widget.cs` / `SettingsForm.cs` / `NotePanelForm.cs` / `Models.cs` / `SettingsApplyPlan.cs`）**
- 7 套：朱砂金辉 / 青金月白 / 石榴绯霞 / 孔雀翠影 / 紫檀香雾 / 琥珀秋赭 / 宝相青珊。
- `UiSettings.silk` / `silkTheme`；`SettingsChangePlanner.DisplayChanged` 纳入开关和主题，保存后悬浮窗立即换。
- 绢面 `assets\silk\silk-<id>.jpg`（1200×920）由 `build.ps1` / `test\build-tests.ps1` 以 `WorkCountdown.Silk.<id>.jpg` 编进 exe；外部 `assets\silk` 作为回退。
- 悬浮卡片 / 收起横条 / 小纸条头：`DrawImage` + 横向/顶部压光 + 右上收光 + 金线；进度条深度：朱砂、琥珀左深右浅，其余 5 套左浅右深。
- 设置窗口保持原版（只在外观页顶部加「皮肤风格」卡和 7 张绢样）；纸条内容区仍是暖纸深墨。

**验证**：`Test 688 / Check 413` 全绿；`.\package.ps1 -Version 5.3.0` 重新打包并发布；实现截图见 `design\theme-packs-silk\shots\impl-*.png`。

**未做**：提醒卡 / 右键胶囊的绢面版本；`manual-poster.png` 仍是一图说明书的 v5.0 内容。


### 2026-11-26 · v5.2.0 · 大字报 / 对话全铺开 / 圆点闪烁 / 每天 12:00 自动更新

用户四条需求：① 聊天默认全部展示、不用滚轮选对话；② 新增所有人可见的公共房间「大字报」；③ 取消旧消息闪光，改成「距离下班」前的小圆点高亮闪烁；④ 增加每天中午 12:00 自动检查更新、有新版本静默升级。完成后打包发版。

**① 对话列表全部铺开（`src/NotePanelForm.cs`）**
- 面板高度改成按对话数量算：抽屉式一排 4 个、每排 +34 DIP（未选对话 124 → 8 个 158 → 12 个 192）；聊天 / 历史态不再缩回一排（聊天 282 + 每排 34、历史 476 + 每排 34）。双栏按行数长高（98 + 每行 40，8 个对话 418 DIP）。
- `BodyTop` 跟着列表条带高度走；`RefreshData` 在对话数变化时对所有状态重新算高度；超过屏幕高度（抽屉按历史态、双栏按屏幕）才封顶，剩下的保留原来的滚轮兜底。
- 删掉旧「最多两排 + 一屏 8 个」的分支；滚动提示只在真放不下时出现。

**② 公共房间「大字报」（`src/Models.cs` / `src/NoteRelay.cs` / `src/NotePanelForm.cs` / `src/SettingsForm.cs` / `src/Widget.cs`）**
- 固定对话码 `DZB01`、显示名「大字报」：`NoteSettings.Normalize()` 自动补到列表最前面（老配置第一次加载自动加，重复 Normalize 不会加第二个）；`RemoveContact` 直接拒绝删除，面板 / 设置页也不给删除和改名入口。
- 中继在 CONNACK 和 `RefreshSubscriptions` 时都显式订阅大字报主题（和普通对话码同一套 `xzt/v1/room/<hex>`），人人可发可看；聊天头部显示「公共房间 · 所有使用者可见」，设置页标签写「公共房间」。

**③ 小圆点高亮闪烁（`src/Widget.cs`）**
- 删掉整卡贴边闪光（`NoteRimAlpha` / `RimKeyframes` / `DrawNoteRim`）和左上角快闪（`NoteCornerAlpha` / `CornerFlashAlpha` / `DrawNoteCorner`）。
- 新增 `DotPulse(elapsedMs, spanMs)` 两下包络 + `DrawStatusDot`：收到纸条时圆点闪 1.3s（强），有未读时每 5 秒轻闪一轮（420ms，0.62 强度）；光晕 + 亮环 + 提亮 + 微放大，收起卡「● 距离下班」和展开卡「● 工作中」前面那颗都走同一套。减少动态效果 / 高对比度保持常亮。
- `flowT` 的重画条件从 `NoteRimActive()` 改成 `NoteDotActive()`。

**④ 每天 12:00 自动检查 + 静默升级（`src/Models.cs` / `src/Widget.cs` / `src/SettingsForm.cs` / `src/Updates.cs`）**
- `UiSettings.autoUpdate`（默认开）+ `autoUpdateCheckedDay`；schema 升到 3，老配置（version < 3）Normalize 时补开一次，用户手动关掉后不会再被打开。
- `Widget.MaybeAutoUpdate`：12:00 之后一天查一次（先把日期落盘再联网，断网 / 崩溃不重复）；后台检查 + 下载 + `VerifyDownloaded`，成功后等空闲（没开设置 / 小纸条 / 提醒 / 抽屉 / 全屏）静默 `LaunchUpdater` 重启，最多等 30 分钟；测试 / 探针（`WC_NO_SAVE=1` / `WC_NO_RELAY=1`）不联网。
- 设置 → 外观页新增第四张卡「软件更新」（y=620）：勾选框「每天中午 12:00 自动检查更新，有新版本静默升级」+ 当前版本提示。

**⑤ 版本与文档**
- `AppInfo.Version` / `AssemblyInfo` 升 5.2.0；`UpdateChangelog` 新增 5.2.0 条目；本文件、`README.md`（小纸条 / 外观页 / 自动更新 / 截图 / 源码映射 / 验证段）同步更新；`package.ps1` / `tools/release.ps1` 默认版本改 5.2.0。
- 截图重出：`note-drawer.png` / `note-columns.png`（含大字报、全部铺开）、新增 `note-dot.png`（收起卡圆点高亮），删除旧的 `note-flash.png`。

**⑥ 验证**
- `.\test\build-tests.ps1`：**Test 680 / Check 413 全绿**（新增：大字报自动加入 / 去重 / 排最前 / 删不掉、自动更新默认开与 schema 3 迁移、状态点两下包络与到达 1.3s、对话全部铺开 192 / 418 DIP、聊天态不再缩回、设置页四张卡与大字报「公共房间」行）。
- 旧断言同步改：抽屉 10 个对话从「两排 / 158 DIP / 可滚」改成「三排 / 192 DIP / 全铺」；双栏 8 个从「5 行 + 滚」改成「418 DIP / 全铺」；设置外观页三卡改四卡；版本号 / schema 2 改 3；`NoteShot` 去掉滚轮步骤、加「大字报」出图；`FlashLiveProbe` 改用 `DotPulse`。
- `.\test\build-probes.ps1`：71 个探针入口全部编译通过；`VisualCheck` 600 个渲染组合 PASS；外观页 / 小纸条 A+C / 圆点闪烁逐张看过。
- 发版：`.\package.ps1 -Version 5.2.0` → GitHub Release `v5.2.0`（zip + 自动更新 exe 双资产）。

### 2026-11-24 · v5.1.0 · 目标达成庆祝：六版卡内动效 + 卡外出框层

用户要做设计稿 `design/card-spread-notify-v4.html` 里的第 **1 / 5 / 6 / 7 / 8 / 10** 版动效（03 纸笺不做），并打包发版。

**① 触发与生命周期（`src/Widget.cs` / `src/Models.cs`）**
- 当日首次 `status.progress >= 0.999` 或 `headline == "已达标"` 时，在卡片内播一次庆祝；`ui.goalCelebratedDay` 记下日期并落盘，重启 / 重算都不再重播。
- 提醒 / 抽屉 / 全屏提醒占着卡面时先排队（`goalPending`），让开后再播；常驻「该下班啦」不挡它——庆祝压在上面几秒，放完它自然还在。
- 点一下卡片可提前收掉；右键「预览通知 → 目标达成」可反复验收（预览不写「今天已庆祝」）。
- 时长：入场 1.2s + 停留 = `ui.reminderHoldSeconds`（默认 6s）+ 退场 0.8s；`reducedMotion` / 高对比度只画静态帧，到点直接结束。

**② 六版动效（新增 8 个文件）**
- `src/GoalCelebration.cs`：时间轴状态机 + 版本注册表（反射收集，新增版本不用改这里）+ 字体族解析（宋/楷/黑/等宽，按 DIP 取字号）。
- `src/GoalPaint.cs`：GDI+ 工具箱（径向柔光、四角星、五角星、花、叶、月牙、爱心、像素块、点阵字、渐变字、辉光字、虚线椭圆、斜纹、圆角路径）。
- `src/GoalVariantStardust.cs`（05 星屑）、`GoalVariantGarden.cs`（01 花园绽放）、`GoalVariantRibbon.cs`（06 丝带礼物）、`GoalVariantPixel.cs`（07 像素）、`GoalVariantBrutal.cs`（08 新粗野）、`GoalVariantNeon.cs`（10 霓虹灯牌）。
- 每个版本都有展开卡 280×188 与收起卡 224×68 两套排版；文字/底色用 `CardPath` 裁在卡内，装饰越出卡框。
- `src/CelebrationOverlayForm.cs`：卡外出框层。四边各留 140 DIP 的透明分层窗，`WS_EX_TRANSPARENT | NOACTIVATE | TOOLWINDOW`，点击穿透、不抢焦点，跟着卡片移动 / 缩放 / 置顶，插在卡片上一层。

**③ 设置与菜单（`src/SettingsForm.cs` / `src/BubbleMenuForm.cs`）**
- 设置 → 外观 → 新增「目标动效」下拉（六版任选，默认 05 星屑）；「外观与提醒」卡片加高 190→224 DIP，配置备份卡顺延到 y=500。
- 右键胶囊「预览通知」从 6 类加到 7 类（多一个「目标达成」），面板加高 208→258 DIP。

**④ 顺手修的一个 DPI 问题（`src/Widget.cs`）**
- 卡片位图 `frame` 之前用系统默认 DPI，字号（pt）和几何（`S()`）换算依赖「屏幕 DPI 恰好等于 96×scale」；现在显式 `SetResolution(96×scale)`。生产环境等价，出图探针在任意 scale 下才和真实 DPI 一致（否则 2× 探针的字会小一号）。

**⑤ 验证**
- `.\test\build-tests.ps1`：**Test 664 / Check 414 全绿**（新增 15 条目标达成断言：六版注册、时间轴、静态帧、一天一次、提醒让路、六个版本都真的画了、收起卡、出框层有卡外像素）。
- `test\GoalShot.cs` 新探针：`GoalShot.exe <版本> <秒> [collapsed] [quiet] [scale]` 出卡面 PNG + 带 140 DIP 出框留白的整图，六版定格图已与 `design/shots/v4-stills/*.png` 对照；`test\GoalLive.cs` 真窗口截屏（验证出框透明窗的 z 序与合成）。
- `.\test\build-probes.ps1` 71 个探针入口全部编译通过。
- 性能：1.5× 下每帧 `PaintInside + PaintOutside` 耗时 01 6.7ms / 05 5.2ms / 06 6.4ms / 07 4.4ms / 08 2.9ms / 10 11.5ms（星云与霓虹的静态层都预烘成位图，每帧只贴图）。



> 2026-11-20 的「每天一次 NRE」修复已装机（未升版本号、未发 GitHub Release；发布与否等用户决定）。

### 2026-11-20 19:30 · 进度条光效重做：外发光平滑渐隐 + 前缘灯珠 + 流光平滑包络

用户反馈（原话）：**进度条的光效不够自然均匀，修复一下**。

**① 问题（`src/Widget.cs` `DrawProgress`）**
- 旧外发光是 2 圈平铺固定 alpha（16 / 32）的胶囊 halo：整块区域一个亮度、边界是一条硬边、垂直方向没有衰减；放大看像在卡片上贴了一层光膜，条子前缘还多出一截横向羽化尾巴。
- 旧流光是一条线性三段渐变（0 → 150 → 0）铺在 2×bandW 上：中心是三角尖，横向有硬折角，走起来像一条「白三角」而不是柔光。
- 旧渐变笔刷比条子宽时 GDI+ 线性渐变会在矩形外**平铺**：最后半小时的彩虹条，外发光左端会突然串成右端的粉色。

**② 修复**
- 外发光：改成 **7 层同色圆角描边**由内向外平滑渐隐（宽度 4.6h → 1.25h、alpha 4 → 33，累积 ≈37%，最外圈 ≈1.6% 看不出边）；颜色沿条子水平渐变（普通 / hot 同一套色标）；前缘叠一颗柔光**灯珠**（半径 3.2h、中心 alpha 40 / hot 60，画在条子下面），前缘不再一刀切。
- 渐变笔刷新增 `pad` 参数：把渐变矩形向左右扩、两端各复制一次端色「拍平」，GDI+ 不再平铺；热模式左端不再串粉色。
- 流动光带：改成 **11 段高斯型平滑包络**（峰值 alpha 132），横向没有三角硬折角；2.6s / 两端淡入淡出 / 减少动态或高对比度不画，行为不变。
- 条身填充与 hot 彩条共用 `BarGradient` 色标，光色和条色只有一处定义。

**③ 验证**
- `test/Check.cs` 新增 3 条像素断言：外发光由内向外单调平滑衰减（无硬边）、热模式左端不串粉色、流光横向无硬跳变；**Test 664 / Check 388 全绿**，`.\test\build-probes.ps1` **69/69 OK**。
- 出图对照（临时探针，未入库）：`test\BarGlowShot.cs`（展开 / 收起 × 普通 / hot × 2× 放大）、`FlowBandShot`（7 个相位的流光条）；展开卡、收起条、热模式彩虹都逐张看过。
- 已装机（`.\tools\install-dev.ps1`；版本仍 5.0.0，未升版本号、未发 GitHub Release）。

### 2026-11-20 15:40 · 修复每天一次「未将对象引用设置到对象的实例」+ 未处理异常落日志

用户反馈（原话）：**每天都会报一次错，如图，修复下**（.NET Framework 未处理异常对话框，正文「未将对象引用设置到对象的实例。」，可点「继续 / 退出」）。

**① 根因（`src/Widget.cs` 构造函数的参数捕获坑）**
- `WidgetForm` 内部构造函数参数名 `sync` 与字段 `this.sync` 同名；构造函数里注册的 1 秒 `tick` 匿名回调写的是 `sync.ResetAttendance()`，C# 名字解析优先捕获**构造参数**，不是字段。
- 生产路径 `new WidgetForm(store, settings)` → `this(store, settings, null)`，构造参数是 null；字段 `this.sync` 在 ctor 里被正常 new 出来，所以平时所有逻辑都正常，只有每天 00:00 跨天分支 `sync.ResetAttendance()` 对 null 调方法 → NRE → WinForms 弹「未处理异常」对话框（用户点「继续」后第二天再来一次；点「退出」时 Application.ExitInternal 会再抛 InvalidOperationException 把进程带走，所以事件日志里只看到那个二次异常）。
- 测试 / 探针都显式传了 engine，所以 664+385 条断言一直没覆盖到这条生产构造路径。

**② 修复**
- `Widget.cs`：内部构造函数参数改名 `engineOverride`；跨天分支显式 `this.sync.ResetAttendance()`；加注释说明为什么不能叫 `sync`，防止以后改回去。
- `src/Program.cs`：注册 `Application.ThreadException` + `AppDomain.UnhandledException` 兜底 —— 未处理异常把**完整堆栈**写进 `widget.log`（`未处理异常(UI 线程): …`），不再弹阻塞式异常对话框；UI 线程异常记完继续跑，下一个 tick 还能恢复。
- `test/Check.cs`：新增回归用例「跨天 tick 不抛异常」（构造生产路径 WidgetForm → `lastDay` 拨回昨天 → 反射触发 `Timer.OnTick`）；同时修掉一条**测试隔离**问题：测试开始/主题文件用例结束都把主题目录指到空临时目录并 `Themes.Reload()`，不再读本机 `%APPDATA%\WorkCountdown\themes` 的 6 个自建主题（否则色卡/滚动/条数断言会从 39 变 45 而误红）。

**③ 验证**
- 复现：`test\visual\v50\_probe\DailyTickProbe4.cs`（gitignore 内的一次性探针）修复前必现 `NullReferenceException` @ `Widget.cs:258`，修复后打印 `NO EXCEPTION`。
- `.\build.ps1` 通过（FileVersion 仍 5.0.0.0，未升版本）；`.\test\build-tests.ps1`：**Test 664 / Check 385 全绿**（Check 384 → +1 跨天回归；顺带修掉 2 条本机用户主题导致的隔离误红）；`.\test\build-probes.ps1` **69/69 OK**。
- 装机：`.\tools\install-dev.ps1`（替换 `%LOCALAPPDATA%\Programs\WorkCountdown` 并重启），用户真实配置 / 6 个自建主题文件未被改动。

### 2026-11-17 20:30 · v5.0.0 外观与主题重构：只保留默认风格 + 主题文件化 + 设计规范文档

用户要求（原话整理）：继续工具箱开发；**完全重构外观和主题**；**界面风格仅保留默认**；对当前默认 UI 的所有界面设计规范做总结、输出一份可以交接的设计规范文档；**把主题单独保存为一个文件，新主题可以直接以文件形式导入**；完成后更新 release 版本。

**① 界面风格只保留默认（`src/Skins.cs` 删除、六套皮肤下线）**
- 删除 `SkinDef` / `Skins` / `SkinPicker` 与外观页「界面风格」卡；`UiSettings.skin` 字段移除，旧配置多出来的 `skin` JSON 字段直接忽略，老用户升级后统一用默认风格，不会换脸。
- `Widget.cs` / `NotePanelForm.cs` / `BubbleMenuForm.cs` / `Frost.cs` / `CardGlowForm.cs` / `ScreenReminderForm.cs` / `SettingsForm.cs` 里所有皮肤分支（5 种进度条画法、轮廓辉光、顶部高光、纸纹、螺丝、霓虹描边、数字发光、headingFont、hairline 卡片、朱砂印章）全部删除，只保留默认画法：卡片圆角 14/18、设置窗口 12、色卡 10、胶囊 20、小纸条 18，磨砂玻璃只由 `ui.bgStyle=="glass"` 决定。
- **默认外观逐像素不变**：用 git worktree 拉 v4.1.0 源码编「改前」exe、当前源码编「改后」exe，同探针冻结倒计时文本与流光相位后逐像素 diff —— 卡片展开/收起 @1x/@1.5x、小纸条抽屉/双栏、右键胶囊收起/主题面板、设置窗考勤页全部 **0 像素差**；只有外观页因为按计划删掉「界面风格」卡、主题卡上移而不同。

**② 主题文件化（`src/ThemeFiles.cs` 新增 / `src/Models.cs` / `src/SettingsStore.cs`）**
- 用户主题不再存在 `settings.json` 里：**一个主题一个文件** `%APPDATA%\WorkCountdown\themes\<id>.theme.json`（便携模式 `exe\data\themes\`），schema=1、app=WorkCountdown、9 个 colors 键（accent / success / bgTop / bgBottom / track / textMain / textMuted / textDim / edge），颜色 `#RRGGBB` 或 `#AARRGGBB`（edge alpha 保真），UTF-8 写无 BOM、读兼容 BOM。
- 新 API：`ThemeFiles.LoadAll / TryRead / TrySave（path 空 = 存主题目录）/ TryExport / TryImport（复制进目录、id 与文件名自动去重）/ TryDelete / NewId / Duplicate / MigrateLegacy / TryParseColor / ColorText`；`Themes` 改成文件注册表（`BuiltIn 39 + UserThemes`、`Reload`、`IsUser`、`Get` 未知回退 `midnight`），删除 `SetCustom / IsCustom`。
- 外观页「主题配色」卡底部新增 5 个入口：**＋ 新建主题 / 编辑 / 导入主题… / 导出当前 / 删除**；编辑与删除只对用户主题可用（内置主题置灰），导入走 OpenFileDialog（`*.theme.json;*.json`）、导出走 SaveFileDialog（默认 `<主题名>.theme.json`），失败弹 MessageBox 显示可读原因，删除当前主题回退「经典 · 午夜蓝」。
- 旧配置迁移：`settings.json` 的 `customThemes` 在首次 Load / Import 时一次性写成主题文件并清空（幂等；同 id 已有文件跳过、撞内置 id 加 `-2`；失败保留旧字段下次重试）；`SettingsApplyPlan` 不再把 customThemes 计入配置 diff。
- 内置 39 套主题配色与 `Mix / Alpha / Hex` 语义和 v4.1.0 **逐字节一致**（175 组工具函数用例 + 39×10 色值 dump 对比）。

**③ 设计规范文档（`docs/DESIGN-SPEC.md` 新增，1415 行）**
- 覆盖：设计原则、主题 9 色键与 39 套内置主题清单、字体/字号/间距/圆角/描边/玻璃/光效/动效令牌、全部界面几何（收起卡 224×68、展开卡 280×164/188、工资面板、小纸条 A/C、右键胶囊 6×124×40、设置窗 690×640 七页、首次引导、托盘菜单、对话框）、组件与状态表、动效时间轴（55ms 错峰 / 5s 未读角闪 420ms / 2.6s 流光 / 警戒带 2.33s / 工资 18fps 等）、主题文件 schema 与导入导出规则、可访问性、44 个「文件:行 + 函数名」源码映射、9 节验收清单、已知限制与改进项。

**④ 版本 / 测试 / 文档 / 发版**
- 版本 4.1.0 → **5.0.0**：`src/Models.cs`（`AppInfo.Version`）、`src/AssemblyInfo.cs`（5.0.0.0）、`package.ps1` / `tools/release.ps1` 默认版本、`README.md`、`src/UpdateChangelog.cs`（新增 5.0.0 条目）、设计规范文档标题。
- `.\test\build-tests.ps1`：**Test 664 / Check 384 全绿**（v4.1.0 基线 636 / 384；皮肤断言删除、主题文件新增 28 条 Test、Check 换成「外观页只有默认风格 + 主题文件全链」断言）；`.\test\build-probes.ps1` **69/69 OK**（3 个皮肤专用探针随皮肤一起删除，其余探针改用主题文件 API）。
- `README.md` 外观与主题 / 设置窗口 / 项目结构 / 版本与发版示例全部改 v5 口径（界面风格整节删除，新增「主题文件（v5.0.0）」与「默认界面风格（v5.0.0）」）；`package.ps1` 内嵌「使用说明.txt」同步；一图说明书删除第 06 节六套皮肤、换成 39 套主题 + 主题文件说明并重出（**2400×9927，3,024 KB**）。
- 发版：`.\package.ps1` 一条命令（build → zip → commit → push → tag → GitHub Release 双资产：`WorkCountdown-v5.0.0.zip` 2906.5 KB + `WorkCountdown.exe` 490 KB），Release id 448605714；装机 `FileVersion 5.0.0.0` / PID 37952（20:33:14）；更新链路实测：当前 5.0.0 / 最新 5.0.0 / `asset=WorkCountdown.exe` / `IsNewer=false`。

**改动文件（本轮）**
| 文件 | 改了什么 |
| --- | --- |
| `src/Skins.cs` | 删除（六套皮肤模型层下线） |
| `src/ThemeFiles.cs` | 新增：主题文件格式、读写校验、导入导出删除、旧 customThemes 迁移、id/文件名去重 |
| `src/Models.cs` | `UiSettings.skin` 删除；`ThemeDef` 加 author/description/created/filePath/isUser；`Themes` 改文件注册表；`Mix/Alpha` 公开；版本 5.0.0 |
| `src/SettingsStore.cs` | 构造时 `ThemeFiles.Configure(Dir)`；Load/Import 迁移旧主题并 `Themes.Reload()` |
| `src/SettingsApplyPlan.cs` | 去掉 skin / customThemes diff |
| `src/Widget.cs` / `NotePanelForm.cs` / `BubbleMenuForm.cs` / `Frost.cs` / `CardGlowForm.cs` / `ScreenReminderForm.cs` | 删除全部分支，只留默认画法；主题面板改 ThemeFiles 文件 API |
| `src/SettingsForm.cs` | 删「界面风格」卡与 SkinPicker；外观页三卡新几何；主题文件 5 个入口 |
| `src/UpdateChangelog.cs` | 新增 5.0.0 一句话摘要 + 5 条要点 |
| `test/Test.cs` / `test/Check.cs` | 皮肤断言替换为主题文件与默认风格断言（Test 664 / Check 384） |
| `test/SkinCardShot.cs` / `SkinSettingsShot.cs` / `SkinNoteShot.cs` | 删除；其余探针改主题文件 API（69/69 OK） |
| `docs/DESIGN-SPEC.md` | 新增：默认 UI 设计规范交接文档（1415 行） |
| `README.md` / `CHANGELOG.md` / `design/manual-poster.html` / `manual-poster.png` / `package.ps1` / `tools/release.ps1` / `src/AssemblyInfo.cs` | v5.0.0 文档、版本、一图说明书 |

### 2026-11-17 14:30 · 小纸条通知：五种「左上角闪烁 + 未读常驻」HTML 设计稿（未改产品代码）

用户要求（原话）：**给小纸条通知做优化，用 HTML 渲染五种「卡片左上角通知闪烁光效 + 常驻通知效果」**。先出设计稿挑方案，挑完再进 C#。

**① 设计稿 `design/note-notify.html`（单文件，可离线打开）**
- 五种方案：**01 角光呼吸 / 02 斜扫光 / 03 涟漪 / 04 霓虹灯管 / 05 折角信（带未读数）**。每行同时画真实尺寸的收起 224×68、展开 280×188、以及 **2× 左上角特写**，并排对照「闪烁 / 常驻」两态；右栏写清闪烁时长、常驻表现、GDI+ 落地成本与时间轴。
- 可交互：皮肤切「报春·我的 / 无垠 / 云母 / 宣纸 / 霓虹」五套；状态切「循环演示 / 只看常驻 / 已读对照」；速度 0.5–2×；「选这个」标记 + `1`–`5` 快捷选择，`?pick=` 记在 URL。
- 出图用视图：`?view=bench`（五列并排，各自峰值/常驻，可出对照图）、`?view=zoom`（2× 角部对照）、`?view=loop`（出 GIF）、`?t=毫秒&freeze=1`（冻结任意时刻）。

**② 素材（`design/shots/`）**
- `note-notify-bench-flash.png` / `note-notify-bench-steady.png`：五列并排 · 闪烁峰值 / 常驻未读。
- `note-notify-zoom.png`：2× 角部对照（左闪烁、右常驻，含 v3.8.1 现状行）。
- `note-notify-sheet.png`：整页设计稿（1440×2671）。
- `note-notify-loop.gif`：5.2 秒循环动图（五张小卡同时演示，647 KB）。

**③ 实现规格 `design/note-notify-spec.md`（只读审计，未改源码）**
- 现状锚点：`DrawNoteCorner` 4099–4127（inset 1 DIP、r=13/17、ext 20 DIP、4 趟描边 + 白高光 + 64×64 柔光）、`DrawNoteRim` 4131–4148、`CornerFlashAlpha` 4060–4072（5000/420ms 两下）、`MaybeBlinkUnread` 4083–4093、`NoteRimActive` 4129（新闪光必须挂进来，否则 flowT 不重绘）。
- 关键结论：**收起态现在完全没有未读标记**（展开态只有平面图标右上 5×5 圆点）→ 常驻标记是本轮真正要补的；常驻动画 = 未读期间持续 18fps 整卡重绘（quiet / paper / instrument 平时完全空转），所以常驻优先做静态或「呼吸 2–3 轮后落静态」。
- 其它：卡外左上角只能走 `CardGlowForm`（四边各 56 DIP、30fps，成本中）；折角信在收起态应收 16–18 DIP、别压状态点；改常量/包络要同步 `test/Test.cs` 1087–1098、`test/Check.cs` 3674–3678、`CornerFlashShot.cs`、`FlashLiveProbe.cs`、`tools/flash-probe.ps1`。

**④ 验证**
- Chrome 无头逐张出图并看过：五套皮肤 × 三种状态（闪烁 / 常驻 / 已读）、整页 1440、2× 对照图、GIF 52 帧；已读态确认光效全隐、平面图标小点隐、卡片回到干净状态。
- **未改源码、未编译、未装机、未打包、未发版**（等用户挑方案/混搭后再实现）。

### 2026-11-17 22:20 · v4.1.0 更新记录可展开 / 本地打卡 / 循环日程

用户要求（原话整理）：① 更新记录每个版本要能一句话展现全部变化，现在看不到完整内容；② 右键触发上下班打卡无需绑定飞书，有飞书对话就走飞书，没有就手动记录上下班时间；③ 固定日程增加每小时 / 每 30 分钟 / 每两小时循环，仅在上班期间触发；④ 检查更新页要有下载读条，点击下载后气泡不要消失。完成后打包新版本并更新 Release。

**① 更新记录：一句话摘要 + 点开看完整内容（`src/UpdateChangelog.cs` / `src/BubbleMenuForm.cs`）**
- `ChangelogEntry` 增加 `Summary`：一条 24–180 字的一句话，覆盖该版本全部要点；8 条历史记录逐条重写，每条都有「摘要覆盖全部要点」的测试（26.12–26.19）。
- 「更新记录」每行显示 版本 + 日期 + 摘要（按宽度折行），点行展开/收起完整要点（同一时间只展开一条），默认展开最新一条；最新版本号用主题强调色；展开后行高、内容总高与滚动上限一起重算并 clamp。
- 更新面板额外高度 330 → 378 DIP（整颗 418），视口 110 → 152 DIP；按钮、发布页链接与列表不重叠。

**② 右键打卡不再依赖飞书（`src/Models.cs` / `src/Widget.cs`）**
- 新增 `ManualClock.ShouldUseLark`：有飞书对话（enabled 且 chatId 非空）才走飞书发「1」「2」；否则本地记录。
- 本地记录写到 `Settings.clockInLocal` / `clockOutLocal`（`yyyy-MM-dd HH:mm`），当天重复点用新时间覆盖，跨天自然失效；走 `SaveSettingsQuietly` 同一条安全写入，`WC_NO_SAVE` 下不落盘。
- `AttendanceSource.Resolve`：飞书 ok 快照 > 今天本地记录 > 按班次推算；卡片文案「今日 HH:mm 上班打卡（本地）」；工资面板也采信本地打卡（显式用户动作），飞书已接但无数据时仍沿用旧口径。
- 托盘菜单上下班项不再因没飞书而禁用，文案改为「记录本地上班/下班打卡」。

**③ 固定日程循环（`src/Models.cs` / `src/ReminderEngine.cs` / `src/SettingsForm.cs`）**
- `repeat` 新增 `every30` / `hourly` / `every2h`；`FixedSchedule.RepeatMinutes / IsRecurring / RepeatLabel` 支持新文案，`Normalize` 接受新值（非法值仍回退 daily，内置午休/晚休/下班强制 daily）。
- 触发窗口 = 工作日 `DayPlan.suggestStart` → `TargetEnd(suggestStart)`；从窗口起点按间隔生成发生点，起点不算、终点不含（09:00–18:00 + 每 30 分钟 = 09:30…17:30 共 17 次）；窗口外与休息日不触发。
- 引擎在「开始 → 结束 → 中途启动」之后、普通日程之前新增循环 pass；去重键 `fix:<id>:rep@yyyyMMddHHmm`，同一发生点只响一次；循环日程跳过「结束也提醒」「中途启动恢复」。
- 设置页：自定义日程「重复」下拉 6 项、内置三条仍 3 项；循环时开始/结束/结束提醒禁用并提示「只在工作日、上班期间按间隔提醒」。

**④ 下载读条留在气泡里（`src/BubbleMenuForm.cs`）**
- 「立即更新（全量）」不再关闭气泡：点击后当场开始下载，页内进度条与百分比实时刷新。
- 只有下载完成、按钮变成「立即重启并更新」时才关闭气泡并替换重启；下载中主按钮变成 busy 命中区，重复点击不重复下载；失败在页面显示原因。

**⑤ 测试 / 构建 / 探针 / 版本**
- `.\test\build-tests.ps1`：**Test 636 / Check 384 全绿**（v4.0.0 收尾时 575/369；本轮新增 61 / 15）。
- `.\build.ps1` 通过；`.\test\build-probes.ps1` **72/72 OK**；`dist\WorkCountdown.exe` FileVersion = **4.1.0.0**。
- 版本 4.0.0 → **4.1.0**：`AppInfo.Version`、`AssemblyInfo`、`package.ps1` / `tools\release.ps1` 默认版本、README；本文件新增本小节。
- 兼容约定未变：`WorkCountdown.exe`、`%APPDATA%\WorkCountdown`、便携 `portable.txt` + `data\`、旧配置字段与迁移语义；旧配置没有 `clockInLocal` / `clockOutLocal` 时按空处理、行为不变。

### 2026-11-16 20:30 · v4.0.0 深模块重构收尾 + 检查更新页变更记录

用户要求：检查更新页展示变更记录，**每个大版本迭代都要记录**；同时准备 4.0.0 发版内容（打包 / 发布由 Lead 执行，本次没有跑 `package.ps1` / `tools\release.ps1`）。

**① 深模块重构（工单 #2–#6）**
- 提醒决策集中到 `src/ReminderEngine.cs`：`Advance(settings, snapshot, now, signals)` 接收显式时间与业务输入、返回有序决定，`Dismiss` 只改模块状态；窗口只把决定映射成展示（`Widget.ApplyReminderDecision`），不再自己拼「这条提醒会不会响」。
- 同步生命周期与日历缓存集中到 `src/SyncEngine.cs`：每份日历独立缓存，请求按 `attendance` / `lark-calendar` / `outlook` 三个范围各自维护代次，过期结果不发布；只改一个范围的配置不再取消其它范围的在途结果（#5 AC3）。
- 配置保存结果可见（#4）：`SettingsStore.Save` 返回成功 / 失败，`SettingsCommitCoordinator` 只在保存成功后应用变化；保存失败保留旧配置与待修改内容，界面显示失败原因。原子提交改用同卷 `MoveFileEx`，兼容便携盘。
- 按配置实际变化应用设置（#5）：`SettingsChangePlanner` 纯比较，`SettingsApplyCoordinator` 只调用有变化的副作用；相同配置重复应用零副作用，外观 / 字体 / 面板 / 同步各自隔离。
- 深模块归属整理（#6）：删除 8 处确认的浅接口 / 转发（`ReminderFeedback`、`SyncSnapshot.AttendanceError`、`OutlookSettings.CachedCount` 等），新增 `NoteRelay.AcceptPublish` seam，9 条旧提醒断言改由 `ReminderEngine.Advance` 覆盖；倒计时 / 午休 / 调休 / 工资样例输出整理前后逐字节一致。

**② 检查更新页新增「更新记录」（`src/UpdateChangelog.cs`（新）/ `src/BubbleMenuForm.cs` / `build.ps1`）**
- `UpdateChangelog.Entries` 按大版本从新到旧记录 4.0.0 / 3.8 / 3.7 / 3.6 / 3.5 / 3.4 / 3.3 / 3.2；同一大版本下的补丁版本（3.3.1 / 3.3.2 / 3.8.1 等）并入所属大版本，不单列；`Latest` 恒为当前版本。
- 「检查更新」面板底部新增「更新记录」：版本号 + 日期 + 一句话标题，最新一条用主题强调色；一屏 5 行、滚轮看更早，新增独立的 `changelogScroll`（和主题列表滚动互不影响），滚动夹在 `0..max`。
- 面板长开高度 216 → **330 DIP**（整颗 40 + 330 = 370）：按钮 / 发布页链接与列表不重叠，下载进度条和七种状态（检查中 / 下载中 / 已最新 / 有新版 / 下载完成 / 失败等）的文案与行为不变。
- 新增测试：`test/Test.cs` +10 条（非空、从新到旧、版本唯一、Latest、标题 / 要点 / 日期 / 版本号格式、4.0.0 与 3.2–3.8 齐全、4.0.0 内容）；`test/Check.cs` +5 条（卡片高度、默认 5 行、滚轮 ±1、clamp、离屏像素换行），并把旧几何断言 216 / 256 更新为 330 / 370。

**③ 测试 / 构建 / 探针**
- `.\test\build-tests.ps1`：**Test 566 / Check 355 全绿**（重构基线 556 / 350，本轮 +10 / +5）。
- `.\build.ps1` 通过；`dist\WorkCountdown.exe` 的 FileVersion = **4.0.0.0**（`(Get-Item dist\WorkCountdown.exe).VersionInfo.FileVersion` 实测）。
- `.\test\build-probes.ps1`：**72 个入口 / 72 OK / 0 FAIL**（与重构基线一致）。

**④ 版本 / 文档 / 兼容**
- 版本 3.8.1 → **4.0.0**：`src/Models.cs`（`AppInfo.Version`）、`src/AssemblyInfo.cs`（4.0.0.0）、`package.ps1` 默认 `-Version`、`tools/release.ps1` 默认 `-Version`、`README.md` 当前版本 / 在线更新 / 发版示例；本文件新增本小节。
- **兼容约定未变**：`WorkCountdown.exe` 文件名、`%APPDATA%\WorkCountdown` 配置目录、`%LOCALAPPDATA%\Programs\WorkCountdown` 安装目录、注册表 Run 项名、命名空间 / 类名、`work-countdown` 目录名全部保持原样；老配置 / 老快捷方式不受影响。
- 本轮只准备发版内容：**没有打包、没有发布、没有 push**；zip / 一图说明书仍由 Lead 在发版时重出。

### 2026-11-16 15:40 · v3.8.1 群聊历史最后一行被裁 + 未读左上角每 5 秒快闪两下

用户反馈（原话）：「群聊最下面一条还看不见啊」「而且未读通知的闪烁光效没了，需要未读时大小卡片左上角每五秒快闪两下」。

**① 修复：群聊历史页最下面一条被输入框裁掉（`src/NotePanelForm.cs`）**
- 根因：抽屉式里「对话码」对话在正文顶部多画一行「名字 + 对话码」并 `top += 22`；历史页 476 高时第 8 行正好被顶到输入框下面 8 DIP（1:1 对话没有这一行所以正常）——v3.8.0 修的淡入停表是另一个问题，群聊还叠了这个裁切。
- 修法：历史态不再单独画名字行，把「压测群 · 对话码 MIKFU · 」并进历史标题（`histPrefix`，超宽用 `Fit` 截断）；正文只占一行标题，8 行最后一行完整落在输入框上方。聊天态保持原样（名字行 + 两条气泡仍在输入框上方）。
- 验收：新增 `HistoryRowsTopPx / HistoryRowsBottomPx / BodyBottomPx / ChatBubblesBottomPx` 四个几何接口，Check 断言「群聊历史 8 行不超出正文底边」「聊天态两条气泡也不超出」「标题并进第一行」。

**② 未读：大小卡片左上角每 5 秒快闪两下（`src/Widget.cs`）**
- 旧方案为什么像「没了」：未读时沿整圈边框每 5 秒轻闪，原来是按 `Environment.TickCount % 5000` 在绘制里算的，只有刚好重画到那 600ms 窗口才看得见——实际上每秒才重画一次，基本只闪 1 帧，肉眼等于没有。
- 新方案：
  - 1 秒的 `tick` 里 `MaybeBlinkUnread()` 每 5 秒触发一次（`NoteBlinkIntervalMs = 5000`），记 `noteBlinkAt`；
  - `flowT`（55ms）在 `NoteRimActive()` 为真时持续重画，所以整轮 420ms 里都有帧；
  - 包络 `CornerFlashAlpha(elapsed)`：0–150ms 第一下、250–400ms 第二下，中间有暗隙（`Math.Sin` 快进快出）；
  - 画法 `DrawNoteCorner`：沿卡片左上圆角一段亮带（顶部/左侧各延伸 ~20 DIP）+ 角上一团 accent 柔光，圆角跟着皮肤走；**收起 224×68 和展开 280×188 都有**；
  - 触发时机：收到新纸条时**立即**闪一轮（同时保留原来整圈边框连闪 2 次），之后未读期间每 5 秒一轮；点开读完（未读数归 0）自动停；
  - 「减少动态效果」/ 高对比度下不闪（沿用旧规则）。
- 旧的「每 5 秒整圈轻闪」分支已移除，整圈闪光只保留在「收到那一刻」。

**③ 测试 / 探针**
- `test/Test.cs`：+9 条角闪包络（5 秒间隔、420ms 两下、第一下峰值、暗隙、第二下、420ms 后灭、负数/超时）。
- `test/Check.cs`：+4 条（群聊历史 8 行 / 聊天两条气泡不裁切、标题并进第一行、角闪常量与包络）。
- 结果：**Test 344 / Check 330 全绿**（v3.8.0 是 335 / 326）。
- 新探针：`test/CornerFlashShot.cs`（六帧离屏渲染对照：展开/收起的 40/120/200/300/380/600ms）、`test/FlashLiveProbe.cs`（真 WidgetForm + 消息循环，打印 `noteBlinkAt`/alpha 序列，验证 1 秒 tick 真的每 5 秒调度）、`test/note-history-shot.ps1`（真机历史页截图）、`tools/flash-probe.ps1`（真机连拍卡片帧）。
- 真机/离屏证据：`test\visual\skins\sheet-cornerflash.png`（两下快闪的帧对照）、`test\visual\real-flash\live-0048.png`（真 WidgetForm 消息循环下左上角亮带）；群聊历史 8 行图 `test\visual\real-note\history-MIKFU.png`（合成 16 条）。

**④ 版本 / 打包 / 发布**
- 版本 3.8.0 → **3.8.1**：`src/Models.cs`（AppInfo.Version）、`src/AssemblyInfo.cs`、`package.ps1` 默认 `-Version`、`README.md` 顶部、`design/manual-poster.html` 版本/页脚。
- 一图说明书同步「没读时左上角每 5 秒快闪两下」并重出：**2400×11413（4,510,398 B）**。
- **打包**：`dist\上班工具箱-v3.8.1.zip`（**4,189,060 B / 4090.9 KB**）：`WorkCountdown.exe`（455,680 B / FileVersion 3.8.1.0）、一图说明书、使用说明、安装脚本。
- **发布**：commit `bc6df7a`（15 文件）→ push main + tag `v3.8.1` → GitHub Release **https://github.com/ocezeus/vibeZheyikuai/releases/tag/v3.8.1**（id 446721886），两个资产：`WorkCountdown-v3.8.1.zip`（4090.9 KB）+ `WorkCountdown.exe`（445 KB）；`package.ps1` 一条命令跑完。
- **装机**：`.\tools\install-dev.ps1` → **FileVersion 3.8.1.0，PID 45184（15:28）**；装机后把 `ui.skin` 恢复成用户此前选的「无垠（quiet）」并重启（PID 46104 / 15:28:53）。
- **更新链路**：`test\UpdateProbe.exe` → 当前 3.8.1 / 最新 3.8.1 / `IsNewer=false`（已是最新）。匿名 API 仍被限流（HTML 兜底只有版本号），带 token 的 Release API 已确认双资产齐全。

### 2026-11-16 15:05 · v3.8.0 小纸条：修「最新一条不显示」+ 保留 16 条 / 一屏 8 条滚动

用户反馈两条（原话）：
1. 小纸条最新一条聊天不显示；
2. 群聊对话增加保留到 16 条记录，一屏显示 8，剩下的鼠标滚动。

**① 修复：历史页最后一行（最新一条）半透明 / 像没显示（`src/NotePanelForm.cs`）**
- 根因：历史页 8 行是按 45ms 一行错峰淡入的，最后一行要 ~535ms 才到全不透明；但 `StepAnim` 统一在 `stateAt + 420ms` 就停掉动画，最后一次重画时最后一行只有约 40% 不透明度；之后面板不再重画，看着就像「最新一条不显示」（晃一下鼠标 / 再进一次才出来）。
- 修法：新增 `historySettleMs`（历史态 760ms / 其它 420ms），`SetState` 里按目标状态写，`StepAnim` 用它判断停表。断言：历史态 760、聊天态 420。

**② 改进：每个对话保留 16 条，历史页一屏 8 条、滚轮往上翻（`src/Models.cs` + `src/NotePanelForm.cs`）**
- 模型：`NoteSettings.MaxMessages` 8 → **16**；新增 `NoteSettings.HistoryRows = 8`（一屏条数）。
- 历史页：固定显示最后 8 条；`historyScroll`（0 = 最新一屏）记录往上翻了 N 条；滚轮在历史态优先翻历史、到头才退回对话列表滚动；右侧画细滚动条；标题按状态显示「最近 16 条 · 滚轮看更早」/「往上翻了 N 条 · 滚轮继续 / 翻到底看最新」/「最近 N 条」。
- 进对话、重新进历史页、发完一条消息都自动回到最新一屏；新消息到达时若正翻着旧的，位置保持不动。
- 给探针/测试留的接口：`HistoryScroll` / `ScrollHistory(int)` / `HistoryMaxScroll()` / `historySettleMs`。

**测试 / 探针**
- `test/Test.cs`：保留条数 8 → 16（20 条消息留 16、首条「消息4」、末条「消息19」）+ `HistoryRows == 8`。
- `test/Check.cs`：新增 10 条（16 条上限、一屏 8、滚动 0 起步、max=8、±1 翻动、两端夹紧不重复触发、重进历史回到 0、历史态 760ms / 聊天态 420ms）。
- 结果：**Test 335 / Check 326 全绿**（v3.7.0 是 334 / 316）。
- 新探针：`test/NoteRealShot.cs`（真实配置 / 合成 16 条离屏渲染历史页 + 滚动）、`test/note-history-shot.ps1`（真机：展开卡片 → 开小纸条 → 点对话 → 点输入框长高 → 截最新一屏 / 滚轮翻页）。
- 真机验证（装机 3.8.0 后）：`test\visual\real-note-live\panel-history-newest.png` 8 行全显示、最新一条「左右分裂是啥」在最后一行可见；合成 16 条的离屏图 `test\visual\real-note\history-{latest,oldest}-11111.png` 滚动条定位正确。

**版本 / 打包 / 发布**
- 版本号 3.7.0 → **3.8.0**：`src/Models.cs`（AppInfo.Version）、`src/AssemblyInfo.cs`、`package.ps1` 默认 `-Version`、`README.md` 顶部、`design/manual-poster.html` 版本 / 页脚。
- 一图说明书同步「8 条 → 最多 16 条 / 一屏 8 条可滚动」并重出：**2400×11386（4,501,016 B）**。
- **打包**：`dist\上班工具箱-v3.8.0.zip`（**4,176,051 B / 4078.2 KB**）：`WorkCountdown.exe`（453,632 B / FileVersion 3.8.0.0）、一图说明书、使用说明、安装脚本。
- **发布**：commit `604f053`（12 文件）→ push main + tag `v3.8.0` → GitHub Release **https://github.com/ocezeus/vibeZheyikuai/releases/tag/v3.8.0**（id 446701944），两个资产：`WorkCountdown-v3.8.0.zip`（4078.2 KB）+ `WorkCountdown.exe`（443 KB）；`package.ps1` 这次**一条命令跑完全流程**（上一版修的 stderr 假失败没再复现）。
- **装机**：`.\tools\install-dev.ps1` → **FileVersion 3.8.0.0，PID 37360（14:58）**；装机后用 `test\note-history-shot.ps1` 真机点开历史页：8 行全部显示、最新一条在最后一行、标题「最近 8 条」；合成 16 条的离屏图验证滚动条定位。
- **更新链路**：`test\UpdateProbe.exe` → 当前 3.8.0 / 最新 3.8.0 / `IsNewer=false`（已是最新）。注：这次匿名 GitHub API 正好被 60 次/小时限流，探针走了 HTML 兜底只拿到版本号、asset 为空；带 token 的 Release API 已确认双资产都在（zip 4078.2 KB + exe 443 KB）。限流只影响「全量更新」按钮在那一刻退化成「打开发布页」，不影响判断「有新版本 / 已是最新」。
### 2026-11-16 · v3.7.0 六套整体界面主题（默认 + 无垠/云母/宣纸/仪表/霓虹）

用户从 `design/theme-packs/` 的 5 套方向稿里选定后，要求做成**能切换的整体界面主题**。落实为 **6 套「界面风格」**：默认（保留原来的 39 套配色主题 + 背景风格）+ 无垠 Quiet / 云母 Mica / 宣纸 Ink / 仪表 Instrument / 霓虹 Neon，在 **设置 →「外观」→「界面风格」** 切换；换的不只是配色，卡片 / 设置窗口 / 小纸条 / 右键胶囊 / 提醒整套一起换。

**① 皮肤引擎（`src/Skins.cs`（新）/ `src/Models.cs`）**
- `SkinDef` 定义每套皮肤：配色（windowBg / windowInk / cardBg / cardEdge / rail / panel / bubble…）、圆角（卡片收起 / 展开 / 小纸条 / 胶囊）、描边 + 顶部高光、进度条画法（原有 / Hairline / Pill / Brush / Segmented / Neon 五种）、数字发光、标题字体，以及玻璃 / 纸纹 / 螺丝 / 霓虹描边 / 朱砂印章 / 无垠 hairline 等令牌。
- `Skins.Current(ui)` / `Skins.ResolveTheme(ui)` / `Skins.UsesGlass(ui)` / `Skins.CardBorderColor` / `Skins.GlowColor`：默认皮肤全部回落到 v3.6 的原取值，五套皮肤返回自带配色。
- `UiSettings.skin`（默认 `"default"`；`Normalize()` 里 null / 空 / 未知 / 大小写错一律归 default，老配置零迁移）。

**② 各窗体换肤（默认皮肤逐像素不变）**
- `src/Widget.cs`：卡片圆角、描边、顶部高光、5 种进度条、数字发光、卡片外光色、仪表螺丝全部走 skin；默认皮肤的现有画法一行没改。
- `src/CardGlowForm.cs`：卡片外柔光 / 扫边颜色改取 `Skins.GlowColor`。
- `src/SettingsForm.cs`：设置窗口从顶部七标签改成**左栏导航 + 内容卡片**（690×640 DIP，七项不变）；外观页新增「界面风格」卡（6 块，点一下立即预览，保存写 `ui.skin`）；换肤后控件树 / 自绘卡片 / 色卡统一刷新；非默认皮肤时 39 套主题色卡置灰 + 提示「该风格自带配色，切回《默认》可选 39 套」；宣纸朱砂印章、仪表螺丝、无垠细线卡等细节。
- `src/NotePanelForm.cs` / `src/BubbleMenuForm.cs`：小纸条面板（气泡 / 输入框 / 昵称胶囊 / 圆角 / 字体）和右键胶囊（124×40 + 246 面板尺寸不变，只换配色 / 圆角 / 字体）跟着皮肤；云母仍走磨砂玻璃。
- `src/Frost.cs`：`Frost.On` 改由 `Skins.UsesGlass(ui)` 驱动；新增 `PaintPaperGrain`（宣纸颗粒，复用噪点 tile）。
- `build.ps1`：编译列表加 `src/Skins.cs`。
- 版本：`src/Models.cs`（AppInfo.Version）/ `src/AssemblyInfo.cs` / `package.ps1` 默认版本 / README 顶部 → **3.7.0**。

**③ 测试与探针**
- `test/Test.cs` / `test/Check.cs`：新增六套皮肤断言（皮肤表 / Normalize / 序列化往返 / ResolveTheme / UsesGlass / 形态令牌 / 默认皮肤回落 / 设置窗口左栏布局 / 色卡置灰提示 / 保存字段 / 小纸条与胶囊换肤），两套全绿：Test 334 / Check 316（原 299 / 299，新增 35 + 17 条，全部 ALL PASS）。
- 新增探针：`test/SkinCardShot.cs`（六套卡片并排 `visual/skins/sheet-expanded.png`、收起态 `sheet-collapsed.png`、工资、提醒；默认皮肤与 v3.6 基线逐像素比）、`test/SkinSettingsShot.cs`（六套设置页 `settings-*.png` + 切肤联动自检）、`test/SkinNoteShot.cs`（小纸条 / 胶囊六套 `visual/skins/after/`）。

**④ 验证**
- 默认皮肤**逐像素比对**：与 v3.6 基线 16 张探针图，11 张 0 像素差、5 张仅 1 像素差（倒计时秒位 / 输入光标相位），等于没变。
- 六套卡片并排（1820×254）、六套设置页（1041×1000）、小纸条 / 胶囊六套并排全部出图并逐张看过版式。
- 两套测试全绿：Test 334 / Check 316。
- 一图说明书新增第 06 节「界面风格 · 六套」并重出 `manual-poster.png`（2400×11386；版本 v3.7.0 / 页脚 2026-11-16）。
- 文档：README 新增「## 界面风格（v3.7.0，六套）」一节、设置窗口改左栏导航描述、更新一图说明书尺寸与测试条数；`package.ps1`「使用说明」补一句界面风格。

**⑤ 修复**
- `UiSettings.skin` 归一化：老配置 / 手改配置里为空、未知、大小写错、带空白的 `skin` 值，会在 `Settings.Normalize()` 里规范成合法的小写 id（`Skins.Get` 先 `Trim()` 再忽略大小写匹配，未命中回退 `default`），避免坏值落盘；断言覆盖 null / 空串 / 未知 / 大小写错 / 首尾空格 / 六个合法 id 往返。

**⑥ 打包 / 发布 / 装机**
- **打包**：`dist\上班工具箱-v3.7.0.zip`（4,158,566 B / 4061.1 KB）：`WorkCountdown.exe`（452,608 B / FileVersion 3.7.0.0）、`一图说明书.png`（2400×11386）、`使用说明.txt`、`install.ps1` / `uninstall.ps1`、`安装.cmd` / `卸载.cmd`、`fonts\`。
- **发布**：commit `e6f773b`（50 文件，+6318/−377）→ push `origin main` + tag `v3.7.0` → GitHub Release **https://github.com/ocezeus/vibeZheyikuai/releases/tag/v3.7.0**（id 446683706），两个资产：`WorkCountdown-v3.7.0.zip`（4061.1 KB）+ `WorkCountdown.exe`（442 KB）。
- **装机**：`.\tools\install-dev.ps1` → **FileVersion 3.7.0.0，PID 9528（14:27）**；装机后把配置里 `ui.skin` 依次改成 paper / neon / instrument 重启并真机截图（`test\visual\real\v370-*-expanded.png`），确认五套皮肤在真分层窗上生效；随后已把配置还原成发版前那份（无 `skin` 字段 → 默认皮肤）。
- **更新链路实测**：新增 `test/UpdateProbe.cs`（发布后跑）→ `UpdateService.Check()` 拿到最新 `v3.7.0` / `WorkCountdown.exe`（452,608 B）/ 直链正确，`IsNewer("3.7.0","3.7.0") = false`（已经是最新）。「检查更新」全链路可用。
- **发版脚本两个坑（本轮踩到并修掉）**：
  1. `tools\release.ps1` 的 `Invoke-Git` 直接 `& git ...`，git 的 warning（如 `LF will be replaced by CRLF`）在 `$ErrorActionPreference='Stop'` 下被当成异常，发布在 `git add -A` 一步假失败（改动已 stage、没 commit）。修法：git 调用统一 `2>&1 | ForEach-Object { "$_" }` 并临时 `Continue`，退出码仍由 `$LASTEXITCODE` 检查。
  2. `package.ps1` 里 `& powershell ... release.ps1` 同样会被子进程 stderr 打断：改成临时 `Continue` + 只认 `$exitCode`；`.gitignore` 行尾统一 CRLF（消除那条 warning 源头）；`package.ps1` 补回 UTF-8 **BOM**（`write` 工具会掉 BOM 的历史坑）。

### 2026-11-16 13:15 · 主题方向稿：5 套整体界面皮肤（设计稿，源码 0 改动）

用户原话：「继续工具箱开发，基于已有的功能，开发更换主题功能；渲染五个主题，用html呈现，我挑选一下」；
确认范围＝**「5 个版本的整体工具箱界面（含卡片 + 设置页 + 小纸条）重设计」**，先出可交互 HTML 让用户挑，挑完再实现。

- 新增 `design\theme-packs\`（全部是新文件，未碰 `src\`）：
  - `index.html` + `packs.css` + `themes.css` + `packs.js`：可交互预览页，顶部五个标签 / `←→` 切换 / 底部「收起态并排」可点；`#paper` 等 hash 直达；`?only=stage` 只截桌面场景。
  - `palettes.js`：39 套内置主题真实配色（从 `design\theme-cards.html` 的 `THEMES` JSON 提取，与 `src\Models.cs` 同源）。
  - `ui-spec.md`（762 行）：现有 v3.6 界面几何 / 字号 / 颜色的 brief，含 9 条「源码里发现、README 没写」的细节（图标顺序 ✈ ¥ ⚙ ↻ ›、设置页主题网格 10×4、提醒扩散已迁到日程页、文字混色公式、设置页真实裁切等）。
  - `render.ps1`（整页 1.25x → `shots\final\`）、`compose.ps1`（场景 → `shots\stage-*.png` + `shots\theme-compare.png` 2×3 对比图）。
  - `README.md`：怎么打开 / 文件说明 / 五套定位 / 出图命令 / 待确认项。
- 五套方向（都画了卡片 + 设置窗口 + 小纸条 + 右键胶囊四块）：01 无垠 Quiet（近黑 + 1px 细线 + 等宽数字，成本低）、02 云母 Mica（磨砂玻璃全套，成本中，`Frost.cs` 已有基础）、03 宣纸 Ink（浅色 + 宋体 + 朱砂印章，成本中）、04 仪表 Instrument（金属 + 琥珀数码 + 24 格分刻 + 螺丝，成本中高）、05 霓虹 Neon（品红 × 青辉光 + 网格，成本高）。
- 五套共用**同一个新结构**：设置窗口从顶部七标签改成左栏导航 + 内容卡片（680×720，现在是 524×640）；卡片 224×68 / 280×188、小纸条 392×282、胶囊 124×40 + 246 长开面板都不变，换的只是皮肤。
- 验证：Chrome 无头出图 5 套 × 2 种（整页 1.25x / 场景 1:1），`theme-compare.png` 1298×1217；`#paper` 等 hash 直达、切标签、色卡填充、时钟均正常；页面无外部依赖，`file://` 双击即可打开。
- 源码 / 版本 / 装机：**0 改动**；版本仍 v3.6.0；未打包、未装机、未动一图说明书。
- 下一步：等用户挑 01–05（或组合），再按选中皮肤改 `Widget.cs` / `SettingsForm.cs` / `NotePanelForm.cs` / `BubbleMenuForm.cs`，跑两套测试 + 装机。
### 2026-11-13 18:40 · 发版 v3.6.0（磨砂玻璃 / 卡片页昵称 / 两排联系人 / 预览通知 / 检查更新 + 自动发版）

用户 5 条需求（原话）：
1. 主题背景增加磨砂玻璃风格；
2. 昵称可以直接在卡片页设置，添加对话旁边，双击设置；
3. 小纸条抽屉页联系人可以显示两行；
4. 右键气泡增加一个按钮，预览通知，点击后可以选择预览的通知类型；
5. 右键气泡增加一个按钮，检查更新，同步完成软件更新功能，全量更新；如果需要上传到 github，则每次打包后需要自动更新 github 代码，发布最新 release。

**① 主题背景 · 磨砂玻璃（`src/Models.cs` / `src/Frost.cs`（新）/ `src/Widget.cs` / `src/NotePanelForm.cs` / `src/BubbleMenuForm.cs` / `src/SettingsForm.cs`）**
- 模型：`UiSettings.bgStyle`（`"solid"` 默认 / `"glass"`），`Normalize()` 里非 glass 一律归 solid（老配置零迁移）。
- 新增 `src/Frost.cs`：`Frost.On(ui)` / `Frost.PaintSurface(g, path, bounds, theme, alpha, strength)`。做法是**半透明主题底色 + 两团柔光雾气 + 模糊过的磨砂颗粒（128×128 tile 缓存，2×2 块噪点 + 2 遍盒式模糊，alpha 只有 5~12）+ 25° 斜向反光带 + 顶部白色高光 / 底部暗边**。分层窗逐像素 alpha，桌面会真的从卡片后面透出来。
  - 不做真实抓屏模糊：每次重绘 BitBlt + 模糊整屏会掉帧（秒/厘秒动画），而且分层窗会拍到自己形成反馈。
  - 应用范围：悬浮卡片（`RenderCard`）、小纸条面板（`Render` + `DrawAddSheet` 两处重填）、右键胶囊气泡（`DrawItem` 的胶囊与长开面板）。
- 设置页：外观页「主题配色」卡片 196→232 高，底部新增 **背景风格：纯色 / 磨砂玻璃** 两个单选 + 说明；「外观与提醒」卡片下移到 248（配置备份仍在 444，页面不溢出）。
- 出图：`test\visual\v36\card-dark-glass.png` / `card-light-glass.png`（对比 solid 同名文件），浅色下透出背景圆、文字不发飘；深色下仍是深玻璃，可读性 OK。

**② 卡片页直接改昵称（`src/NotePanelForm.cs` / `src/Widget.cs`）**
- 小纸条面板头部「＋ 新建对话」**左边**新增一颗 **昵称胶囊**（`NickRect()`，96×28 DIP）：有昵称显示「昵称 小明」（实线），没有显示「＋ 昵称」（虚线）；**双击**在原位开小编辑窗（`NoteField`，MaxLength=`NoteSettings.MaxNick`=12），Esc 取消。
- 单击只提示「双击「昵称」可以改本机昵称」，不弹窗（防手滑）；`HitKind.Nickname` 命中区优先于「＋ 新建对话」，不重叠。
- 落盘链路：`ApplyNickname` → `NoteSettings.CleanNick` → Widget.`SetNoteNickname` → `store.Save` + `RestartNoteRelay()`（presence 立刻带新昵称，已有联系人不用等 15s keepalive）。
- 头部副标题改成「我的 ID xxxxx」（有昵称才追加「 · 昵称」），未读数移到昵称胶囊左边，长 ID/长昵称不会互相压住。

**③ 抽屉页联系人两排（`src/NotePanelForm.cs`）**
- `DrawerRows`：只在「对话列表页」且 `contacts.Count > 4` 时铺 **两排**（4 列 × 2 行 = 一屏 8 个），进了聊天 / 历史页还是保留一排，不挤聊天区。
- 面板高度：未选对话时 124 DIP（一排）/ **158 DIP（两排）**；对话条带 36 / 70 DIP；空列表提示行随之 104→138。`ContactRectAt` 改为 `col=i%4 / row=i/4`、行步进 34 DIP。
- `RefreshData()` 发现对话数量跨过 4 个的分界（来新消息自动建对话 / 删对话）会重新算高度。
- 出图：`test\visual\v36\note-drawer-two-rows-{light,dark}.png`、`note-drawer-one-row-*`（只剩 3 个对话收回一排）、`note-drawer-glass-*`。

**④ 右键气泡 · 预览通知（`src/BubbleMenuForm.cs` / `src/Widget.cs`）**
- 胶囊从 4 颗变 **6 颗**：新增日程 / 修改主题 / 触发上下班 / 窗口置顶 / **预览通知** / **检查更新**；`ColumnHDip` 184→280，`ExtraHDip` 新增 Preview 208 / Update 216；新增铃铛、循环箭头两个矢量图标。
- 「预览通知」长开的卡片是 **2 列 × 3 行**的通知类型：上班提醒（固定日程）/ 午休提醒 / 飞书会议 / Outlook / 普通日程 / 下班提醒（打卡）。点一下 → `Widget.PreviewNotification(kind)` 造一条 `id="preview"` 的临时日程，走**真实提醒动画**（用该类日程自己的配色 / 范围 / 扩散样式），所以看到的就是真提醒的样子。
- 预览只放一遍：`ComputeRemindUntil` 对 preview 返回最短停留，`CheckSticky` / `StepReminder` 对 preview 特判（含「下班提醒」这种本来常驻的样式），到点自动退场；不写配置、不弹托盘气泡、不改 `notified`。预览前若卡片是收起的会先展开。
- 出图：`test\visual\v36\bubble-preview-{light,dark}.png`、`preview-{fixed,lunch,lark,outlook,local,off}.png`（六类真提醒帧）。

**⑤ 右键气泡 · 检查更新 + 全量更新 + 自动发版（`src/Updates.cs`（新）/ `src/BubbleMenuForm.cs` / `src/Widget.cs` / `tools/release.ps1`（新）/ `package.ps1`）**
- 新增 `src/Updates.cs`：`UpdateService`（Repo `ocezeus/vibeZheyikuai`）+ `UpdateRelease` + `UpdatePhase`（Idle/Checking/UpToDate/Available/Downloading/Ready/Error）。
  - 检查：`api.github.com/repos/<repo>/releases/latest`（`JavaScriptSerializer` 解析，挑 `.exe` asset）；被限流 / 不通时退回 `releases/latest` 的 HTML 跳转（只能拿版本号，界面就只给「打开发布页」）。
  - **TLS 1.2**：本机 .NET Framework 默认协议连 GitHub 会报「未能创建 SSL/TLS 安全通道」，静态构造里 `SecurityProtocol |= (SecurityProtocolType)3072` 修好（已实测能拿到 404/200）。
  - 下载：后台线程 + 进度回调（64KB 一块），下到 `%TEMP%\WorkCountdown-update\`；`VerifyDownloaded` 校验大小与 FileVersion 不低于目标版本。
  - **全量更新**：`LaunchUpdater` 写一个临时 `.cmd` —— 等当前 PID 退出 → 备份旧 exe 为 `.bak` → 覆盖 → 重新启动 → 自删；失败自动回滚并 `pause`。配置（%APPDATA%）和 fonts 目录不动。
- 气泡 UI：展开「检查更新」自动查一次；面板显示「当前 v3.6.0 / 最新 vX」、状态行（正在检查 / 已是最新 / 有新版本 / 正在下载 46% / 下载完成 / 失败原因）、Release 摘要一行、主按钮（检查更新 / 再检查一次 / 立即更新（全量）/ 立即重启并更新 / 打开发布页下载）+「打开发布页 →」。下载完成后即使气泡关了，再打开还是「下载完成」状态（Widget 持有状态）。
- 网络 / 下载全在后台线程，结果 `BeginInvoke` 回 UI 线程推进气泡；下载完成弹托盘气泡提示。
- 版本号：`AppInfo.Version` / `AssemblyInfo`（3.6.0.0）/ `package.ps1` 默认 `-Version` / `README.md` 全部 3.6.0。
- **自动发版**：`package.ps1` 打包完自动调 `tools/release.ps1`（新增 `-NoPublish` 可只打包）。release.ps1 六步：校验 zip + exe（FileVersion 必须 = `<Version>.0`）→ `git add -A` + 有改动才 commit → `git push origin main` + tag → 建 / 更新 Release（draft=false / prerelease=false，body 取 `-Notes` > CHANGELOG 对应小节 > 默认文案）→ 先删同名旧 asset 再上传 **zip（完整包）+ WorkCountdown.exe（自动更新用全量 exe）** 两个资产 → 打印 html_url 与直链。token 从 `$env:GITHUB_TOKEN` 或 `git credential fill` 取，不写死；幂等可重复；`-DryRun` 只打印不执行。
- 出图：`test\visual\v36\bubble-update-{available,downloading,latest}-{light,dark}.png`。

**其他 / 发版**
- 测试：`.\test\build-tests.ps1` → **Test 299 / Check 299 两套 ALL PASS**（v3.5 是 252 / 280；连续跑 3 次全绿）；本轮新增 `test\V36Shot.cs` 出图探针（`test\V36Shot.exe test\visual\v36`，含真打 GitHub API 的更新检查与「锁着 → 放开 → 覆盖」的更新脚本实测）。
- 装机：`.\tools\install-dev.ps1` → **PID 36496 / 18:44 / FileVersion 3.6.0.0**；真机卡片截图 `test\visual\v36\real-card-v360.png`，真机右键 6 胶囊截图 `test\visual\bubble-live-bubbles-graphite.png`。
- 发布（2026-11-13 18:46 完成）：`.\package.ps1` → `dist\上班工具箱-v3.6.0.zip`（1,965.9 KB / 2,013,107 B）；自动 commit + push（`618361a` → `c1b8fb9`）+ tag `v3.6.0` + GitHub Release **https://github.com/ocezeus/vibeZheyikuai/releases/tag/v3.6.0**，两个资产：**`WorkCountdown-v3.6.0.zip`**（GitHub 资产名只能用 ASCII，见下）+ **`WorkCountdown.exe`**（自动更新用）。发布后实测：`UpdateService.Check()` 拿到 v3.6.0 / WorkCountdown.exe，下载 399.5 KB 校验 ok、FileVersion 3.6.0.0 → `test\V36Shot.exe` 输出可复现。
- 发版过程中踩到并修掉的 3 个坑（都已写进 `tools/release.ps1` 注释）：
  1. **资产上传必须走 Release 的 `upload_url`（uploads.github.com）**：直接 POST `api.github.com/repos/.../releases/<id>/assets` 会 404。release.ps1 改成从 Release 的 `upload_url` 去掉 `{?name,label}` 再拼参数。
  2. **GitHub Release 资产名会抹掉非 ASCII 字符**（实测 `上班工具箱-v3.6.0.zip` 变成 `-v3.6.0.zip`，`中文.txt` 甚至变 `default.txt`，PATCH 改名也一样）：资产名改 ASCII `WorkCountdown-v<Version>.zip`，本地 zip 名字不变；每次发布会顺带删掉「不该存在」的旧资产（清掉中文名残留）。
  3. release.ps1 末尾显式 `exit 0`（否则子进程 stderr 里的 git 进度会让 package.ps1 误判发布失败）。
- 发布后真机链路实测（`test\V36Shot.exe update-live`）：真 WidgetForm + 真右键胶囊菜单，展开「检查更新」→ 500ms 后状态变成 **UpToDate**（远端 latest = 当前版本），说明 API / 后台线程 / BeginInvoke 推状态 / 气泡渲染整条链路通。
- Release 最终状态（发布后核对）：latest tag=`v3.6.0`、draft=false、prerelease=false、body 6266 字符；资产 `WorkCountdown-v3.6.0.zip` 1965.9 KB + `WorkCountdown.exe` 399.5 KB；本地 `git status` 干净、与 origin/main 同步。
- 已知边界：磨砂玻璃是「拟态」不是真实背景模糊（见 ①）；自动更新只下载独立 exe 资产，`dist\pack\fonts` 与配置保留；Release 里没有 exe 资产时按钮会退化成「打开发布页下载」；GitHub 资产名只能 ASCII（zip 资产叫 `WorkCountdown-v3.6.0.zip`）。
- 一图说明书本轮**已重出**：2400×7426（v3.5 是 7222），07 页 …（见下）；根目录 `note-drawer.png` / `note-columns.png` / `note-delete.png` / `note-flash.png` 已按 v3.6 面板（两排 + 昵称胶囊）重出。

### 2026-11-13 17:35 · 发版 v3.5.0（工作日显示修复 + 个人昵称）

用户 2 条反馈：
1. 设置为固定班次后，在应上班的时间会显示休息，比如周五是上班日，会直接显示休息，修复；
2. 可以设置个人昵称，对方添加对话后会直接显示，并且在群聊中直接展示；
3. 完成后直接打包 3.5 版本。

**① 工作日显示错乱（根因 + 修复 + 旧数据迁移）**
- **根因**：设置页「工作日」复选框顺序是「周一..周日」，内部 `Settings.workdays` 下标是 `0=周日..6=周六`（DayOfWeek），旧代码在两处都直接按下标读写（`cbDays[i].Checked = s.workdays[i]` / `s.workdays[i] = cbDays[i].Checked`），**差一天**。用户勾「周一到周五」保存后实际变成「周日 + 周一到周四上班、周五和周六休息」→ 周五应上班却显示「休息日」，`下次上班` 还会算到周日。
- **修复**（`src/SettingsForm.cs`）：新增 `WorkdayArrayIndex(uiIndex) = (uiIndex + 1) % 7`，`LoadValues` / `Save` 都走它；「工作日」卡片加高、补说明，并新增快捷按钮 **「周一~周五 / 周一~周六 / 每天」**（`SetWorkdayPreset`）。
- **旧配置迁移**（`src/Models.cs`）：只修 UI 不够（用户真机里已经存坏了），新增 `SettingsExtensions.MigrateLegacyWorkdays()`：`version<2` 且形态为「周日上班 + 周一到周四上班 + 周六休息」时把数组右移一位还原成真实意图，`Normalize()` 里调用并把 `version` 升到 2（只做一次）；`SettingsStore.Load()` 在 version 变化时立刻落盘。真机验证：配置 `workdays=[1,1,1,1,1,0,0]`（日一二三四上班）→ 迁移成 `[0,1,1,1,1,1,0]`（周一~周五）、设置页勾选正确、卡片「工作中」。
- **注意**：用户机器上 `mode` 仍保存为 `flex`（历史上没真正保存过「固定班次」），设置页点「固定班次」再保存即可；固定班次下 16:45 会显示「工作中 / 预计下班 18:00」（已用探针验证）。

**② 个人昵称（`src/Models.cs` / `src/NoteRelay.cs` / `src/NotePanelForm.cs` / `src/Widget.cs` / `src/SettingsForm.cs`）**
- **设置**：设置 → 纸条 →「本机 ID 与昵称」里填昵称（`NoteSettings.nickname`，最多 12 字，`Normalize` 去空格/截断）；保存后 `ApplySettings → RestartNoteRelay` 让新昵称立刻随在线状态广播。
- **对方添加就显示**：中继连接时订阅**所有联系人的 presence retained 主题**；presence payload 带 `nick`，`NoteRelay.Profile` 事件（id, nick, online）把昵称交给 Widget → `NoteSettings.SetContactNick()` 写进联系人；`NoteContact.Display()` 优先级 **本机备注 > 对方昵称 > ID / 对话码**。
- **群聊直接显示**：消息 payload 带发送者 `nick`，群聊（对话码）气泡前缀直接是 `昵称：内容`（`NotePanelForm.BubbleText` / `WhoLabel`），没有昵称才退回 `ID 12345：`；`NoteMessage.fromNick` 落线程，历史行「谁」同规则；自己的消息仍显示「你」。
- **兼容**：老消息 / 老配置缺 nick 字段时为 `""`，行为与以前一致；设置页「对话」列表也显示「备注/昵称 · ID」。

**其它 / 发版**
- **版本号 3.4.0 → 3.5.0**：`src/Models.cs`、`src/AssemblyInfo.cs`（3.5.0.0）、`package.ps1` 默认、`README.md` 当前版本、`design/manual-poster.html` 头部 + 页脚。
- **一图说明书 2400×7222**（上一版 6954）：03 小纸条新增「昵称 / 消息前缀 / 备注优先」并换新图（图内可见「我的 ID 48372 · 小明」「小满：…」），补一张「收到时边框闪光」图；05 设置总表「考勤」写清「周一到周日逐日勾 + 三个快捷按钮 + 节假日调休覆盖」，「纸条」加昵称；版本页脚 v3.5.0 / 2026-11-13。
- **使用说明**（package.ps1）：加昵称说明（对方加你 / 群聊直接显示，没昵称才显示 ID），考勤页补「工作日按勾选的周一到周日算」。
- **测试**：`.\test\build-tests.ps1` → **Test 252 / Check 280 两套 ALL PASS**（v3.4 是 248 / 280；新增工作日映射 7 天逐项、旧配置迁移、固定班次 18:00、昵称存取/显示/群聊气泡等断言）；`test\NoteClick.exe` **ALL PASS（28 项）**；独立验收（note-verify）**50 项 ALL PASS**（39 项主验收：工作日往返、假 MQTT broker 下标昵称 / Profile / 消息 nick / 设置页与面板昵称；+11 项旧配置迁移增量：精确形态迁移、边界不误迁、幂等、`Load()` 落盘与不重复写盘，真机 settings.json 已确认迁移落盘）。
- **打包**：`.\package.ps1` → `dist\上班工具箱-v3.5.0.zip`（**1,924,031 B / 1879.1 KB**）：`WorkCountdown.exe`（385,024 B / FileVersion 3.5.0.0）、`一图说明书.png`（2400×7222 / 1,931,638 B）、`使用说明.txt`（7,684 B，首行 3.5.0）、`install.ps1` / `uninstall.ps1`、`安装.cmd` / `卸载.cmd`、`fonts\`；`package.ps1` 仍 UTF-8 BOM。
- **装机**：`dist\pack\install.ps1` → **PID 12712 / 17:29 / FileVersion 3.5.0.0**；装机 exe 与 `dist\WorkCountdown.exe` SHA256 一致（`878D008E8898A24AD60965B5A4460FD97476B39B3074F5B4F37D75019C40155B`）；设置窗口标题 `上班工具箱 3.5.0 · 设置`。
- **真机截图**：`test\visual\real\card-v350-fixed.png`（迁移后周五「工作中」）、`settings-workdays-fixed.png`（周一~周五勾选 + 快捷按钮）、`settings-attendance-v350.png`（迁移前的错位状态，对照用）。
- **已知/提醒**：昵称随 retained presence 走公共 MQTT 明文，任何订阅者能看到「ID + 昵称 + 最后在线时间」（ID 本来公开）；v3.5 之前的老消息没有 `fromNick`，群聊里先显示 `ID xxxxx：`，对方再发一条就变昵称。
- **下一版**：3.5.1 / 3.6.0 按需。

### 2026-11-13 16:45 · 发版 v3.4.0（小纸条「添加对话 / 对话码」+ 边框加粗 + 滚动 & 右键删除 + 大卡片图标统一）

用户原话：「打包更新版本3.4」。上一轮 16:15 的 4 条改动随这一版正式发出。

- **版本号 3.3.2 → 3.4.0**（四处一起）：`src/Models.cs`（`AppInfo.Version`）、`src/AssemblyInfo.cs`（AssemblyVersion / FileVersion 3.4.0.0）、`package.ps1` 默认 `-Version`、`README.md` 当前版本；另外 `design/manual-poster.html` 头部 `.v` + 页脚同步 v3.4.0（日期保持 2026-11-13）。`package.ps1` 保持 **UTF-8 BOM**（前 3 字节 239,187,191）。
- **一图说明书 2400×6954**（v3.3.2 是 2400×6619）：
  - 03 小纸条整节重写：标题「不装账号：5 位数字找人，5 位字符开一个对话」；怎么用 10 条（本机 ID / 新建对话 / 保留 ID / 改名 / 看消息 / 对话多了（滚轮翻）/ 右键删除 / 发消息 / 收到时 / 两套样式）；尺寸与传输补「边框 1.8 DIP（比之前粗一点）」「主题：1:1 走对方 ID，对话码走 `xzt/v1/room/<hex>`」；底部 note 改成「对话码没有密码、公开可进，别用公司名/工号这类码；中继明文、不存离线消息」。
  - 05 设置总表「7 纸条」、07 已知边界同步从「联系人」改成「对话」；全文无「3.3.x」旧版本号。
  - 根目录 `note-drawer.png`（对话码房间，气泡带 `ID 11788：`）588×423、`note-columns.png`（双栏历史）705×768、`note-flash.png` 420×282 用新面板重出；**新增 `note-delete.png`**（588×186，滚轮 + 右键红色「删除」）。
  - 出图：`.\test\NoteShot.exe drawer|columns test\visual\note-poster huang-liuli` → `.\design\render-poster.ps1 -CssHeight 5200` → `manual-poster.png`（宽度必须 2400）。
- **打包**：`.\package.ps1` → `dist\上班工具箱-v3.4.0.zip`（**1,760 KB / 1,802,306 B**）：`WorkCountdown.exe`（380,928 B / FileVersion 3.4.0.0）、`一图说明书.png`（2400×6954 / 1,805,598 B）、`使用说明.txt`（首行 3.4.0；小纸条段落重写成「对话 / 对话码 / 滚轮 / 右键删除」，设置七页里「纸条」也改成对话）、`install.ps1` / `uninstall.ps1`、`安装.cmd` / `卸载.cmd`、`fonts\`。
- **测试**：`.\test\build-tests.ps1` → **Test 223 / Check 268 两套全绿**；`test\NoteClick.exe` → **ALL PASS（28 项；锁屏 27 PASS + 1 skip）**；`test\CardGlyphProbe.exe` → 17 PASS；独立验收探针 **71 项 ALL PASS**（`test\verify\report.md`）。
- **装机**（走最终用户路径 `dist\pack\install.ps1`）：**PID 18064 / 16:42 / FileVersion 3.4.0.0**；装机 exe 与 `dist\WorkCountdown.exe` SHA256 一致（`E3F2E4FD897126FE82AEF6F60B150139218B1F4650D2C6D3B91E8152A876CA84`）；设置窗口标题实测 `上班工具箱 3.4.0 · 设置`；桌面快捷方式 `上班工具箱.lnk` 指向装机 exe。
- **真机截图**（装机后 16:43）：`test\visual\real\card-expanded-real.png`（展开态，右上角 5 个图标一条水平线）、`note-panel-contacts.png`、`note-panel-rightclick-delete.png`（右键红色「删除」，**只看未点**）。截图时用户正在真机使用（主题 graphite，4 个对话：93183 祥源 / 10825 林总 / 自己 / 东联），只开面板截图，没删任何对话。
- **交付**：`dist\上班工具箱-v3.4.0.zip`；下一次发版从 3.4.1 / 3.5.0 起算（老 `下班倒计时-v3.3.2.zip` 是最后一个旧名包）。

### 2026-11-13 16:15 · 小纸条「添加对话」（任意 5 位字符 / 对话码）+ 边框加粗 + 滚动 & 右键删除 + 大卡片图标统一

用户 4 条反馈（原话）：
1. 添加联系人改为添加对话，可以输入任意五位字符，如果不同用户输入字符相同，则完成对话创建，同时保留每个人的ID方便直接创建对话；
2. 小纸条卡片边框稍微粗一点；
3. 保存有多个对话的情况下，可以鼠标滚动查看更多对话，同时右键对话，会出现删除按钮；
4. 大卡片的几个按钮大小和高度不一致，调整一下。

**① 添加联系人 → 添加对话（`src/Models.cs` / `src/NoteRelay.cs` / `src/NotePanelForm.cs` / `src/Widget.cs` / `src/SettingsForm.cs`）**
- 规则：`5 位纯数字` = 和这个 ID 的人 **1:1 对话**（沿用原来的收件箱主题 `xzt/v1/msg/<ID>`，查在线照旧）；`任意其它 5 位字符`（中文 / 字母 / 数字 / 混合）= **对话码**，收发主题 `xzt/v1/room/<hex(UTF8(码))>`，**不同的人输入同一个码就进同一个对话**；中继只增订阅、删掉的对话不会因为还收着消息又冒出来。
- 模型：`NoteSettings.ValidCode()`（正好 5 个字符、不含空白/控制字符）、`IsRoom()`、`AddConversation(code, remark)`；`NoteContact.IsRoom` / `Display()`（没名字的对话码显示「对话 xxxxx」）；`Append()` 支持对话码线程（`to` 是码、`from` 仍是发送者个人 ID）；`Normalize()` 用 `ValidCode` 校验联系人和线程。`AddContact()` 保留为「只接受 5 位数字」的兼容入口（老探针 / 老代码不受影响）。
- ID 不丢：对话码对话里收到的气泡前面带 `ID 12345：`，历史行左边直接显示发送者 5 位 ID —— 看到就能用「＋ 新建对话」按 ID 直接建一对一；抽屉式房间对话补一行「名字 + 对话码」头（双栏本来就有），不然不知道自己在哪个对话里。
- 面板：标题「＋ 新建对话」；新建页字段变成「对方的 5 位 ID / 5 位对话码」（5 位数字 → 查在线；对话码 → 提示"对方输入同一个码就能进"），按钮「创建对话」；校验失败提示「要 5 位字符」；建完自动进这个对话并滚到可见。
- 设置页「纸条」页：卡片「联系人」→「对话」，列表显示「名字 · 对话码 xxxxx / ID xxxxx」，新建对话框文案同步，标题「新建对话」。
- 中继：`RoomTopic` / `ParseRoomTopic` / `HexEncode` / `HexDecode`（任意字符含 `# + /` 都能安全进主题）；`SubscribePacket(topic, packetId)` 加了包 ID 计数；`RefreshSubscriptions()` 在新建对话后补订阅，断线重连时按联系人全量补订阅。
- 安全性：对话码没有密码，**知道码的人都能进**；公共中继明文，README 里已写明别用公司名 / 工号 / 生日这类码。

**② 小纸条卡片边框稍微粗一点（`src/NotePanelForm.cs`）**
- 新增 `CardBorderDip = 1.8f`，外描边从 `max(1f, scale)`（1 DIP）改成 `max(2f, S(CardBorderDip))`；150% 下从「顶部 2 行像素」变成「4 行像素」，浅色 / 深色主题都明显能看出来，但仍是细边框、不抢内容。

**③ 对话多了能滚动 + 右键删除（`src/NotePanelForm.cs`）**
- 列表改成滚动窗口：抽屉式横排一屏 4 个、双栏竖排按栏高算（正常高度 5 行），`ContactScroll` / `ScrollContacts(±1)`（clamp 到首尾）、选中 / 新建对话自动 `EnsureContactVisible` 滚到看得见；抽屉式右下角三个点、双栏右侧细轨道 + 滑块提示还能滚。
- 滚轮：面板 `OnShown` 挂 `IMessageFilter`，**鼠标在面板上就能滚**（面板不一定拿焦点），输入编辑窗打开 / 新建对话页时不抢滚轮；`OnMouseWheel` 作为焦点在面板上的兜底。
- 右键某个对话：该对话右半边盖上红色「删除」按钮（`ShowDelete` / `DeleteId` / `Delete` 命中区插在最前优先命中），点一下 `DeleteConversation()` 同时删联系人和本机这段 8 条消息，并回调 `Widget.DeleteNoteContact` 落盘；点别处 / 滚动会自动收起删除按钮。

**④ 大卡片 5 个图标大小 / 高度统一（`src/Widget.cs`，由 teammate card-glyph 完成）**
- `DrawGlyph()`：五个图标统一 12 DIP 几何外框 + 1.5f*scale 圆头线宽 + Round 拐角（消掉飞机尖角的 miter 长刺）；齿轮 6→8 齿；飞机 / 刷新等比缩到 12 DIP；折叠箭头宽度 5.4→11 DIP；¥ 改成取字体轮廓量**真实墨迹框**再缩放到 12.4×13.4 DIP 并光学居中（没有 ¥ 字形时退回 DrawString）；`fontGlyphSalary` Bold→Regular 让笔画粗细和线条图标一致。命中区（24 DIP）、间距、颜色、顺序都没动。
- 结果：五个图标墨迹外框 12.7~14.0 DIP、宽/高彼此相差 ≤5.3%、中心偏差 ≤1px（改前宽 11~26px 差 15px），探针 17 PASS / 0 FAIL。

**改动文件（本轮）**
| 文件 | 改了什么 |
| --- | --- |
| `src/Models.cs` | `ValidCode` / `NormalizeCode` / `IsRoom` / `AddConversation`；`NoteContact.IsRoom` + `Display()`；`Append` 支持对话码；`Normalize` 用 `ValidCode` |
| `src/NoteRelay.cs` | 对话码主题 `xzt/v1/room/<hex>`、订阅管理（`RefreshSubscriptions` / `SubscribeRooms` / `SubscribePacket(topic,id)`）、`SendMessage` 支持对话码、`DecodeMessage` 允许 `to` 为码 |
| `src/NotePanelForm.cs` | 新建对话页文案 / 校验 / 路由；抽屉式房间头；气泡 / 历史行带发送者 ID（`BubbleText` / `WhoLabel`）；`CardBorderDip=1.8`；滚动窗口 + `ScrollContacts` + `EnsureContactVisible` + 滚轮消息过滤器；`ShowDelete` / `DeleteConversation` / `Delete` 命中区；`onDeleteContact` 构造参数 |
| `src/Widget.cs` | `AddNoteContact` 走 `AddConversation` + 补订阅；新增 `DeleteNoteContact`；`OnNoteMessage` 区分个人 / 对话码（忽略自己发布的回显、删掉的对话不再重建）；`DrawGlyph` 五图标统一 + `fontGlyphSalary` Regular |
| `src/SettingsForm.cs` | 纸条页「对话」、新建对话框文案 / 校验 / 列表显示、删除提示 |
| `test/Test.cs` | +16 条：`ValidCode` / `IsRoom` / 对话码建对话 / 对话码线程往来（自己 + 别人）/ 主题编码解回 / 通配符码 / hex 可逆 / JSON 解码 / 存读 |
| `test/Check.cs` | +21 条：边框 1.8 DIP + 像素厚度 / 空码 & 4 位码校验 / 任意 5 位字符建对话 / 5 位数字仍走个人 ID / 房间气泡与历史行发送者 ID / 抽屉一屏 4 个 + 滚动 ±1 & clamp / 右键 Delete 命中区 / 点删除连线程一起删并回调 / 双栏滚动 / 设置页对话码行 |
| `test/NoteShot.cs` | 6 个对话 + 1 个对话码房间的 fixture；新增「滚动 + 右键删除」「对话码房间」两张图；主题参数照旧 |
| `test/NoteClick.cs` | 无需改（重建即可，坐标 / 行为保持兼容） |
| `README.md` | 小纸条章节改成「对话 / 对话码 / 滚动 / 右键删除 / 1.8 DIP 边框」，测试条数与文件说明同步 |

**验证 / 装机**
- `.\test\build-tests.ps1` → **Test 223 / Check 268 两套 ALL PASS**（上一轮 207 / 247；本轮 +16 / +21）。
- `test\NoteClick.exe` 重编译后 **ALL PASS（28 项；锁屏走 PostMessage，27 PASS + 1 skip）**。
- `test\NoteShot.exe` 出图：`test\visual\new-drawer\` / `new-columns\`（ivory）、`new-drawer-dark\` / `new-columns-dark\`（huang-liuli），含截图 / 滚动 + 右键删除 / 新建对话 / 对话码房间。
- 真机截图（装机后 16:08，`test\visual\real\`；之后修了双栏「＋ 新建对话」命中区、把双栏一屏行数从 4 调到 5，16:23 再次装机 PID 35852）：大卡片 5 图标已等高同大小（`card-expanded-real.png`）；小纸条面板边框变粗、右上角「＋ 新建对话」、右键弹出红色「删除」按钮（`note-panel-rightclick-delete.png`，**只看未点，用户真数据 93183 / 10825 未动**）。
- `.\tools\install-dev.ps1` 装机 → **PID 35852 / FileVersion 3.3.2.0**（16:23）。
- 独立验收（teammate note-verify，`test\verify\`）：自己的探针 **71 项断言 ALL PASS / exit 0**，4 条需求逐条 ✅（对话码模型 + 本地假 MQTT broker 端到端抓包、边框 2 行→4 行、滚动 ±1/clamp/末屏、右键红色删除命中区 64×36 与删除回调、5 图标包围盒极差 15→2px）；报告 `test\verify\report.md`，对比图 `test\visual\verify-after\compare-*.png`。
- **版本号仍是 3.3.2**，本轮**没有打包、没动一图说明书**；下次发版按 3.3.3 走（zip 名 `上班工具箱-v3.3.3.zip`）。

### 2026-11-13 15:05 · 项目改名：下班倒计时 → **上班工具箱**

用户原话：「以后这个项目叫 上班工具箱」。

- **改的是产品 / 项目名（用户可见部分）**，内部标识保持不变、老配置和老快捷方式不会失效：
  - 窗口标题 / 托盘 tooltip / 气泡提醒标题 / 首次使用窗口：`上班工具箱`；设置窗口：`上班工具箱 3.3.2 · 设置`；
  - exe 文件属性：`FileDescription` / `ProductName` = 上班工具箱（`src/AssemblyInfo.cs` 的 Title / Product / Description）；
  - 桌面快捷方式：`上班工具箱.lnk`（Description「上班工具箱悬浮窗」），旧的 `下班倒计时.lnk` 已删除；
  - 导出配置默认文件名：`上班工具箱配置.json`；
  - 打包：`package.ps1` 的 zip 名改成 `dist\上班工具箱-v<Version>.zip`，安装 / 卸载脚本里的快捷方式名同步；
  - README / HANDOFF / 根 HANDOFF / 设计稿（`manual-poster.html`、`feature-sheet.html`、`manual.html`、`salary-*`、`design/note/settings-note.html`）/ `tools` 里按窗口标题找窗口的脚本（`shot.ps1` / `preview.ps1` / `dlg.ps1` / `tab.ps1`，tab 改成 `-like '上班工具箱*设置'`）全部同步。
- **保持不变（历史兼容）**：`WorkCountdown.exe` 文件名、`%APPDATA%\WorkCountdown` 配置目录、`%LOCALAPPDATA%\Programs\WorkCountdown` 安装目录、注册表 Run 项名、命名空间 / 类名、`work-countdown` 项目目录名——改这些会让老配置、老快捷方式和单实例判断失效；要彻底改名应单独做一次迁移。
- **版本号没动**：仍是 v3.3.2，本轮**没有重新打包**；`dist\下班倒计时-v3.3.2.zip` 是改名前的最后一包（包内 exe 的 FileDescription 还是旧名）。下次用户说「发版」时按新名出 `上班工具箱-v3.3.3.zip`。`manual-poster.png` 已按新名重出（2400×6619）。
- **验证**：`.\test\build-tests.ps1` → **Test 207 / Check 247 全绿**；`.\tools\install-dev.ps1` 装机 → PID 13800 / FileVersion 3.3.2.0；枚举窗口标题 = `上班工具箱`；exe `FileDescription` / `ProductName` = 上班工具箱；桌面快捷方式只剩 `上班工具箱.lnk` 且指向装机 exe。

### 2026-11-13 14:45 · 发版 v3.3.2（联系人名字居中/大一号 + 去掉进对话的白雾 + 抽屉未选对话收窄）

用户反馈与澄清：
1. 刚点开对话，聊天内容上有白色遮罩，去掉；
2. 抽屉式未选中聊天时，空白太多，修复下；
3. 上一轮的第 4 条澄清：「联系人名字**本身**需要居中、字号大一个，而不是双击后字号和输入框变大」；
4. 改完打包新版本。

- **版本号 3.3.1 → 3.3.2**：`src/Models.cs`（`AppInfo.Version`）、`src/AssemblyInfo.cs`（AssemblyVersion / FileVersion）、`package.ps1` 默认 `-Version`、`README.md` 当前版本、`design/manual-poster.html` 头部 `.v` + 页脚，全部 3.3.2 / 2026-11-13。
- **① 联系人名字居中 + 字号大一号**（`src/NotePanelForm.cs`）：新增 `fName = F(12.5f)`（≈9.375pt，原 `fContact` 11.5px≈8.625pt），`DrawTextCenter()` 水平垂直居中画；抽屉式横排胶囊按剩余宽度居中（未读点单独占位），双栏竖排胶囊右侧给未读点/时间留位后居中；双栏聊天头部名字同字号。
- **② 双击改备注的编辑窗回到普通样式**：不再放大、不再居中（用户明确要放大/居中的是名字本身）。编辑窗直接盖在联系人名字上、和名字**一样大**（抽屉式 129×45 物理像素）；为此 `NoteField.WndProc` 处理 `WM_GETMINMAXINFO` 把最小跟踪尺寸降到 1×1——否则系统会把无边框窗口钳到约 202×56，看起来像「输入框变大了」。圆角 / 回车提交 / 点别处提交 / Esc 取消 / 8 字上限都保留。
- **③ 去掉进对话的「白雾」**：进聊天态不再做 180ms 整体淡入（`st = 1`），内容立刻不透明；浅色主题下不再用半透明白填充——收到的气泡改淡墨色（`Mix(bgBottom, textMain, 0.07)`）、未选中的联系人胶囊和次级按钮同理，避免白底上像盖了一层白纱。发新消息的「旧消息上移、新消息淡入」保留（只动那两行）。
- **④ 抽屉式未选对话收窄**：新增 `DrawerContactsHDip = 124`（150% 下 588×186），标题 + 联系人 + 一句提示就够，点开对话长回 392×282；联系人还没选时不再空一大片。`SetState` / 构造函数 / `DrawBody` 的提示行位置一起改。
- **测试**：`test/Check.cs` 新增断言：联系人名字居中（像素）、名字字号 ≥9.3pt、改备注编辑窗普通样式且与胶囊同尺寸、刚点开对话内容立刻不透明（无白雾）、抽屉式未选对话 392×124 并点开后长回 282、浅色主题气泡/胶囊不再用白色。`.\test\build-tests.ps1` → **Test 207 / Check 247 全绿**（原 229，本轮 +18）。
  `test/NoteClick.cs` 扩到 **28 项**（锁屏走 PostMessage 兜底 27 PASS + 1 skip；解锁后 28 项全跑）：新增「备注编辑窗和联系人名字一样大（129×45）」「不放大不居中」「名字字号大一号」。本轮真机复核时系统已锁屏，真实鼠标路径仍需解锁后重跑一遍。
  `test/NoteShot.cs` 支持第 3 个参数选主题（`ivory` 出浅色图，`huang-liuli` 出深色图）；离屏渲染前手动把 `heightNow` 落到 `heightTo`，避免抽屉式收窄后聊天态仍画成 186 高。
- **出一图说明书**：`design/manual-poster.html` 更新 03 节（新增「改备注」、「发完可以接着打」、抽屉「未选对话收成 124」），根目录 `note-drawer.png` / `note-columns.png` / `note-flash.png` 用新面板重出（深色 huang-liuli），`.\design\render-poster.ps1` → `manual-poster.png` **2400×6619**（2400×6485 → 6619）。
- **打包**：`.\package.ps1` → `dist\下班倒计时-v3.3.2.zip`（**1,648 KB**）：`WorkCountdown.exe`（372,736 B / FileVersion 3.3.2.0）、`一图说明书.png`（2400×6619）、`使用说明.txt`（首行 3.3.2）、`install.ps1` / `uninstall.ps1`、`安装.cmd` / `卸载.cmd`、`fonts\`。
- **装机**：`dist\pack\install.ps1` 实跑（最终用户路径）→ FileVersion 3.3.2.0，PID 37880（14:40），装机 exe 与 `dist\WorkCountdown.exe` SHA256 一致（`FFCE6F6A…8F1616C`），桌面快捷方式已更新。截图：`test\visual\note-new\`（ivory 浅色六张）、`test\visual\note-poster\`（深色，供说明书）。

### 2026-11-13 12:05 · 小纸条 6 条体验修复（输入不断 / 不整块刷新 / 圆角编辑窗 / 双击改备注 / 双栏气泡对齐 / 卡片细边框）

用户原话（6 条）：
1. 每次输入后，输入框保持可以继续输入，不应该需要再点击
2. 发送新消息后，不应该整体刷新，而是原有信息上移、新消息进入，不用显示已发出
3. 点击输入框后，文本框不要直角
4. 双击联系人名字，可以修改备注，文本需要居中，字号再大一个
5. 极简双栏的聊天气泡和文本有错位
6. 小纸条整个卡片加上细边框

**改动（`src/NotePanelForm.cs` 为主，`src/Widget.cs` 补一个改备注回调）**

- **① 发完继续输入**：`NoteField` 新增 `SubmitKeepsOpen`（回车不关窗，返回 true 就清空文字、保持焦点）和 `ClearText()`；聊天输入框回车发送后编辑窗**留在原地**，可以直接打下一句；点发送按钮那条路径编辑窗会被点掉，`SendCompose` 成功后 `EnsureComposeEditor()` 立刻补开并聚焦。发失败（中继没连 / 对方不在线）时不清空，文字留着可以重发。
- **② 不整块刷新**：`SendCompose` 不再 `SetState(History, true)`、不重置 `stateAt`、不再显示「已发出」。只记 `sentAt / sentPrevCount`，用 240ms 的 `EnterProgress()` 做两件事：聊天态原来最下面那条**往上挪一格**、新消息从下往上淡入；历史态固定行高（抽屉 36 / 双栏 38 设计 px），新消息从底部进入，老消息整体上移一位，其它行不再重新淡入。
- **③ 圆角编辑窗**：`NoteField` 用圆角 `Region` + 自绘 1 DIP 强调色圆角边框（以前是直角矩形 + 1px 实心边），TextBox 在窗内**垂直居中**；聊天输入字号 12.5 设计 px（≈9.375pt，和面板正文同级）。
- **④ 双击名字改备注**：同一个联系人名字两次 MouseUp（间隔 ≤ `SystemInformation.DoubleClickTime`）→ `EditRemark()`，在名字上盖编辑窗：**文字居中**、字号 13.5 设计 px（≈10.125pt，比列表名字 8.625pt 大一号）、最多 8 字；回车提交、点别处也提交（`CommitOnBlur`）、Esc 取消；`ApplyRemark()` 先改面板再回调 Widget（`RenameNoteContact` 落盘），空备注恢复显示 ID。
- **⑤ 双栏气泡对齐**：气泡统一走 `DrawBubble()`——**文字在气泡里垂直居中**（以前画在 y+12，34 高的气泡偏上），**时间放到气泡外面**（自己发的在左、收到的在右，以前塞在气泡右下角，长文字会和时间撞一起）；历史气泡也用同一套；双栏聊天头部的名字和 ID 改成跟着名字实际宽度排，长备注不会压住 ID。
- **⑥ 卡片细边框**：整卡圆角路径**内缩半笔宽**画 1 DIP 强调色细边（alpha 0.62）。以前笔迹正好画在窗口边上，一半被裁掉，150% 下只剩 0.75px，几乎看不见。
- 顺手：`CursorOnPanel()`——锁屏 / 无输入桌面时 `Cursor.Position` 恒为 (0,0)，编辑窗“点到别处收起”改用最后一次面板内鼠标坐标兜底，避免面板被误关。

**测试**

- `test/Check.cs`：新增 13 条（发送后停在原状态、stateAt 不重置 / 不再「已发出」/ 记了进入动画 / 聊天编辑窗圆角 + 圆角 Region 与实际窗口一致 + ≥9pt / 备注编辑窗居中 + 字号比列表大 / 改备注去空格、8 字截断、清空恢复 ID / 整卡细边框像素断言（聊天页 + 添加页）/ 气泡文字垂直居中像素断言）。`.\test\build-tests.ps1` → **Test 207 / Check 242 全绿**。
- `test/NoteClick.cs`：交互回归扩到 **26 项 PASS + 1 项按环境 skip**（连发第二句不用再点输入框、发完编辑窗还在且清空、点发送按钮发完留空输入框、双击改备注居中/字号/带出原备注/提交落盘）。当前会话**锁屏、拿不到前台**，真实鼠标事件到不了窗口——探针会自动检测并退化成 `PostMessage` 点按（点按钮前手动补“编辑窗失焦收起”这一步，顺序和真机一致），结果 **ALL PASS**；解锁后需要再跑一次真鼠标版本（见 HANDOFF）。
- `test/NoteShot.cs`：加 `SetProcessDPIAware()`，现在出的是 150% 真实尺寸图（抽屉 588×423 / 历史 588×714，双栏 705×447 / 705×768）。新图在 `test\visual\note-new\`。
- `test/NoteEditorShot.cs`（新）：`PrintWindow` 拍编辑窗（锁屏也能拍），见证圆角 + 居中，图在 `test\visual\note-fix\`（`editor-compose.png` 366×56、`editor-remark.png` 222×56、`panel-border.png` 705×447）。补修后重出：四边描边齐全（顶/底都在），Add 页也有整卡边框。

**复核后补修（12:25，独立复核发现 3 处）**

- **「＋ 添加联系人」页没有细边框**：`Render()` 先画边框，紧接着 `DrawAddSheet()` 用不透明渐变把整卡重填一遍 → 边框被完全盖掉（chat/history 页有，Add 页没有）。**把边框绘制挪到所有内容之后**。
- **圆角编辑窗底边缺描边**：系统对无边框窗口有最小窗高（150% 下 56px），申请的 51 高会被钳到 56，而圆角 `Region` 是按 51 建的 → 底部 5px 被裁。`NoteField` 新增 `RebuildShape()`，在 `OnShown` / `OnResize` 里按**实际 ClientSize** 重建 Region。
- **气泡文字视觉偏上**：像素量出来文字中心比气泡中心高约 6.5px（150%）。`DrawBubble()` 给文字补 `S(4)`、时间补 `S(3)` 视觉居中偏移；修后实测差 1px（Check 里有像素断言，容差 5px）。
- 顺手：`SelectContact()` 换联系人时清掉上一人的草稿；Esc 取消输入时面板缩回聊天态；双栏聊天头部的名字也能双击改备注（和左栏一致）。
- Check 相应补到 **242** 条（新增圆角 Region 尺寸、Add 页边框、气泡文字居中等像素断言）；NoteClick 仍 26 PASS + 1 skip。

**装机**：`.\tools\install-dev.ps1` → FileVersion 3.3.1.0，PID 23960（12:23），`dist\WorkCountdown.exe` 371,712 B，装机 exe 与 dist SHA256 一致（`A59603D8…42F3EE933`）。**版本号仍冻结在 3.3.1、未打包、未动一图说明书**（用户没说发版）。

### 2026-11-13 11:13 · 发版 v3.3.1（小纸条交互修复 + 重新打包 / 说明书）

用户原话：「然后打包更新版本」。3.3.0 的 zip 里是带小纸条三个交互 bug 的旧 exe，这次把 11:10 的修复一起发出去。

- **版本号 3.3.0 → 3.3.1**：`src/Models.cs`（`AppInfo.Version`）、`src/AssemblyInfo.cs`（AssemblyVersion / FileVersion）、`package.ps1` 默认 `-Version`、`README.md` 当前版本、`design/manual-poster.html` 头部 + 页脚，全部 3.3.1 / 2026-11-13。
- **本版修复**：见下面 11:10 条目 —— 编辑窗改非模态（不再禁用面板）、输入实时同步 + Enter 提交（不再丢输入）、长高后重建命中区（底部输入框 / 发送按钮能点）、查在线 / 空消息提示。3.3.0 的 zip 不含这些。
- **打包**：`.\package.ps1` → `dist\下班倒计时-v3.3.1.zip`（1,627 KB）。包内 7 个文件 + `fonts\`：`WorkCountdown.exe`（368,128 B / FileVersion 3.3.1.0）、`一图说明书.png`（2400×6485，v3.3.1）、`使用说明.txt`（首行 3.3.1）、`install.ps1` / `uninstall.ps1`、`安装.cmd` / `卸载.cmd`。
- **一图说明书**：内容与 v3.3.0 发布版一致（第 03 节小纸条、七页设置、界面 ✈），只更新版本号 / 页脚日期，重出 2400×6485 PNG（`design\render-poster.ps1`）。
- **验证**：`.\test\build-tests.ps1` → **Test 207 / Check 229 全绿**；`.\test\NoteClick.exe` 13 项交互回归 **ALL PASS**；`dist\pack\install.ps1` 实跑安装 → FileVersion 3.3.1.0、exe 哈希与 `dist\WorkCountdown.exe` 一致、桌面快捷方式已更新、应用正常启动。
- **装机**：PID 36012（11:13），FileVersion 3.3.1.0；配置里的验证联系人 93183 / 祥源保留。

### 2026-11-13 11:10 · 修小纸条「添加联系人点不动 / 查不了 ID / 发不出消息」

用户反馈：添加联系人里很多按钮点不了、无法搜索好友、发不出去消息。查出来是 3 个独立 bug 叠在一起（3.3.0 的 zip 里都带着，下次发版必须重新打包）：

- **① 编辑窗是模态的（`ShowDialog`），打开后整个面板被禁用**：点一下 ID / 备注 / 输入框，弹出来的小编辑窗会让面板 `Enabled=false`，之后「查在线 / 添加为联系人 / 发送」全点不动；而且点外面不会关，人就卡死在那一屏。——改成**非模态编辑窗**（`Show(this)`）：面板不再禁用，点到面板其它按钮时编辑窗自动收起、这次点击继续落到按钮上。
- **② 编辑窗按 Enter 不保存，输入被丢掉**：`NoteField` 的 Enter 只 `Close()`，没设 `DialogResult`，`ShowDialog` 返回 `Cancel`，调用方 `if (== DialogResult.OK)` 永远不成立 —— 所以 ID 永远是空的（查在线静默无反应、添加提示「ID 要 5 位数字」）、消息永远是空的（发不出去）。——改成输入**实时同步**回面板（`TextChanged`），Enter 收起并提交、Esc 还原原值，不再依赖 `DialogResult`。
- **③ 面板长高以后命中区没跟着走**：点输入框 → 面板从 423 长到 714，但 `BuildHits()` 只在 `SetState` 时算过一次（那时还是旧高度），底部输入框 / 发送按钮的命中区还停在 y≈342，用户点底部输入框 / 发送按钮全部点空。——`StepAnim` 每次改高度后重建命中区；并且**等长高动画结束再开编辑窗**（以前编辑窗开在旧位置，离输入框差 291px）。
- 顺手补的提示：ID 不合法点「查在线」提示「先填 5 位数字的 ID」；查完显示「● 在线，可以加 / ○ 没在线，也能先加」；空输入点发送提示「写一句再发」；空 ID 点「添加为联系人」会直接打开 ID 编辑窗。按钮文案「查找」→「查在线」，底部提示改成「点 ID / 备注框直接输入，回车确认」。
- **验证**：`.\test\build-tests.ps1` → **Test 207 / Check 229 全绿**（新增 3 条：空 ID 查在线提示、空 ID 添加提示 + 自动开编辑窗、空消息提示）。新增 `test/NoteClick.cs` 交互回归探针（真实鼠标 + 真实点击顺序，13 项全 PASS）：非模态编辑窗、输入实时同步、查在线、回车提交备注、添加成功、长高后编辑窗贴输入框、回车发送、历史态发送按钮 —— `.\test\NoteClick.exe`。
- **真机**：装机的 exe 上用真实鼠标走了一遍完整流程：＋联系人 → 点 ID 框输入 **93183** → 回车 → 「● 在线，可以加」→ 备注 **祥源** → 添加为联系人 → 面板切到和 93183 的聊天、联系人列表里显示「祥源」（`%APPDATA%\WorkCountdown\settings.json` 已落库）；截图 `test\visual\live-fix\`。**没有给 93183 发消息**，留给用户自己发。
- **装机**：`.\tools\install-dev.ps1` 编译替换并重启，PID 1880（11:09），FileVersion 3.3.0.0（版本号仍冻结，未打包、未改一图说明书）。
- **注意**：`dist\下班倒计时-v3.3.0.zip` 是 10:02 打的，里面还是带上面 3 个 bug 的 exe；用户下次说「发版」时要 +1 版本号、重新 `package.ps1` 并重出一图说明书。

### 2026-11-13 10:00 · 发版 v3.3.0（版本号 +1 / 打包 / 一图说明书）

用户原话：「打包更新版本号，以及说明书」。按发版流程把 3.2.0 之后攒下的改动一次发出去（**小纸条** + 小纸条面板放大 + 3.2 的气泡边线 / 无投影 / 退场 + 取消工资双击固定）。

- **版本号 3.2.0 → 3.3.0**：`src/Models.cs`（`AppInfo.Version`）、`src/AssemblyInfo.cs`（AssemblyVersion / FileVersion）、`package.ps1` 默认 `-Version`、`README.md` 当前版本、`design/manual-poster.html` 头部 + 页脚，全部改成 3.3.0 / 2026-11-13。日常约定不变：下次说「发版」再 +1。
- **打包**：`.\package.ps1` → `dist\下班倒计时-v3.3.0.zip`（1,627 KB）。包内 7 个文件 + `fonts\`：`WorkCountdown.exe`（366,592 B / FileVersion 3.3.0.0）、`一图说明书.png`（2400×6485）、`使用说明.txt`、`install.ps1` / `uninstall.ps1`、`安装.cmd` / `卸载.cmd`。`使用说明.txt` 补了「小纸条」一节、设置页数改七页、删掉早已不存在的「双击固定」。
- **一图说明书**：`design/manual-poster.html` 新增第 03 节「小纸条」（A 抽屉 / C 双栏两张实机图、本机 ID / 加联系人 / 8 条历史 / 边框闪光 / 尺寸字号 / 中继说明），设置节 六页 → **七页**（补第 7 页「纸条」），界面节工具栏补 `✈`、已知边界补小纸条中继；重出 **2400×6485** PNG（上一版 2400×5070）。顺手新建 `design/render-poster.ps1`：Chrome 无头 1.5x 截图 + 自动裁底部空白，以后不用再手敲命令、手动量高度。
- **验证**：`.\test\build-tests.ps1` → **Test 207 / Check 226 全绿**；`dist\pack\install.ps1` 实跑安装 → FileVersion 3.3.0.0、exe 哈希与 `dist\WorkCountdown.exe` 一致、桌面快捷方式已更新；真机 PostMessage 点 ✈ → 小纸条面板 588×423 正常出图（`test/visual/release-330/`）；卡片右上角五颗图标 `✈ ¥ ⚙ ↻ ›` 都在。
- **装机**：`.\tools\install-dev.ps1 -NoBuild` 重启后 PID 32952（10:02），FileVersion 3.3.0.0。
- 未提交 git（HEAD 仍 `fd48196`，工作区未提交是现状）；`.handoff/` 归档见 HANDOFF。

### 2026-11-12 20:52 · 小纸条面板放大（聊天字太小 → 尺寸 / 字号按 DIP 走）

用户反馈：小纸条面板里聊天文字太小看不清，要适当放大面板和字号。

- **根因**（`src/NotePanelForm.cs`）：`u = card.Width / 420f` 把 96 DPI 设计稿（392×282 DIP）当成「卡片 420 宽」再缩到实际卡片 280 DIP，整体缩到 2/3；字号 `Pt(px)` 又除以 DPI，正文只剩 **6.25pt**（150% 下 12.5px），比卡片正文 9.5pt 小一半，所以看不清。
- **改法**：`u = scale`，面板尺寸和字号都按 DIP 走、和卡片（280 DIP 宽）同一个坐标系。150% 下：抽屉式 **588×423 物理像素**（392×282 DIP，历史态 476 DIP = 714px），双栏 **705×447**（历史态 512 DIP = 768px）；聊天正文 9.375pt（18.75px）、标题 10.5pt、时间/说明 7.1–8.6pt，和卡片正文 9.5pt 同级。
- **两个健壮性修正**（面板变宽后小屏会碰到）：① 左右空间都不够时不再固定开右边，改成「右边够→右边，否则左边够→左边，都不够→选空间大的一侧」再 clamp 回屏内；② 长高到历史态会顶出屏幕底边时，新增 `TopForHeight()` 把窗口整体上移，历史 8 条不会被裁。
- **测试**：`.\test\build-tests.ps1` → **Test 207 / Check 226 全绿**。Check 新增 2 条（面板尺寸只跟 DPI 走、聊天正文 ≥ 9pt），原「按卡片比例」两条改成 DIP 断言。
- **出图 / 真机**：`NoteShot.exe` 重出 A/C 四状态（588×423 / 705×768）；装机的 exe 上 PostMessage 点 ✈ → 面板窗口实测 **588×423**（改前 392×282），PrintWindow 抓图文字清晰（`test/visual/after-note/live-*.png`）。
- **文档 / 图**：README「小纸条」补面板尺寸 / 字号说明、断言数改 226；`note-drawer.png` / `note-columns.png` / `note-flash.png` 按新尺寸重出。
- **装机**：`.\tools\install-dev.ps1` 已替换并重启，FileVersion 3.2.0.0，PID 4504（20:52）；未升版本、未打包、未改一图说明书。

### 2026-11-12 · 开发流程调整（不算产品改动）

- 新增 `tools/install-dev.ps1`：编译 → 停掉旧进程 → 覆盖 `%LOCALAPPDATA%\Programs\WorkCountdown\WorkCountdown.exe` → 重启，一条命令完成日常装机；日常不再跑 `package.ps1`。
- 新增本文件 `CHANGELOG.md`；`HANDOFF.md` 增加「工作约定」一节。
- 验证：`tools\install-dev.ps1` 跑通，编译 → 覆盖 exe → 重启，FileVersion 3.2.0.0、PID 15248 正常起来（11:02）。

### 2026-11-12 20:30 · 小纸条（会话功能）实现完成（版本仍 v3.2.0，未发版）

用户确认后按「A/C 两套 + 设置里切换 + 贴边闪光 + 公共中继 + 8 条消息」实现：

- 新增 `src/NoteRelay.cs`：手写 MQTT 3.1.1（TCP，不引第三方库），默认 `broker.hivemq.com:1883`；按 5 位 ID 订阅收件箱 `xzt/v1/msg/<id>`、retained 在线状态 `xzt/v1/presence/<id>`（按 ID 探在线）、15s 心跳、断线 10s 重连。
- 新增 `src/NotePanelForm.cs`：分层窗小纸条面板，**A 抽屉式 / C 极简双栏**两种布局；联系人胶囊（未读徽标）、hover/点选 → 最后一条 + 输入框、点输入框长高展开 **8 条历史**、加联系人页（5 位 ID + 查在线 + 备注）、行内编辑器回车发送；打开/高度/逐行淡入/收起动画；尺寸与字号按卡片宽度等比（面板高 = 卡片高 282 设计像素）。
- `src/Models.cs`：`NoteSettings / NoteContact / NoteMessage / NoteThread`；本机 5 位 ID 生成与校验、每对 ID 只留 **8 条**、未读计数、备注 ≤8 字、会话缺联系人自动补（显示 ID）、`Settings.Normalize` 迁移老配置。
- `src/Widget.cs`：卡片右上角第 5 颗图标 **✈（¥ 左边）** + 未读点；**贴边闪光**（沿卡片圆角边框 1.5px 亮边 + 外发光，1.3s 两次脉冲；未读每 5s 呼吸）；打开/关闭面板；收到消息落库、置未读、闪边框、自动加陌生人联系人；`GlyphRect` 改成动画途中也能点中图标。
- `src/SettingsForm.cs`：第 7 页「纸条」（样式 A/C、本机 ID 复制/重新生成、公共中继地址+端口+测试连接、联系人增删改）；页签宽度 84→64。
- 测试：**Test 207 / Check 224 全绿**；新增 `test/NoteShot.cs`（A/C 四状态 + 闪光出图）、`test/RelayProbe.cs`（两 ID 互发）、`test/NoteSend.cs`（给装机实例发一条）。
- 真机验证：公共 MQTT 两个 ID 互发成功；给装机实例发纸条 → 收到、卡片边框闪光、面板未读徽标/已读清零、A 抽屉面板可打开并查看消息；设置 → 纸条 页离屏渲染正常；测试产生的临时会话已从用户配置里清掉。
- 未打包 zip、未改一图说明书、未升版本号；README 已补「小纸条」章节。
### 2026-11-12 19:20 · 小纸条设计稿 v2（按用户确认改，仍未改产品代码）

用户确认：**A 抽屉式 + C 极简双栏都做、在设置里切换**；**闪光贴着圆角边框**；**公共中继**；**8 轮 = 一共 8 条消息**。

- `design/note/note.html`：A/C 两套都保留（B 便签纸标为备选）；历史从「8 轮 = 16 条」改为 **8 条消息**；闪光从角落圆点改成 **贴边亮边**，并做了 3 种贴边样式（①整圈亮边 / ②边框扫光 / ③四角弧光，默认①），顶部可切。
- 新增 `design/note/settings-note.html`：设置第 7 个页签「纸条」设计稿（样式 A/C、本机 ID、公共中继、联系人）。
- 新增对比图：`shots/sheet-a.png`、`sheet-c.png`、`shots/flash-options.png`、`shots/settings-note.png`；`render-note.ps1` 同步支持闪光三样式与设置页出图。
- 中继已验证：本机实测 `broker.hivemq.com:1883`、`test.mosquitto.org:1883`、`broker.emqx.io:1883` 均可连（MQTT CONNACK `00 00`），默认用 hivemq 公共 broker，设置里可改。
- `design/note/NOTES.md` 重写：决策记录、A/C 对照、贴边闪光时序、公共 MQTT 协议（主题 / presence / 离线 / 隐私）、代码落点。
- 状态：未改 `src/`、未编译、未装机，版本仍 `v3.2.0`；下一步开始写代码。

### 2026-11-12 · 小纸条（会话功能）· 设计稿 v1（未改产品代码）

- 新增 `design/note/note.html`：三版可交互设计稿（**A 抽屉式 / B 便签纸 / C 极简双栏**），六个状态（入口 / 未读闪光 / 会话选择 / 最后一轮 + 输入框 / 展开 8 轮历史 / 加联系人），打开就能点、能 hover、能发消息、能加联系人，动画是真实 CSS 过渡。
- 新增 `design/note/NOTES.md`：需求 → 设计落点对照、三版取舍、尺寸与时长、**待确认**（传输方案 / 8 轮定义 / ID 规则 / 离线 / 隐私）、实现时的代码落点。
- 新增 `design/note/render-note.ps1`（Chrome 无头出状态图）与 `design/note/shots/`（`v-{a,b,c}-{state}.png` + 三张对比长图 `sheet-*.png` + 闪光 `flash.png`）。
- 状态：**设计稿待用户确认**；未改 `src/`、未重新编译、未装机，版本仍 `v3.2.0`。

### 2026-11-12 · v3.2.0 产品改动（已随 v3.2.0 装机）

- **取消工资卡片双击固定**：删除 `UiSettings.salaryPinned`、`Widget.salaryPinned` / `salaryClickHandled` / `salaryPinBeforeClick` / `OnDoubleClick` / `ToggleSalaryPin` / `SetSalaryPinned`；`¥` 只剩单击展开 / 收起，面板右边改「单击收起」，启动不再恢复展开态，老配置里的 `salaryPinned` 被忽略。（`src/Widget.cs`、`src/Models.cs`）
- **右键胶囊菜单加主题色细边框**：四颗胶囊 + 长开卡片统一 `accent` 1 DIP 细线，常态 / 悬停 / 已置顶 / 长开透明度 0.46 / 0.58 / 0.66 / 0.72。（`src/BubbleMenuForm.cs`）
- **去掉气泡投影**：删除 `DrawShadow` 与投影位图缓存，`ShadowPadDip=20` 收紧为 `PadDip=14`（留 12 DIP 滑入余量）。（`src/BubbleMenuForm.cs`）
- **气泡消失动画**：`ExitMs=180` 淡出 + 以贴卡片那条边为锚点缩回，关窗后再执行点击动作；`IsClosing` 让淡出期间的右键不再被吞。（`src/BubbleMenuForm.cs`、`src/Widget.cs`）
- 测试 / 出图：Test 191、Check 210 全绿；新增 `test/BubbleExitShot.cs`；`README.md`、`HANDOFF.md` 已同步；一图说明书与 zip 为发版时产物（本次已按旧流程出过 v3.2.0）。
