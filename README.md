<div align="center">

# 《Am I Nima》简体中文汉化补丁 v2.1

![Source](https://img.shields.io/badge/Source-v2.1-32e79a?style=flat-square)
![Framework](https://img.shields.io/badge/Framework-BepInEx_5.x_%2B_XUnity-blue?style=flat-square)
![Plugin](https://img.shields.io/badge/NimaChineseSearch-2.1.0-orange?style=flat-square)
[![License](https://img.shields.io/badge/License-MIT-lightgrey?style=flat-square)](LICENSE)

简体中文剧情、系统界面与场景重绘，支持中文模糊搜索、F8 原文对照和游戏内汉化署名。

[安装与构建](#安装与构建) ｜ [操作说明](安装与使用说明.txt) ｜ [发行包](https://github.com/Boolean137/Am-I-Nima-CHS/releases) ｜ [问题反馈](https://github.com/Boolean137/Am-I-Nima-CHS/issues)

</div>

> [!NOTE]
> 本页介绍 v2.1 源码。`Am_I_Nima_CHS_Patch_v1.0.zip` 是构建时使用的基础运行时包；只解压它仍是 v1.0。源码包不包含 BepInEx、中文字体或编译后的 DLL，需按下方步骤安装。

## v2.1 新增

开局地下室软木板采用中文重绘图，保留视力表原样，按 F8 可对照英文原图。它与日/夜日记共用定点贴图替换，进入对应场景时生效。

主菜单「制作人员」和结局致谢新增“简体中文汉化补丁”小节，署名原作者 **Azure (Boolean137)** 与汉化补充作者 **Cec1c**；标题版本号旁也显示简洁的补丁作者标识。致谢小节沿用游戏原有样式和排列。

## 汉化内容

| 内容 | 本次更新 |
| --- | --- |
| 探索与剧情 | 补齐审计清单中的 73 条探索交互、66 条 Ink 剧情/心理/结局文本，保留富文本和语音指令 |
| 词卡 | 保留原有 445 条译名，新增 19 条缺失词卡和 4 条空格变体 |
| 系统界面 | 补齐 166 条非人名 UI 清单条目：暂停、设置、存读档、教程、排序、历史记录、结局与梦境提示；制作人员真实姓名保留原文 |
| 日记 | 日间荧光黄绿、夜间冷青双版本重绘，简体正文配手绘涂鸦；F8 可对照对应英文原图 |
| 地下室软木板 | 开局场景中文重绘，保留原视力表；F8 可对照英文原图 |
| 长文本 | 翻译字符上限由 200 提高到 2500，解决长台词被跳过的问题 |
| 分类筛选 | 将中文显示类别临时转换为游戏内部英文类别，筛选结束后恢复显示文字 |

新增剧情保存在 `05_Exploration_and_Extra.txt`，原 `04_Dialogue_and_Choices.txt` 保持不变。此处的覆盖数对应源码与资产审计清单。

## 游玩与解谜

游戏语言设为 **English**。默认显示纯中文词卡；按 **F8** 显示“中文译名 + 英文原词”，再次按下恢复纯中文。已显示的词卡和后续出现的词卡都随模式变化，内部英文词语、组合逻辑与存档键保持不变。模式在每次启动游戏时恢复默认。

日记与地下室软木板也跟随 F8：中文模式显示对应重绘图，双语模式显示对应英文原图；日记自动匹配日/夜版本。插件只替换这三张指定素材。探索中的英语双关线索保留英文，恐龙冷笑话附简短原梗，便于自行推理。说明文档不列出密码答案。

**Alt+T** 是 XUnity 的原文/译文切换键，用于剧情和 UI 文本。词卡、日记和软木板由本插件管理，使用 F8 对照；汉化作者署名保持显示。

搜索保留原版英文及同义词命中，并支持：

- 中文全词或部分字：`妈妈`、`妈`。
- 空格多词：`番茄 男`。
- 跳字子序列：`海学家` 匹配 `海洋生物学家`。
- 英文原词及忽略部分标点的匹配。

## 安装与构建

需要 Windows、已安装的游戏、.NET SDK（包含 Roslyn 编译器）以及 v1.0 基础包。关闭游戏后，在仓库目录打开 PowerShell：

```powershell
.\tools\build_and_install.ps1 `
  -GameDir 'D:\SteamLibrary\steamapps\common\Am I Nima' `
  -BaseZip 'C:\Downloads\Am_I_Nima_CHS_Patch_v1.0.zip'
```

将 `BaseZip` 改为实际下载路径。游戏目录已有完整运行时时可省略 `-BaseZip`。脚本自动选择已安装的稳定版 .NET SDK，引用游戏的 Managed DLL 直接编译单文件插件，然后同步词库、`zh/Texture/*.png` 和配置，并校验安装文件的 SHA256。日间日记、夜间日记与软木板三图均须存在；成功时输出 `Compile PASS` 和 `Install PASS`。

脚本不会修改游戏的 `Assembly-CSharp.dll` 或其他原版资产；安装文件位于 `BepInEx` 及运行时加载器/字体路径。再次执行会更新本补丁的同名文件和翻译配置。已有 **2.1.0.0** 插件时可加 `-SkipCompile`，仅同步数据；从 v2.0 升级需重新编译。

> [!IMPORTANT]
> 构建需要游戏当前版本的 `Am I Nima_Data\Managed`。更新游戏后应重新编译并确认运行效果。保持 `EnableTextureTranslation=False` 和 `EnableTextureScanOnSceneLoad=False`；日记和软木板由插件定点替换，无需开启全局贴图扫描。

### 在临时目录演练

通过 `-ManagedDir` 引用现有游戏 DLL，无需复制整个游戏。以下命令只把补丁安装到临时目录：

```powershell
$trial = Join-Path $env:TEMP 'nima-chs-v2-trial'
.\tools\build_and_install.ps1 `
  -GameDir $trial `
  -ManagedDir 'D:\SteamLibrary\steamapps\common\Am I Nima\Am I Nima_Data\Managed' `
  -BaseZip 'C:\Downloads\Am_I_Nima_CHS_Patch_v1.0.zip'
```

临时安装不含游戏可执行程序。实际运行时可查看 `BepInEx\LogOutput.log` 中的 `NimaChineseSearch v2.1.0 loaded`、F8 状态和加载错误。

### 卸载

移除本补丁安装的 `BepInEx`、`winhttp.dll`、`doorstop_config.ini`、`arialuni_sdf_u2022` 和 `.doorstop_version` 可恢复原版。存档不在这些路径中。若同时安装了其他 BepInEx 插件，保留共用运行时，只移除本补丁插件、词库与贴图，并恢复原翻译配置。

## 单独使用搜索增强

插件仍会索引 `BepInEx/Translation/<语言>/Text/*.txt`，支持现有多语种词库。`zh` 目录还用于 v2 的中文词卡显示；词卡字体依赖基础包提供的 XUnity 字体回退。

希望保留原版词卡、剧情和场景图，只增加中文搜索时：将 `01_Elements.txt` 放到 `BepInEx/Translation/search/Text/`，移除本补丁的 `Translation/zh` 目录和 XUnity 翻译插件，保留 BepInEx 与 `NimaChineseSearch.dll`。此时没有中文词卡显示和场景贴图替换，游戏内作者署名仍会显示；输入框和署名汉字仍需字体支持。其他语言词库的既有搜索行为保持兼容。

## 维护与验证

| 路径 | 用途 |
| --- | --- |
| `zh/Text/01_Elements.txt` | 词卡译名与中文显示首选项 |
| `zh/Text/02_Speakers.txt` | 说话人 |
| `zh/Text/03_UI_and_Regex.txt` | 系统 UI、教程与动态文本正则 |
| `zh/Text/04_Dialogue_and_Choices.txt` | 原版主剧情词库 |
| `zh/Text/05_Exploration_and_Extra.txt` | 新增探索与漏翻剧情 |
| `NimaChineseSearch.cs` | 搜索、分类保护、F8、指定贴图替换与游戏内署名；无需 NuGet |
| `config/AutoTranslatorConfig.ini` | 随补丁安装的翻译配置 |
| `tools/validate_translations.py` | 覆盖率、转义、标签、重复键及原主词库校验 |

词库使用 UTF-8 无 BOM；内部等号写作 `%3D`，换行写作字面 `\n`，回车写作 `\r`。原生开放标签按原文顺序保留，校验报告会列出其来源行。权威审计清单由游戏资产提取，保存在仓库外：

```powershell
python .\tools\validate_translations.py --manifest 'C:\audit\missing_texts_manifest.json'
.\tools\test_plugin.ps1 -InstalledDir $trial `
  -ManagedDir 'D:\SteamLibrary\steamapps\common\Am I Nima\Am I Nima_Data\Managed'
```

插件离线测试读取真实游戏类型，覆盖搜索匹配、类别转换/恢复、三种贴图名称判定和 8 处目标方法签名。词库校验也检查三条多行教程的 CRLF 与纯 LF 兼容键。F8 按键、异步本地化、文字布局、日记/软木板显示及致谢滚动需在游戏中验收。

日记图采用图像模型生成、逐字校对的手绘涂鸦层，使用 Pillow + NumPy 确定性合成简体正文和日/夜调色。正文默认使用 Windows 的 `STKAITI.TTF`。官方空白底图与涂鸦源层保存在仓库外；准备好 `ja_BlankDiary.png` 和经过校对的透明 `scrawl_overlay_zh.png` 后可重建：

```powershell
python -m pip install Pillow numpy
python .\tools\generate_diary_png.py --base 'C:\audit\ja_BlankDiary.png' --scrawl 'C:\audit\scrawl_overlay_zh.png' --mode day
python .\tools\generate_diary_png.py --base 'C:\audit\ja_BlankDiary.png' --scrawl 'C:\audit\scrawl_overlay_zh.png' --mode night
```

默认分别输出 `zh/Texture/DiaryPages.png` 和 `zh/Texture/DiaryPages_Night.png`。可用 `--font` 指定正文字体，用 `--output` 指定输出路径。省略 `--scrawl` 时使用 `FZSTK.TTF` 生成字体涂鸦草稿，可用 `--graffiti-font` 更换；最终手绘版本需传入已校对的涂鸦层。更换字体或涂鸦源层后应重新检查文字与排版。

欢迎通过 [Issues](https://github.com/Boolean137/Am-I-Nima-CHS/issues) 反馈漏翻、错译和布局问题，附英文原文与所在场景；词库修订可提交 [Pull Request](https://github.com/Boolean137/Am-I-Nima-CHS/pulls)。

## 制作与致谢

- **原版汉化 / 统筹 / 校对**：**Azure ([Boolean137](https://github.com/Boolean137/Am-I-Nima-CHS))**
- **汉化补充 / v2.0+ 完善与贴图重绘**：**Cec1c**
- 技术顾问与流程指导：Google Gemini
- 原版文本本地化辅助：Gemini 4 Carbon
- 开源组件：[BepInEx](https://github.com/BepInEx/BepInEx)、[XUnity.AutoTranslator](https://github.com/bbepis/XUnity.AutoTranslator)、[Harmony](https://github.com/pardeike/Harmony)

仓库代码沿用 [MIT 许可证](LICENSE)；游戏素材及所需运行时、字体的权利归各自权利人所有。
