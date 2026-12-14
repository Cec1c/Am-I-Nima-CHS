# Exercises the compiled plugin's managed logic with real game/BepInEx types.
# Unity native rendering, keyboard input and scene lifecycles require in-game verification.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$InstalledDir,
    [Parameter(Mandatory = $true)][string]$ManagedDir
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
foreach ($name in @('UnityEngine.CoreModule.dll', 'UnityEngine.dll', 'UnityEngine.UIModule.dll', 'UnityEngine.UI.dll', 'UnityEngine.TextRenderingModule.dll', 'UnityEngine.TextCoreFontEngineModule.dll', 'Unity.TextMeshPro.dll', 'Unity.Localization.dll', 'Assembly-CSharp.dll')) {
    [Reflection.Assembly]::LoadFrom((Join-Path $ManagedDir $name)) | Out-Null
}
foreach ($name in @('0Harmony.dll', 'BepInEx.dll')) {
    [Reflection.Assembly]::LoadFrom((Join-Path $InstalledDir "BepInEx\core\$name")) | Out-Null
}
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $InstalledDir 'BepInEx\plugins\NimaChineseSearch.dll'))
if ($assembly.GetName().Version -ne [version]'2.6.0.0') { throw 'Expected plugin assembly version 2.6.0.0.' }
$plugin = $assembly.GetType('NimaChineseSearch.NimaChineseSearchPlugin', $true)
$static = [Reflection.BindingFlags]'Static,NonPublic'
$instance = [Reflection.BindingFlags]'Instance,NonPublic'
$identity = $plugin.GetCustomAttributes([BepInEx.BepInPlugin], $false)[0]
if ($identity.GUID -cne 'com.nima.chinesesearch' -or $identity.Version -ne [version]'2.6.0') { throw 'Plugin identity changed.' }
$loader = $plugin.GetMethod('LoadTranslationFile', $static)
$translate = $plugin.GetMethod('TranslateDialogue', $static)
$exact = $plugin.GetField('_exactTrans', $static).GetValue($null)
$norm = $plugin.GetField('_normTrans', $static).GetValue($null)
$clean = $plugin.GetField('_cleanTrans', $static).GetValue($null)
$display = $plugin.GetField('_displayZhByKey', $static).GetValue($null)
$terms = $plugin.GetField('_termsByKey', $static).GetValue($null)
$fixture = [IO.Path]::GetTempFileName()
$longKey = 'A deliberately long dialogue fixture with more than sixty characters to verify full-length indexing.'
try {
    [IO.File]::WriteAllLines($fixture, [string[]]@(
        'Fixture search card=测试词卡',
        ($longKey + '=长句翻译'),
        'Line one\nLine two=第一行\n第二行',
        '"Punctuation" isn''t hard.=“标点”并不难。',
        'Plain fallback=纯文本回退',
        '<i>Tagged fallback</i>=<i>标签回退</i>',
        '<shake>Test effect!=<shake>测试特效！',
        '<speed%3D0.5>Slow text<speed%3D1>=<speed%3D0.5>慢速文字<speed%3D1>'
    ), [Text.UTF8Encoding]::new($false))
    $loader.Invoke($null, [object[]]@($fixture, $false)) | Out-Null
    if ($exact.Count -ne 0 -or $norm.Count -ne 0 -or $clean.Count -ne 0 -or $display.Count -ne 0) {
        throw 'Search-only dictionaries populated dialogue/display translations.'
    }
    if (!$terms.ContainsKey('FIXTURE SEARCH CARD') -or $terms.ContainsKey($longKey.ToUpperInvariant())) {
        throw 'Search-only length boundary changed.'
    }
    if ($translate.Invoke($null, [object[]]@('Fixture search card')) -cne 'Fixture search card') {
        throw 'Search-only mode translated dialogue.'
    }
    $loader.Invoke($null, [object[]]@($fixture, $true)) | Out-Null
    if ($terms.ContainsKey($longKey.ToUpperInvariant()) -or $display.ContainsKey($longKey)) {
        throw 'Long dialogue entered the short card indexes.'
    }
    $dialogueCases = @(
        @('Fixture search card', '测试词卡'),
        @($longKey, '长句翻译'),
        @("Line one`nLine two", "第一行`n第二行"),
        @("Line one`r`nLine two", "第一行`n第二行"),
        @(('“Punctuation” isn' + [char]0x2019 + 't hard.'), '“标点”并不难。'),
        @(('“Punctuation”' + [char]0x00a0 + 'isn' + [char]0x2019 + 't hard.'), '“标点”并不难。'),
        @('  "Punctuation" isn''t hard.  ', '“标点”并不难。'),
        @('<b>Plain fallback</b>', '纯文本回退'),
        @('Tagged fallback', '<i>标签回退</i>'),
        @('<shake>Test effect!', '<shake>测试特效！'),
        @('<speed=0.5>Slow text<speed=1>', '<speed=0.5>慢速文字<speed=1>'),
        @('  Unmatched <wave>text  ', '  Unmatched <wave>text  '),
        @('', ''),
        @($null, $null)
    )
    foreach ($case in $dialogueCases) {
        if ($translate.Invoke($null, [object[]]@($case[0])) -cne $case[1]) { throw "Dialogue translation mismatch: $($case[0])" }
    }
    # Isolate translation from Unity native font work; the scene gate/call paths are checked below.
    $plugin.GetField('_sceneHandwritingSynced', $static).SetValue($null, $true)
    foreach ($name in @('SetStoryTextPrefix', 'CreateContentViewPrefix', 'SplitDirtyPostfix', 'CreateChoicePrefix')) {
        $call = [object[]]@('<shake>Test effect!')
        $textIndex = 0
        if ($name -eq 'CreateContentViewPrefix') {
            $call = [object[]]@($null, '<shake>Test effect!')
            $textIndex = 1
        }
        $plugin.GetMethod($name, $static).Invoke($null, $call) | Out-Null
        if ($call[$textIndex] -cne '<shake>测试特效！') { throw "Dialogue hook mismatch: $name" }
    }
}
finally { Remove-Item -LiteralPath $fixture -Force }

# Load all eight installed dictionaries through the same file reader used at startup.
$textDir = Join-Path $InstalledDir 'BepInEx\Translation\zh\Text'
$dictionaries = @(Get-ChildItem -LiteralPath $textDir -Filter '*.txt' -File | Sort-Object Name)
if ($dictionaries.Count -ne 8) { throw 'Expected 8 installed dictionaries.' }
foreach ($dictionary in $dictionaries) { $loader.Invoke($null, [object[]]@($dictionary.FullName, $true)) | Out-Null }
$deltaCount = 0
foreach ($line in [IO.File]::ReadAllLines((Join-Path $textDir '07_Upstream_v11_Dynamic_and_Variants.txt'))) {
    if (!$line.Trim() -or $line.StartsWith('#') -or $line.StartsWith(';')) { continue }
    $entry = $line -split '=', 2
    $en = $entry[0].Replace('%3D', '=').Replace('\r', "`r").Replace('\n', "`n").Trim()
    $zh = $entry[1].Replace('%3D', '=').Replace('\r', "`r").Replace('\n', "`n").Trim()
    if ($translate.Invoke($null, [object[]]@($en)) -cne $zh) { throw "Installed upstream dialogue mismatch: $en" }
    $deltaCount++
}
if ($deltaCount -ne 479) { throw 'Expected 479 upstream dialogue additions.' }
$v1019Count = 0
foreach ($line in [IO.File]::ReadAllLines((Join-Path $textDir '08_V1019_Update_Delta.txt'))) {
    if (!$line.Trim() -or $line.StartsWith('#') -or $line.StartsWith(';')) { continue }
    $entry = $line -split '=', 2
    $en = $entry[0].Replace('%3D', '=').Replace('\r', "`r").Replace('\n', "`n").Trim()
    $zh = $entry[1].Replace('%3D', '=').Replace('\r', "`r").Replace('\n', "`n").Trim()
    if ($translate.Invoke($null, [object[]]@($en)) -cne $zh) { throw "Installed V1.0.19 dialogue mismatch: $en" }
    $v1019Count++
}
if ($v1019Count -ne 217) { throw 'Expected 217 installed V1.0.19 additions.' }

# Managed identity fixtures avoid native font creation/rasterization.
function New-FontIdentity([int]$id) {
    $font = [Runtime.Serialization.FormatterServices]::GetUninitializedObject([UnityEngine.Font])
    [UnityEngine.Object].GetField('m_CachedPtr', $instance).SetValue($font, [IntPtr]$id)
    return $font
}
$marker = New-FontIdentity 101
$cjk = New-FontIdentity 102
$unrelated = New-FontIdentity 103
$markerField = $plugin.GetField('_handwritingMarker', $static)
$cjkField = $plugin.GetField('_cjkMarker', $static)
$ttfField = $plugin.GetField('_handwritingPath', $static)
$cjkPathField = $plugin.GetField('_cjkFontPath', $static)
$redirect = $plugin.GetMethod('GetRedirectFontPath', $static)
$markerField.SetValue($null, $marker)
$cjkField.SetValue($null, $cjk)
$ttfField.SetValue($null, 'C:/fixtures/handwriting.ttf')
$cjkPathField.SetValue($null, 'C:/fixtures/msyh.ttc')
foreach ($case in @(@($null, $null), @($marker, 'C:/fixtures/handwriting.ttf'), @($cjk, 'C:/fixtures/msyh.ttc'), @($unrelated, $null))) {
    if ($redirect.Invoke($null, [object[]]@($case[0])) -cne $case[1]) { throw 'Font path isolation failed.' }
}
$cjkPathField.SetValue($null, $null)
if ($null -ne $redirect.Invoke($null, [object[]]@($cjk))) { throw 'Cleared CJK path still redirected.' }
if ($redirect.Invoke($null, [object[]]@($marker)) -cne 'C:/fixtures/handwriting.ttf') { throw 'CJK cleanup affected handwriting.' }
$cjkPathField.SetValue($null, 'C:/fixtures/msyh.ttc')
$ttfField.SetValue($null, $null)
if ($null -ne $redirect.Invoke($null, [object[]]@($marker))) { throw 'Cleared handwriting path still redirected.' }
if ($redirect.Invoke($null, [object[]]@($cjk)) -cne 'C:/fixtures/msyh.ttc') { throw 'Handwriting cleanup affected CJK.' }
foreach ($number in 1..3) {
    foreach ($font in @($null, $unrelated, $marker)) {
        $call = [object[]]@($font)
        if ($number -ge 2) { $call += 90 }
        if ($number -eq 3) { $call += 0 }
        $call += [UnityEngine.TextCore.LowLevel.FontEngineError]1
        if ($plugin.GetMethod(('LoadFontFace' + $number + 'Prefix'), $static).Invoke($null, $call) -ne $true -or [int]$call[-1] -ne 1) {
            throw 'Font passthrough changed result.'
        }
    }
}
foreach ($field in @($markerField, $cjkField, $ttfField, $cjkPathField)) { $field.SetValue($null, $null) }
$add = $plugin.GetMethod('AddTerm', $static)
foreach ($term in @(@('MARINE BIOLOGIST', '海洋生物学家'), @('TOMATO BOY', '番茄男孩'), @('SELF-LOATHE', '自我厌恶'))) {
    $add.Invoke($null, $term) | Out-Null
}
# Read the V1.0.8 translations from the installed dictionary used by players.
$elementsPath = Join-Path $InstalledDir 'BepInEx\Translation\zh\Text\01_Elements.txt'
foreach ($line in [IO.File]::ReadAllLines($elementsPath)) {
    $entry = $line -split '=', 2
    if ($entry[0] -in @('Cage Boy', 'Human Boy', 'Veggie Medley')) {
        $add.Invoke($null, [object[]]@($entry[0].ToUpperInvariant(), $entry[1])) | Out-Null
    }
}
$match = $plugin.GetMethod('IsMatchPostfix', $static)
$cases = @(
    @('Marine Biologist', '海洋生物学家', $false, $true),
    @('Marine Biologist', '海', $false, $true),
    @('Marine Biologist', '海学家', $false, $true),
    @('Marine Biologist', '海洋 学家', $false, $true),
    @('Marine Biologist', 'MARINE', $false, $true),
    @('Tomato Boy', '番茄 男', $false, $true),
    @('Self-Loathe', 'SELFLOATHE', $false, $true),
    @('Tomato Boy', '番茄 海洋', $false, $false),
    @('Marine Biologist', '家学海', $false, $false),
    @('Marine Biologist', '', $false, $false),
    @('Unknown', '不存在', $false, $false),
    @('Cage Boy', '牢笼男孩', $false, $true),
    @('Cage Boy', '牢笼', $false, $true),
    @('Cage Boy', 'CAGE', $false, $true),
    @('Human Boy', '人类男孩', $false, $true),
    @('Human Boy', '人类', $false, $true),
    @('Human Boy', 'HUMAN', $false, $true),
    @('Veggie Medley', '杂蔬串烧', $false, $true),
    @('Veggie Medley', '杂蔬', $false, $true),
    @('Veggie Medley', 'VEGGIE', $false, $true),
    @('Original game synonym', '原版已命中', $true, $true)
)
foreach ($case in $cases) {
    $call = [object[]]@($case[0], $case[1], $case[2])
    $match.Invoke($null, $call) | Out-Null
    if ($call[2] -ne $case[3]) { throw "Search regression: $($case[0]) / $($case[1])" }
}

# Allocate managed fields without invoking Unity's native MonoBehaviour constructor.
$dropdown = [Runtime.Serialization.FormatterServices]::GetUninitializedObject([TMPro.TMP_Dropdown])
$options = [TMPro.TMP_Dropdown+OptionDataList]::new()
$options.options.Add([TMPro.TMP_Dropdown+OptionData]::new('全部'))
$options.options.Add([TMPro.TMP_Dropdown+OptionData]::new(''))
[TMPro.TMP_Dropdown].GetField('m_Options', $instance).SetValue($dropdown, $options)
$bank = [Runtime.Serialization.FormatterServices]::GetUninitializedObject([WordBank])
$bank.filterDropdown = $dropdown
$prefix = $plugin.GetMethod('FilterPrefix', $static)
$postfix = $plugin.GetMethod('FilterPostfix', $static)
$categories = @{
    '身体与健康' = 'Body & Health'; '生死' = 'Life & Death'; '心理' = 'Mental';
    '肉体与健康' = 'Body & Health'; '生与死' = 'Life & Death'; '预兆' = 'Prophetic';
    '地点' = 'Locations'; '自然' = 'Nature'; '物品' = 'Objects';
    '人际关系' = 'Relationships'; '预言' = 'Prophetic'; '番茄男孩' = 'Tomato Boy'; '收藏' = 'Favourite'
}
foreach ($category in $categories.GetEnumerator()) {
    foreach ($original in @(
        $category.Key,
        ('  ' + [char]0x180e + ' ' + $category.Key + '  '),
        ('  ' + [char]0x200b + ' ' + $category.Key + '  '),
        ('  ' + [char]0x180e + [char]0x200b + [char]0x180e + ' ' + $category.Key + '  ')
    )) {
        $options.options[1].text = $original
        $call = [object[]]@($bank, 1, $null)
        $prefix.Invoke($null, $call) | Out-Null
        if ($options.options[1].text -cne $category.Value) { throw "Category internal key: $original" }
        if ($call[2] -cne $original) { throw "Category state not preserved: $original" }
        $postfix.Invoke($null, @($bank, 1, $call[2])) | Out-Null
        if ($options.options[1].text -cne $original) { throw "Category display not restored: $original" }
    }
}
foreach ($case in @(@(0, '全部'), @(1, 'Tomato Boy'), @(1, 'Untranslated category'))) {
    $options.options[$case[0]].text = $case[1]
    $call = [object[]]@($bank, $case[0], $null)
    $prefix.Invoke($null, $call) | Out-Null
    $postfix.Invoke($null, @($bank, $case[0], $call[2])) | Out-Null
    if ($call[2] -ne $null -or $options.options[$case[0]].text -cne $case[1]) { throw 'Unmapped category changed.' }
}

# Resolve the precise Harmony targets against the shipped game assemblies.
$targets = @(
    @([ConceptSearchTermsManager], 'IsMatch', [type[]]@([string], [string])),
    @([WordBank], 'ddfilter', [type[]]@([int])),
    @([Concept], 'SetText', [type[]]@()),
    @([UnityEngine.Localization.Components.LocalizeStringEvent], 'UpdateString', [type[]]@([string])),
    @([DiaryController], 'OnEnable', [type[]]@()),
    @([DiaryController], 'FadeIn', [type[]]@()),
    @([CreditsController], 'Awake', [type[]]@()),
    @([GameVersionText], 'Awake', [type[]]@()),
    @([RoomSection], 'EnterRoomSection', [type[]]@()),
    @([UnityEngine.TextCore.LowLevel.FontEngine], 'LoadFontFace', [type[]]@([UnityEngine.Font])),
    @([UnityEngine.TextCore.LowLevel.FontEngine], 'LoadFontFace', [type[]]@([UnityEngine.Font], [int])),
    @([UnityEngine.TextCore.LowLevel.FontEngine], 'LoadFontFace', [type[]]@([UnityEngine.Font], [int], [int])),
    @([StoryText], 'setStoryText', [type[]]@([string])),
    @([BasicInkExample], 'CreateContentView', [type[]]@([string], [string])),
    @([BasicInkExample], 'SplitDirtyMessage', [type[]]@([string], [string].MakeByRefType(), [string].MakeByRefType())),
    @([BasicInkExample], 'CreateChoiceView', [type[]]@([string], [bool])),
    @([LocalizedFontSwapper], 'OnFontAssetChanged', [type[]]@([TMPro.TMP_FontAsset]))
)
foreach ($target in $targets) {
    $method = $target[0].GetMethod($target[1], [Reflection.BindingFlags]'Public,NonPublic,Static,Instance', $null, $target[2], $null)
    if ($null -eq $method) {
        throw "Harmony target missing: $($target[0].Name).$($target[1])"
    }
}
# Harmony injects the private thought prefab field by name; it is not a public game API.
$thoughtField = [BasicInkExample].GetField('textThought', $instance)
$contentPrefix = $plugin.GetMethod('CreateContentViewPrefix', $static)
$thoughtParameter = $contentPrefix.GetParameters()[0]
if ($null -eq $thoughtField -or $thoughtField.FieldType -ne $thoughtParameter.ParameterType -or $thoughtParameter.Name -cne '___textThought') {
    throw 'Thought font Harmony field binding mismatch.'
}
if ($contentPrefix.GetParameters().Count -ne 2 -or $contentPrefix.GetParameters()[1].ParameterType -ne [string].MakeByRefType() -or
    $contentPrefix.GetParameters()[1].Name -cne '__1') { throw 'Content prefix text binding mismatch.' }
$swapPrefix = $plugin.GetMethod('OnFontSwappedPrefix', $static)
if ($null -eq $swapPrefix -or $swapPrefix.GetParameters().Count -ne 1 -or
    $swapPrefix.GetParameters()[0].ParameterType -ne [TMPro.TMP_FontAsset] -or
    $swapPrefix.GetParameters()[0].Name -cne '__0') { throw 'Font swap prefix binding mismatch.' }
foreach ($name in @('CreateContentViewPostfix', 'OnFontSwappedPostfix')) {
    if ($null -ne $plugin.GetMethod($name, $static)) { throw "Late font attachment callback still present: $name" }
}

# Read compiled IL directly; the shipped Harmony reader and native Unity methods require the game runtime.
$opcodes = @{}
foreach ($field in [Reflection.Emit.OpCodes].GetFields([Reflection.BindingFlags]'Static,Public')) {
    $opcode = $field.GetValue($null)
    $opcodes[[int]$opcode.Value -band 0xffff] = $opcode
}
function Get-PluginInstructions([string]$name) {
    $method = $plugin.GetMethod($name, $static)
    $bytes = $method.GetMethodBody().GetILAsByteArray()
    for ($position = 0; $position -lt $bytes.Length;) {
        $offset = $position
        $code = [int]$bytes[$position++]
        if ($code -eq 0xfe) { $code = 0xfe00 -bor [int]$bytes[$position++] }
        $opcode = $opcodes[$code]
        $operand = $null
        $size = switch ([string]$opcode.OperandType) {
            'InlineNone' { 0 }
            { $_ -in @('ShortInlineI', 'ShortInlineVar', 'ShortInlineBrTarget') } { 1 }
            'InlineVar' { 2 }
            { $_ -in @('InlineI8', 'InlineR') } { 8 }
            'InlineSwitch' { 4 + 4 * [BitConverter]::ToInt32($bytes, $position) }
            default { 4 }
        }
        if ($opcode.OperandType -eq [Reflection.Emit.OperandType]::InlineMethod) { $operand = $method.Module.ResolveMethod([BitConverter]::ToInt32($bytes, $position)) }
        if ($opcode.OperandType -eq [Reflection.Emit.OperandType]::InlineField) { $operand = $method.Module.ResolveField([BitConverter]::ToInt32($bytes, $position)) }
        if ($opcode.OperandType -eq [Reflection.Emit.OperandType]::InlineString) { $operand = $method.Module.ResolveString([BitConverter]::ToInt32($bytes, $position)) }
        $position += $size
        [PSCustomObject]@{ Offset = $offset; Name = $opcode.Name; Operand = $operand }
    }
}
$expectedCalls = @{
    'SyncSceneHandwritingOnce' = 'AttachHandwritingFallbackToTargetFonts,AttachDynamicCjkFallback'
    'SetStoryTextPrefix' = 'SyncSceneHandwritingOnce,TranslateDialogue'
    'CreateContentViewPrefix' = 'SyncSceneHandwritingOnce,EnsureAttachedToFont,TranslateDialogue'
    'OnFontSwappedPrefix' = 'EnsureAttachedToFont,AttachDynamicCjkFallback'
}
foreach ($entry in $expectedCalls.GetEnumerator()) {
    $calls = @(Get-PluginInstructions $entry.Key | Where-Object {
        $_.Operand -is [Reflection.MethodBase] -and $_.Operand.DeclaringType -eq $plugin
    } | ForEach-Object { $_.Operand.Name })
    if (($calls -join ',') -cne $entry.Value) { throw "Font attachment order/scan path mismatch: $($entry.Key)" }
}
$sceneIL = @(Get-PluginInstructions 'OnSceneLoaded')
if ($sceneIL[0].Name -ne 'ldc.i4.0' -or $sceneIL[1].Name -ne 'stsfld' -or $sceneIL[1].Operand.Name -ne '_sceneHandwritingSynced') {
    throw 'Scene load must reset the handwriting gate before attaching fonts.'
}
$syncIL = @(Get-PluginInstructions 'SyncSceneHandwritingOnce')
if ($syncIL[0].Name -ne 'ldsfld' -or $syncIL[0].Operand.Name -ne '_sceneHandwritingSynced' -or
    $syncIL[1].Name -notlike 'brfalse*' -or $syncIL[2].Name -ne 'ret' -or
    $syncIL[3].Name -ne 'ldc.i4.1' -or $syncIL[4].Name -ne 'stsfld' -or $syncIL[4].Operand.Name -ne '_sceneHandwritingSynced') {
    throw 'Scene handwriting guard must return when synced and latch before scanning.'
}
$swapIL = @(Get-PluginInstructions 'OnFontSwappedPrefix')
if (@($swapIL | Where-Object { $_.Name -eq 'ldstr' -and $_.Operand -ceq 'Nima SDF' }).Count -ne 1 -or
    @($swapIL | Where-Object Name -eq 'ldc.i4.5').Count -ne 1) { throw 'Font swap must match Nima SDF using OrdinalIgnoreCase.' }
# The already-synced path executes entirely in managed code in both PowerShell hosts.
$plugin.GetField('_sceneHandwritingSynced', $static).SetValue($null, $true)
foreach ($attempt in 1..2) { $plugin.GetMethod('SyncSceneHandwritingOnce', $static).Invoke($null, $null) | Out-Null }
if (!$plugin.GetField('_sceneHandwritingSynced', $static).GetValue($null)) { throw 'Already-synced path cleared the scene gate.' }
$textureFile = $plugin.GetMethod('CustomTextureFile', $static)
$textureCases = @(
    @('DiaryPages', 'Atlas', 'DiaryPages.png'),
    @('DiaryPages_Night', 'Atlas', 'DiaryPages_Night.png'),
    @('diarypages_nIgHt (Clone)', 'Atlas', 'DiaryPages_Night.png'),
    @('Sprite', 'DiaryPages', 'DiaryPages.png'),
    @('Sprite', 'DIARYPAGES_NIGHT', 'DiaryPages_Night.png'),
    @('DiaryPages', 'DiaryPages_Night', 'DiaryPages_Night.png'),
    @('Night variant', 'DiaryPages', 'DiaryPages_Night.png'),
    @('DiaryPages', $null, 'DiaryPages.png'),
    @($null, 'DiaryPages_Night', 'DiaryPages_Night.png'),
    @('UnrelatedNightSprite', 'Atlas', $null),
    @('Diary', 'Night', $null),
    @($null, $null, $null),
    @('Basement_Corkboard', 'Atlas', 'Basement_Corkboard.png'),
    @('basement_corkboard (Clone)', $null, 'Basement_Corkboard.png'),
    @('Sprite', 'BASEMENT_CORKBOARD', 'Basement_Corkboard.png'),
    @($null, 'Basement_Corkboard', 'Basement_Corkboard.png'),
    @('Basement_Corkboard', 'Night', 'Basement_Corkboard.png'),
    @('Basement', 'Corkboard', $null),
    @('Unrelated Corkboard', 'OtherTexture', $null)
)
foreach ($case in $textureCases) {
    $result = $textureFile.Invoke($null, [object[]]@($case[0], $case[1]))
    if ($result -cne $case[2]) { throw "Custom texture selection: $($case[0]) / $($case[1])" }
}
# Both shipped credits scenes use these baked coordinates with their layout group disabled.
$creditsY = $plugin.GetMethod('ComputeStaticCreditsY', $static)
if ($null -eq $creditsY) { throw 'Static credits placement helper missing.' }
$headerY = [single]-6460.3
$namesY = [single]-6522.4
$thanksY = [single]-6957.1
$creditsCases = @(
    @('level1 / level2', $thanksY),
    @('missing thanks fallback', [single]($namesY - 435)),
    @('thanks at names', $namesY),
    @('thanks above names', $headerY)
)
foreach ($case in $creditsCases) {
    $call = [object[]]@($headerY, $namesY, [single]$case[1], [single]0, [single]0)
    $creditsY.Invoke($null, $call) | Out-Null
    $chsHeaderY, $chsNamesY = [single]$call[3], [single]$call[4]
    if ($chsHeaderY -ge $namesY - 100) { throw "Credits overlap original names: $($case[0])" }
    if ([Math]::Abs(($chsNamesY - $chsHeaderY) - ($namesY - $headerY)) -gt 0.001) {
        throw "Credits header/name spacing changed: $($case[0])"
    }
    if ($case[1] -lt $namesY) {
        if ($chsNamesY -le $case[1] + 120) { throw "Credits overlap thanks: $($case[0])" }
    }
    elseif ([Math]::Abs($chsHeaderY - ($namesY - 165)) -gt 0.001) {
        throw "Static credits fallback offset changed: $($case[0])"
    }
}
# Only the persistent host may listen for F8; a surviving BepInEx manager must not double-toggle it.
$declared = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic,DeclaredOnly'
if ($null -ne $plugin.GetMethod('Update', $declared)) { throw 'Plugin must not declare an Update listener.' }
$hostType = $plugin.GetNestedType('HotkeyRunner', [Reflection.BindingFlags]::NonPublic)
if ($null -eq $hostType -or !$hostType.IsSubclassOf([UnityEngine.MonoBehaviour])) {
    throw 'Persistent HotkeyRunner MonoBehaviour missing.'
}
foreach ($name in @('Start', 'Update')) {
    $method = $hostType.GetMethod($name, $declared)
    if ($null -eq $method -or $method.IsStatic -or $method.GetParameters().Count -ne 0) {
        throw "HotkeyRunner lifecycle method missing: $name"
    }
}
if ($null -eq $plugin.GetMethod('ToggleBilingualMode', $static)) { throw 'Static bilingual toggle missing.' }
$toastMessage = $plugin.GetMethod('ToastMessage', $static)
if ($null -eq $toastMessage) { throw 'Toast message helper missing.' }
$toastCases = @(
    @($true, $true, 'F8：词卡中英双语 / 场景原图'),
    @($false, $true, 'F8：中文词卡 / 中文重绘图'),
    @($true, $false, 'F8: Bilingual / Original'),
    @($false, $false, 'F8: Default')
)
foreach ($case in $toastCases) {
    $message = $toastMessage.Invoke($null, [object[]]@($case[0], $case[1]))
    if ($message -cne $case[2]) { throw "Toast message mismatch: bilingual=$($case[0]), Chinese=$($case[1])" }
}
Write-Host 'PASS: plugin 2.6.0.0; 21 search cases; 55 category cases (13 aliases / plain / U+180E / U+200B / mixed); 19 texture-name cases; 17 real target signatures (reflection); 4 static credits placement cases; single persistent hotkey host; 4 toast messages.'
Write-Host 'PASS: search-only mode and long dialogue index isolation; 14 dialogue cases; 4 dialogue hooks; 479 installed upstream additions; 217 installed V1.0.19 additions; 8 font path isolation cases; 9 FontEngine passthrough cases.'
Write-Host 'PASS: content/font swap prefix bindings; compiled scene reset/once guard; already-synced calls; 4 compiled attachment call paths and Nima font match (no native rendering).'
