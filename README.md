<div align="center">

<img src="assets/icon.png" alt="Am I Nima 游戏原生图标" width="128" height="128" />

# 《Am I Nima》简体中文汉化补丁

[![Release](https://img.shields.io/github/v/release/Cec1c/Am-I-Nima-CHS?style=flat-square&label=Release&color=32e79a)](https://github.com/Cec1c/Am-I-Nima-CHS/releases/latest)
[![Stars](https://img.shields.io/github/stars/Cec1c/Am-I-Nima-CHS?style=flat-square&label=Stars&color=ffd33d)](https://github.com/Cec1c/Am-I-Nima-CHS/stargazers)
![框架：BepInEx 5.x + XUnity](https://img.shields.io/static/v1?label=%E6%A1%86%E6%9E%B6&message=BepInEx%205.x%20%2B%20XUnity&color=2563EB&style=flat-square)
![插件：NimaChineseSearch v2.6.0](https://img.shields.io/static/v1?label=NimaChineseSearch&message=v2.6.0&color=F97316&style=flat-square)
![平台：Windows / Steam](https://img.shields.io/static/v1?label=%E5%B9%B3%E5%8F%B0&message=Windows%20%2F%20Steam&color=1B2838&style=flat-square&logo=steam&logoColor=white)
[![License](https://img.shields.io/github/license/Cec1c/Am-I-Nima-CHS?style=flat-square&label=License&color=2563EB)](LICENSE)

基于 [Boolean137/Am-I-Nima-CHS](https://github.com/Boolean137/Am-I-Nima-CHS) 的《Am I Nima》全量简体中文汉化补充版，补全探索、剧情、系统界面与场景手绘贴图，支持中文模糊搜索与 **F8 无缝中英双语 / 原图实时切换**。

[一键安装](#一键安装推荐) ｜ [重绘对比](#重绘效果预览无剧透) ｜ [F8 无缝切换](#f8-无缝切换与中文搜索) ｜ [下载发行包](https://github.com/Cec1c/Am-I-Nima-CHS/releases/latest) ｜ [问题反馈](https://github.com/Cec1c/Am-I-Nima-CHS/issues)

</div>

> [!NOTE]
> 本仓库 Fork 自原作者 Azure 的 [Boolean137/Am-I-Nima-CHS](https://github.com/Boolean137/Am-I-Nima-CHS)，在完整保留 v1.0 主剧情词库的基础上，融合上游 v1.1 的前置翻译、手写体与历史记录修复，升级至 v2.6。
> 普通玩家请前往 [Releases 最新版](https://github.com/Cec1c/Am-I-Nima-CHS/releases/latest)，展开页面底部 **Assets**，下载 **`Am_I_Nima_CHS_Patch_v2.6.zip`**，解压即可使用；**不要下载 `Source code (zip)`**。

## 重绘效果预览（无剧透）

以下两张对比图均避开剧情正文与谜题密码。贴图由图像模型贴合原手绘风格重绘，再手工精修字形细节；点击图片可查看完整尺寸。

![地下室软木板：左侧原版英文，右侧中文重绘，下方展示三处局部放大](assets/compare-corkboard.png)

地下室软木板保留原视力表，翻译海报与便签上的文字，并保留暗冷光影与手绘质感。图中提供三处放大对照。

![日记左下角涂鸦局部：左侧英文原图，右侧中文重绘，画面已避开剧情正文](assets/compare-diary-crop.png)

这里只展示日记左下角的涂鸦与纸面质感。完整日记同时提供日间荧光黄绿、夜间冷青两个版本，随游戏场景自动匹配。

## 一键安装（推荐）

适用于 Windows / Steam 官方 **V1.0.19**，向下兼容旧版游戏，无需安装开发工具。

1. 从 [Releases 最新版](https://github.com/Cec1c/Am-I-Nima-CHS/releases/latest) 下载 **`Am_I_Nima_CHS_Patch_v2.6.zip`**。
2. 关闭游戏。在 Steam 中右键游戏，选择「管理 → 浏览本地文件」，将压缩包内**全部内容解压覆盖至游戏根目录**，与 `Am I Nima.exe` 放在同一级，不要再套一层补丁文件夹。
3. 确认游戏语言为 **English**，正常启动游戏即可游玩。

> [!IMPORTANT]
> 补丁通过 **BepInEx + XUnity.AutoTranslator + Harmony** 以纯外挂方式加载，不修改游戏任何原版文件与存档，便于兼容 Steam 后续小更新。游戏语言必须设为 **English**；游戏更新后请确认补丁运行效果。

卸载时关闭游戏，删除本补丁安装的 `BepInEx`、`winhttp.dll`、`doorstop_config.ini`、`arialuni_sdf_u2022` 和 `.doorstop_version` 即可恢复原版，存档不受影响。若同时使用其他 BepInEx 插件，保留共用运行时，只移除本补丁插件、词库与贴图，并恢复原翻译配置。

压缩包内的 [安装与使用说明.txt](安装与使用说明.txt) 可离线查阅安装、操作和排查方法。

## F8 无缝切换与中文搜索

游戏中的英文双关与贴图细节有时需要对照原文。游玩途中随时按 **F8**，无需重启或读档：

- **词卡立即切为双语**：已显示和后续出现的概念词卡显示「中文译名 + 英文原词」。
- **场景贴图实时切回原图**：当前打开的日间 / 夜间日记、地下室软木板原地切回对应英文素材。
- **再按一次 F8 恢复中文**：词卡恢复纯中文，日记与软木板恢复中文重绘图。

每次启动游戏默认使用纯中文模式。切换仅影响显示，不改动内部英文逻辑、合成规则与存档键。

按下 F8 后，右上角会显示约 2 秒的当前模式提示。隐藏或因筛选收起的词卡、暂未激活的日记与软木板也会同步切换，再次显示时沿用当前模式。

**Alt+T** 切换 XUnity 管理的系统 UI 原文 / 译文。v2.5 在游戏生成对话和选项前完成翻译，这部分文字保持中文。词卡、日记和软木板使用 F8 对照，游戏内汉化作者署名保持显示。

中文搜索保留英文原词与原版同义词命中，同时支持：

| 输入方式 | 示例 |
| --- | --- |
| 中文全词 / 部分字 | `妈妈`、`妈` |
| 空格分隔多词 | `番茄 男` 匹配 `番茄男孩` |
| 跳字子序列 | `海学家` 匹配 `海洋生物学家` |
| 忽略部分标点 | 兼容英文词语中的连字符等部分标点 |

探索中的英语双关线索保留原词，恐龙冷笑话附简短原梗，方便自行推理；文档不列出密码答案。

## v2.6 完整汉化与改进一览

| 内容 | 更新范围 |
| --- | --- |
| v2.6 官方 V1.0.19 适配 | 补齐 **217 条**拼写修正、措辞微调及新增条件对话 / 选项，独立存入第 8 份词库；基于 V1.0.19 重编并验证 17 处钩子与 3 张重绘贴图兼容，保留旧键以兼容旧版 |
| v2.5 前置翻译 | 对话与选项在显示前翻译，避免先出现英文再替换；保留词库中的 Febucci 动态特效与富文本标签 |
| v2.5 字体 | Nima 内心独白使用杨任东竹石体；优先从系统中文字体生成动态 CJK 回退，随新文字补充字形，并校准存档槽位字高；没有可用系统字体时沿用 arialuni 回退 |
| v2.5 词库融合 | 新增 8 条隐藏 / 变体词卡、62 条 UI 变体和 479 条上游 v1.1 对话增量，独立存入第 7 份词库；原主剧情文件字节保持不变 |
| v2.5 历史记录与分类 | 修复 15 格 Word History 复用时旧本地化事件写回旧词；兼容身体 / 肉体、生死 / 生与死、预言 / 预兆两套分类译名 |
| F8 热键修复 | 修复默认 BepInEx 配置（`HideManagerGameObject = false`）下 Unity 2022 销毁管理器后 F8 无响应的问题，改由独立持久化宿主监听；无需修改配置 |
| F8 切态与提示 | 同步刷新隐藏 / 筛选缓存词卡和未激活贴图，补全 `DiaryController.FadeIn` 挂钩；按键后右上角显示约 2 秒状态提示，暂停时也会正常消失 |
| 富文本剧情全量补齐 | 新增独立词库 `zh/Text/06_RichText_Dialogue.txt`，补齐全游戏 **383 条**含 `<b>` / `<i>` / `<size>` / `<color>` / `<br>` 等 TMP 富文本标签的剧情键位，完整保留加粗、斜体、字号、变色与分行排版，消除富文本台词漏回英文的问题 |
| 官方 V1.0.8 适配 | 新增 **3 个番茄男孩词卡**，补齐 **32 条官方纠错与修订剧情键位**，同时向下兼容旧版游戏；基于新版游戏重新编译验证 |
| 探索与剧情 | 补齐审计清单中的 **73 条探索交互 + 66 条 Ink 剧情 / 心理 / 结局文本**，保留富文本与语音指令，存入 `05_Exploration_and_Extra.txt`；原版 `04_Dialogue_and_Choices.txt` 保持不变 |
| 概念词卡 | 保留原有 **445 条**译名，新增 **19 条**缺失词卡与 **4 条**空格变体 |
| 系统界面 | 补齐 **166 条非人名 UI 条目**，覆盖暂停、设置、存读档、教程、排序、历史记录、梦境与结局提示；制作人员真实姓名保持原文 |
| 场景与日记重绘 | 日间荧光黄绿、夜间冷青双版日记与地下室软木板中文重绘；保留视力表原样，三图定点替换，支持 F8 实时切回原图 |
| 底层缺陷修复 | `MaxCharactersPerTranslation` 从 200 提高至 2500，修复长台词跳过；修复中文分类筛选失效；以 TMP 原生零宽字符 `\u200B` 替换 `\u180E`，消除前缀缺字方框 |
| 游戏内汉化署名 | 主菜单「制作人员」与结局滚动致谢沿用原生样式，新增「简体中文汉化补丁」区块；主标题版本号旁追加单行署名 |

上述文本数量对应源码与游戏资产审计清单。

## 更新日志

- **v2.6**：适配官方 Steam V1.0.19，新增独立第 8 份词库，补齐 217 条拼写、措辞、条件对话与选项增量；基于新版游戏重编并保留全部既有功能，向下兼容旧版。
- **v2.5**：融合 Azure 上游 v1.1 的前置对话 / 选项翻译、专属手写体与 Word History 修复；增加动态 CJK 回退、479 条独立对话增量及词卡 / 设置变体，保留 v2.4 的全部 F8、贴图、搜索与署名功能。
- **v2.4**：修复默认 BepInEx 配置（`HideManagerGameObject = false`）下 Unity 2022 销毁管理器导致 F8 无响应的问题，改用独立持久化热键宿主；切态覆盖隐藏词卡与未激活贴图，补全 `DiaryController.FadeIn` 挂钩，并增加右上角约 2 秒状态提示。
- **v2.3**：全量补齐 383 条 TMP 富文本剧情键位，保留原文强调样式与分行排版；插件同步升级至 v2.3.0，并修复制作人员/结局滚动致谢页静态布局下汉化署名与原名单重叠的问题。

## 单独使用搜索增强

插件索引 `BepInEx/Translation/<语言>/Text/*.txt`，兼容现有多语种词库；`zh` 目录还用于中文词卡与前置对话翻译，其他语言目录只提供搜索索引。

只需要中文 / 模糊搜索、希望保留英文原版词卡、剧情和场景图时：

1. 使用发行包完成安装，或按下文从源码构建并安装。
2. 关闭游戏，将游戏目录中的 `BepInEx/Translation/zh/Text/01_Elements.txt` 复制到新建的 `BepInEx/Translation/search/Text/`。源码中的同名文件 `zh/Text/01_Elements.txt` 也可使用。
3. 移除本补丁的 `BepInEx/Translation/zh` 目录和 `BepInEx/plugins/XUnity.AutoTranslator` 翻译插件目录，保留 BepInEx 与 `BepInEx/plugins/NimaChineseSearch.dll`。

此模式不显示中文词卡、不替换场景贴图，其他语言词库的既有搜索行为保持兼容。游戏内作者署名仍会显示。有可用系统中文字体时，插件自动提供动态 CJK 回退；否则需自行保留中文字体支持。

## 从源码自行构建与维护

### 前置依赖与安装命令

需要 Windows、已安装的游戏、包含 Roslyn 编译器的 **.NET SDK**，以及 BepInEx / XUnity / 中文字体运行时。可先安装上方 v2.6 发行包取得完整运行时；也可向构建脚本提供 `Am_I_Nima_CHS_Patch_v1.0.zip` 基础包。源码包含手写字体；BepInEx / XUnity 运行时、arialuni 回退字体与编译后的 DLL 由发行包或基础包提供。

关闭游戏，在本源码仓库目录打开 PowerShell，替换实际路径后执行：

```powershell
.\tools\build_and_install.ps1 `
  -GameDir 'D:\SteamLibrary\steamapps\common\Am I Nima' `
  -BaseZip 'C:\Downloads\Am_I_Nima_CHS_Patch_v1.0.zip'
```

游戏目录已有完整运行时时省略 `-BaseZip`。基础包只用于提取运行时与字体；只解压 v1.0 基础包仍是旧补丁。

脚本自动选择已安装的稳定版 .NET SDK，引用当前游戏 `Am I Nima_Data\Managed` 下的 DLL 编译单文件插件，无需 NuGet。随后同步 8 份词库、`zh/Texture/*.png`、手写字体和配置，并校验安装文件 SHA256；日间日记、夜间日记和软木板三张图必须齐全。手写字体从 `fonts/YangRenDongZhuShiTi-2.ttf` 安装至 `BepInEx/plugins/YangRenDongZhuShiTi-2.ttf`。成功时输出 `Compile PASS`、`Install PASS` 和 `dictionaries: 8; custom textures: 3; handwriting font: YangRenDongZhuShiTi-2.ttf; SHA256 readback: PASS.`。

安装仅写入 BepInEx、运行时加载器和字体路径，不修改 `Assembly-CSharp.dll` 或其他原版资产；再次执行会更新本补丁的同名文件和翻译配置。目标目录已有**与当前源码一致的 2.6.0.0 插件**时，可加 `-SkipCompile` 仅同步数据；从 v2.5 或更早版本升级或插件源码有变化时应重新编译。游戏更新后也应重新编译并确认效果。

### 在临时目录演练

通过 `-ManagedDir` 引用现有游戏 DLL，无需复制整个游戏。以下命令只把补丁安装到临时目录：

```powershell
$trial = Join-Path $env:TEMP 'nima-chs-v26-trial'
.\tools\build_and_install.ps1 `
  -GameDir $trial `
  -ManagedDir 'D:\SteamLibrary\steamapps\common\Am I Nima\Am I Nima_Data\Managed' `
  -BaseZip 'C:\Downloads\Am_I_Nima_CHS_Patch_v1.0.zip'
```

临时安装不含游戏可执行程序。实际启动游戏后，可查看 `BepInEx\LogOutput.log` 中的 `NimaChineseSearch v2.6.0 loaded`、`NimaChineseSearch F8 hotkey listener active.`、F8 状态和加载错误。

### 配置与排查

| 配置 / 路径 | 用途 |
| --- | --- |
| `MaxCharactersPerTranslation=2500` | 避免长台词被跳过 |
| `IgnoreTextStartingWith=\u180e;\u200b;` | 跳过插件托管的词卡与署名文本，同时兼容旧前缀 |
| `EnableTextureTranslation=False`、`EnableTextureScanOnSceneLoad=False` | 保持全局贴图翻译与扫描关闭；三张指定素材由插件定点替换 |
| `FallbackFontTextMeshPro=arialuni_sdf_u2022` | 没有可用系统中文字体时的回退；字体文件位于游戏根目录 |
| `BepInEx/plugins/YangRenDongZhuShiTi-2.ttf` | Nima 内心独白手写体；随插件安装，缺失时日志告警 |
| `BepInEx/Translation/zh/Texture/` | 应包含 `DiaryPages.png`、`DiaryPages_Night.png`、`Basement_Corkboard.png` |

若补丁未加载，先检查解压目录是否与 `Am I Nima.exe` 同级、游戏语言是否为 English，再查日志。配置文件位于 `BepInEx/config/AutoTranslatorConfig.ini`。

### 仓库文件结构

| 路径 | 用途 |
| --- | --- |
| `assets/` | 游戏原生图标与无剧透对比图，用于本页展示 |
| `zh/Text/01_Elements.txt` | 词卡译名与中文显示首选项 |
| `zh/Text/02_Speakers.txt` | 说话人 |
| `zh/Text/03_UI_and_Regex.txt` | 系统 UI、教程与动态文本正则 |
| `zh/Text/04_Dialogue_and_Choices.txt` | 原版主剧情词库 |
| `zh/Text/05_Exploration_and_Extra.txt` | 新增探索与漏翻剧情 |
| `zh/Text/06_RichText_Dialogue.txt` | 383 条保留 TMP 标签的富文本剧情精确键 |
| `zh/Text/07_Upstream_v11_Dynamic_and_Variants.txt` | 479 条保留动态特效与拼写 / 标点变体的上游 v1.1 增量 |
| `zh/Text/08_V1019_Update_Delta.txt` | 官方 Steam V1.0.19 的 217 条对话 / 选项增量 |
| `fonts/YangRenDongZhuShiTi-2.ttf` | 杨任东竹石体原始字体，安装到插件目录 |
| `zh/Texture/` | 日间日记、夜间日记与地下室软木板中文重绘成品 |
| `NimaChineseSearch.cs` | 前置翻译、手写体 / CJK 回退、搜索、分类保护、历史记录修复、F8、贴图与署名；单文件插件 |
| `config/AutoTranslatorConfig.ini` | 随补丁安装的翻译配置 |
| `tools/build_and_install.ps1` | 编译、安装与 SHA256 回读 |
| `tools/validate_translations.py` | 覆盖率、转义、标签、重复键及原主词库校验 |
| `tools/test_plugin.ps1` | 已编译插件的托管逻辑与真实游戏目标签名校验 |
| `tools/generate_diary_png.py` | 日记正文合成、涂鸦叠加与日 / 夜调色 |
| `安装与使用说明.txt` | 发行包内的离线安装与操作说明 |

### 词库规则与校验

词库使用 **UTF-8 无 BOM**；内部等号写作 `%3D`，换行写作字面 `\n`，回车写作 `\r`。非注释行不能包含未转义的 `//`，否则 XUnity 会将后续内容当作行内注释截断。原生开放标签按原文顺序保留，校验报告会列出其来源行。权威审计清单由游戏资产提取，保存在仓库外；将下方清单路径换为本地实际路径。`--delta` 可选，用于校验 V1.0.8 的 3 条词卡与 32 条剧情增量；`--richtext` 可选，用于校验 383 条富文本剧情覆盖率，并追溯原生开放标签的清单行号。`--v1019` 可选，用于校验官方 V1.0.19 的 217 条增量均存在且译文非空，输出 `v1019_delta: 217/217`。省略这些可选参数仍会校验全部词库；`06_RichText_Dialogue.txt`、`07_Upstream_v11_Dynamic_and_Variants.txt` 与 `08_V1019_Update_Delta.txt` 的原生开放标签须与译文标签序列完全一致；第 7、8 份词库同时拒绝与前序文件及本文件内重复的键。`$trial` 对应上方已完成的临时安装目录。

```powershell
python .\tools\validate_translations.py --manifest 'C:\audit\missing_texts_manifest.json' --delta 'C:\audit\v108_delta_manifest.json' --richtext 'C:\audit\v23_richtext_manifest.json' --v1019 'C:\audit\v1019_delta_manifest.json'
.\tools\test_plugin.ps1 -InstalledDir $trial `
  -ManagedDir 'D:\SteamLibrary\steamapps\common\Am I Nima\Am I Nima_Data\Managed'
```

插件离线测试读取官方 V1.0.19 的真实游戏类型，覆盖 21 个搜索用例（含 V1.0.8 新词卡的中文、部分字与英文检索）、55 个类别转换 / 恢复用例（含新旧零宽前缀）、19 个贴图名称用例、17 处目标方法签名（含 `DiaryController.FadeIn`）和 4 组静态致谢坐标用例；另校验单一独立热键宿主、4 组模式提示文案、14 组对话归一化 / 标签用例、4 个对话钩子、479 条上游安装后增量与 217 条 V1.0.19 安装后增量、8 组字体路径隔离及 9 组 FontEngine 透传；验证纯搜索模式不翻剧情，长对话不进入短词卡索引。词库校验也检查三条多行教程的 CRLF 与纯 LF 兼容键。动态字体光栅化、前置翻译与历史记录复用、F8 按键与跨场景存活、状态提示、异步本地化、文字布局、日记 / 软木板显示及致谢滚动需在游戏中验收。

### 日记图重建

日记图使用经过逐字校对的图像模型手绘涂鸦层，配合 **Pillow + NumPy** 确定性合成简体正文与日 / 夜调色；正文默认使用 Windows 的 `STKAITI.TTF`。官方空白底图和涂鸦源层保存在仓库外，准备好 `ja_BlankDiary.png` 与已校对的透明 `scrawl_overlay_zh.png` 后执行：

```powershell
python -m pip install Pillow numpy
python .\tools\generate_diary_png.py --base 'C:\audit\ja_BlankDiary.png' --scrawl 'C:\audit\scrawl_overlay_zh.png' --mode day
python .\tools\generate_diary_png.py --base 'C:\audit\ja_BlankDiary.png' --scrawl 'C:\audit\scrawl_overlay_zh.png' --mode night
```

默认分别输出 `zh/Texture/DiaryPages.png` 与 `zh/Texture/DiaryPages_Night.png`，`--mode` 默认值为 `day`。可用 `--font` 指定正文字体、`--output` 指定输出路径。省略 `--scrawl` 时使用 `FZSTK.TTF` 生成字体涂鸦草稿，可通过 `--graffiti-font` 更换；最终手绘版本需传入已校对的涂鸦层。更换字体或源层后应重新检查文字与排版。

欢迎通过 [Issues](https://github.com/Cec1c/Am-I-Nima-CHS/issues) 反馈漏翻、错译和布局问题，附英文原文与所在场景；词库修订可提交 [Pull Request](https://github.com/Cec1c/Am-I-Nima-CHS/pulls)。

## 制作与致谢

- **原版汉化 / 统筹 / 校对**：**Azure ([Boolean137/Am-I-Nima-CHS](https://github.com/Boolean137/Am-I-Nima-CHS))**
- **v1.1 功能来源**：感谢 Azure 的前置翻译、手写字体接入思路与 Word History 修复；v2.5 在本插件中融合并保留既有功能。
- **手写字体**：杨任东竹石体，杨任东 / 任东视觉；字体内嵌许可为「授权全社会免费商用」。
- **汉化补充 / v2.0+ 完善、插件重构与贴图重绘**：**[Cec1c](https://github.com/Cec1c/Am-I-Nima-CHS)**
- 技术顾问与流程指导：Google Gemini
- 原版文本本地化辅助：Gemini 4 Carbon
- 开源组件：[BepInEx](https://github.com/BepInEx/BepInEx)、[XUnity.AutoTranslator](https://github.com/bbepis/XUnity.AutoTranslator)、[Harmony](https://github.com/pardeike/Harmony)

仓库代码沿用 [MIT 许可证](LICENSE)；游戏素材及运行时、字体的权利归各自权利人所有。
