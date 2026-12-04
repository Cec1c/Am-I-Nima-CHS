using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

[assembly: AssemblyVersion("2.5.0.0")]
[assembly: AssemblyFileVersion("2.5.0.0")]

namespace NimaChineseSearch
{
    [BepInPlugin("com.nima.chinesesearch", "Nima Chinese Search", "2.5.0")]
    public class NimaChineseSearchPlugin : BaseUnityPlugin
    {
        private const string IgnorePrefix = "\u200b";
        private static readonly Dictionary<string, List<string>> _termsByKey = new Dictionary<string, List<string>>();
        private static readonly Dictionary<string, string> _displayZhByKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> _exactTrans = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> _normTrans = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> _cleanTrans = new Dictionary<string, string>();
        private static readonly Regex _tagRegex = new Regex("<[^>]+>");
        private static Font _handwritingMarker;
        private static Font _cjkMarker;
        private static string _handwritingPath;
        private static string _cjkFontPath;
        private static TMP_FontAsset _handwritingFont;
        private static TMP_FontAsset _cjkFallbackFont;
        private static bool _sceneHandwritingSynced;
        private static bool _loggedCjkFallback;
        private static readonly char[] _spaceSplit = new char[] { ' ', '\t', '\u3000' };
        private static readonly Dictionary<string, string> _categoryByZh = new Dictionary<string, string>
        {
            { "身体与健康", "Body & Health" }, { "生死", "Life & Death" },
            { "肉体与健康", "Body & Health" }, { "生与死", "Life & Death" }, { "预兆", "Prophetic" },
            { "心理", "Mental" }, { "地点", "Locations" }, { "自然", "Nature" },
            { "物品", "Objects" }, { "人际关系", "Relationships" },
            { "预言", "Prophetic" }, { "番茄男孩", "Tomato Boy" }, { "收藏", "Favourite" }
        };
        private static bool _bilingualMode;
        private static HotkeyRunner _hotkeyHost;
        private static ManualLogSource _log;
        private Harmony _harmony;
        private static readonly Dictionary<string, string> _textureFiles = new Dictionary<string, string>
        {
            { "DiaryPages", "DiaryPages.png" }, { "DiaryPages_Night", "DiaryPages_Night.png" },
            { "Basement_Corkboard", "Basement_Corkboard.png" }
        };
        private static readonly Dictionary<string, Texture2D> _texturesByFile = new Dictionary<string, Texture2D>();
        // A controller may be recreated, or an asset may use a different pivot/PPU.
        private static readonly Dictionary<Sprite, Sprite> _zhByOriginal = new Dictionary<Sprite, Sprite>();
        private static readonly Dictionary<Sprite, Sprite> _originalByZh = new Dictionary<Sprite, Sprite>();
        private static readonly List<SpriteRenderer> _trackedRenderers = new List<SpriteRenderer>();

        private void Awake()
        {
            _log = Logger;
            LoadTranslations();
            try
            {
                _harmony = new Harmony("com.nima.chinesesearch");
                Patch(typeof(FontEngine), "LoadFontFace", new Type[] { typeof(Font) }, "LoadFontFace1Prefix", null);
                Patch(typeof(FontEngine), "LoadFontFace", new Type[] { typeof(Font), typeof(int) }, "LoadFontFace2Prefix", null);
                Patch(typeof(FontEngine), "LoadFontFace", new Type[] { typeof(Font), typeof(int), typeof(int) }, "LoadFontFace3Prefix", null);
                Patch(typeof(StoryText), "setStoryText", new Type[] { typeof(string) }, "SetStoryTextPrefix", null);
                Patch(typeof(BasicInkExample), "CreateContentView", new Type[] { typeof(string), typeof(string) }, "CreateContentViewPrefix", null);
                Patch(typeof(BasicInkExample), "SplitDirtyMessage", new Type[] { typeof(string), typeof(string).MakeByRefType(), typeof(string).MakeByRefType() }, null, "SplitDirtyPostfix");
                Patch(typeof(BasicInkExample), "CreateChoiceView", new Type[] { typeof(string), typeof(bool) }, "CreateChoicePrefix", null);
                Patch(typeof(LocalizedFontSwapper), "OnFontAssetChanged", new Type[] { typeof(TMP_FontAsset) }, "OnFontSwappedPrefix", null);
                Patch(typeof(ConceptSearchTermsManager), "IsMatch", new Type[] { typeof(string), typeof(string) }, null, "IsMatchPostfix");
                Patch(typeof(WordBank), "ddfilter", new Type[] { typeof(int) }, "FilterPrefix", "FilterPostfix");
                Patch(typeof(Concept), "SetText", Type.EmptyTypes, null, "ConceptTextPostfix");
                // This runs AFTER Unity's persistent localization listeners, including asynchronous updates.
                Patch(typeof(LocalizeStringEvent), "UpdateString", new Type[] { typeof(string) }, null, "LocalizedTextPostfix");
                Patch(typeof(DiaryController), "OnEnable", Type.EmptyTypes, null, "DiaryPostfix");
                Patch(typeof(DiaryController), "FadeIn", Type.EmptyTypes, null, "DiaryPostfix");
                Patch(typeof(RoomSection), "EnterRoomSection", Type.EmptyTypes, null, "RoomSectionPostfix");
                Patch(typeof(CreditsController), "Awake", Type.EmptyTypes, null, "CreditsPostfix");
                Patch(typeof(GameVersionText), "Awake", Type.EmptyTypes, null, "VersionPostfix");
                InitHandwritingFont();
                InitDynamicCjkFallbackFont();
                SceneManager.sceneLoaded += OnSceneLoaded;
                AttachHandwritingFallbackToTargetFonts();
                AttachDynamicCjkFallback();
                if (_hotkeyHost == null)
                {
                    GameObject host = new GameObject("___NimaChineseSearchHost");
                    host.hideFlags = HideFlags.HideAndDontSave;
                    UnityEngine.Object.DontDestroyOnLoad(host);
                    _hotkeyHost = host.AddComponent<HotkeyRunner>();
                }
                Logger.LogInfo("NimaChineseSearch v2.5.0 loaded. Search keys: " + _termsByKey.Count + "; Chinese labels: " + _displayZhByKey.Count + "; dialogue entries: " + _exactTrans.Count + ". F8: bilingual cards / original artwork.");
            }
            catch (Exception ex)
            {
                Logger.LogError("NimaChineseSearch patch failed: " + ex);
            }
        }

        private void Patch(Type type, string name, Type[] arguments, string prefix, string postfix)
        {
            MethodInfo target = AccessTools.Method(type, name, arguments);
            if (target == null)
            {
                Logger.LogWarning("NimaChineseSearch: " + type.Name + "." + name + " not found.");
                return;
            }
            _harmony.Patch(target,
                prefix == null ? null : new HarmonyMethod(typeof(NimaChineseSearchPlugin), prefix),
                postfix == null ? null : new HarmonyMethod(typeof(NimaChineseSearchPlugin), postfix));
        }

        private static void InitDynamicCjkFallbackFont()
        {
            string fontDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            string[] installed = Font.GetOSInstalledFontNames();
            string baseFontName = "Arial";
            if (installed != null && installed.Length > 0 && !Array.Exists(installed,
                name => string.Equals(name, baseFontName, StringComparison.OrdinalIgnoreCase)))
                baseFontName = installed[0];
            string[] preferred = { "msyh.ttc", "Deng.ttf", "simhei.ttf", "simsun.ttc" };
            foreach (string fileName in preferred)
            {
                string fontPath = Path.Combine(fontDirectory, fileName);
                if (string.IsNullOrEmpty(fontDirectory) || !File.Exists(fontPath)) continue;
                Font osFont = null;
                TMP_FontAsset fa = null;
                bool accepted = false;
                try
                {
                    // Route the distinct marker before TMP first asks FontEngine to load its face.
                    osFont = Font.CreateDynamicFontFromOSFont(baseFontName, 34);
                    if (osFont == null) continue;
                    _cjkMarker = osFont;
                    _cjkFontPath = fontPath;
                    fa = TMP_FontAsset.CreateFontAsset(_cjkMarker, 90, 9, GlyphRenderMode.SDFAA,
                        2048, 2048, AtlasPopulationMode.Dynamic, true);
                    if (fa == null) continue;
                    fa.isMultiAtlasTexturesEnabled = true;
                    FaceInfo faceInfo = fa.faceInfo;
                    faceInfo.scale = 0.85f;
                    fa.faceInfo = faceInfo;
                    string missing;
                    bool ok = fa.TryAddCharacters("中文存档设置新", out missing);
                    if (!ok || !string.IsNullOrEmpty(missing)) continue;
                    _cjkMarker.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    UnityEngine.Object.DontDestroyOnLoad(_cjkMarker);
                    fa.name = "NimaDynamicCJK_SDF";
                    fa.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    UnityEngine.Object.DontDestroyOnLoad(fa);
                    _cjkFallbackFont = fa;
                    accepted = true;
                    _log.LogInfo("Dynamic CJK fallback SDF created: " + fileName + " (family=" + fa.faceInfo.familyName + ")");
                    return;
                }
                catch (Exception ex)
                {
                    _log.LogWarning("Dynamic CJK font unavailable: " + fileName + " | " + ex.Message);
                }
                finally
                {
                    if (!accepted)
                    {
                        _cjkMarker = null;
                        _cjkFontPath = null;
                        if (fa != null) UnityEngine.Object.Destroy(fa);
                        if (osFont != null) UnityEngine.Object.Destroy(osFont);
                    }
                }
            }
            _log.LogInfo("No usable system CJK font; keeping the existing arialuni_sdf_u2022 fallback.");
        }

        private static void AttachDynamicCjkFallback()
        {
            if (_cjkFallbackFont == null) return;
            Material material = _cjkFallbackFont.material;
            if (material != null && material.shader == null)
            {
                TMP_FontAsset source = TMP_Settings.defaultFontAsset;
                if (source != null && source.material != null && source.material.shader != null)
                    material.shader = source.material.shader;
                else
                {
                    foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                    {
                        if (font != null && font.material != null && font.material.shader != null)
                        {
                            material.shader = font.material.shader;
                            break;
                        }
                    }
                }
            }
            List<TMP_FontAsset> fallbacks = TMP_Settings.fallbackFontAssets;
            if (fallbacks == null) return;
            if (fallbacks.IndexOf(_cjkFallbackFont) != 0)
            {
                fallbacks.Remove(_cjkFallbackFont);
                fallbacks.Insert(0, _cjkFallbackFont);
            }
            if (!_loggedCjkFallback)
            {
                _log.LogInfo("Attached dynamic CJK fallback to TMP_Settings.fallbackFontAssets[0]");
                _loggedCjkFallback = true;
            }
        }

        private static string GetRedirectFontPath(Font font)
        {
            if (font == null) return null;
            if (font == _handwritingMarker) return _handwritingPath;
            if (font == _cjkMarker) return _cjkFontPath;
            return null;
        }

        private static bool LoadFontFace1Prefix(Font __0, ref FontEngineError __result)
        {
            string path = GetRedirectFontPath(__0);
            if (!string.IsNullOrEmpty(path))
            {
                __result = FontEngine.LoadFontFace(path);
                return false;
            }
            return true;
        }

        private static bool LoadFontFace2Prefix(Font __0, int __1, ref FontEngineError __result)
        {
            string path = GetRedirectFontPath(__0);
            if (!string.IsNullOrEmpty(path))
            {
                __result = FontEngine.LoadFontFace(path, __1);
                return false;
            }
            return true;
        }

        private static bool LoadFontFace3Prefix(Font __0, int __1, int __2, ref FontEngineError __result)
        {
            string path = GetRedirectFontPath(__0);
            if (!string.IsNullOrEmpty(path))
            {
                __result = FontEngine.LoadFontFace(path, __1, __2);
                return false;
            }
            return true;
        }

        private static string NormalizePunct(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\r\n", "\n")
                    .Replace('\u2019', '\'')
                    .Replace('\u2018', '\'')
                    .Replace('\u201c', '"')
                    .Replace('\u201d', '"')
                    .Replace('\u00a0', ' ')
                    .Trim();
        }

        private static string TranslateDialogue(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            string trimmed = input.Replace("\r\n", "\n").Trim();
            if (trimmed.Length == 0) return input;

            string result;
            if (_exactTrans.TryGetValue(trimmed, out result)) return result;

            string norm = NormalizePunct(trimmed);
            if (_normTrans.TryGetValue(norm, out result)) return result;

            string clean = _tagRegex.Replace(norm, "").Trim();
            if (clean.Length > 0 && _normTrans.TryGetValue(clean, out result)) return result;
            if (clean.Length > 0 && _cleanTrans.TryGetValue(clean, out result)) return result;

            return input;
        }

        private static void InitHandwritingFont()
        {
            string path = Path.Combine(Paths.PluginPath, "YangRenDongZhuShiTi-2.ttf");
            if (!File.Exists(path))
            {
                _log.LogWarning("Handwriting TTF not found at: " + path);
                return;
            }
            TMP_FontAsset font = null;
            bool accepted = false;
            try
            {
                string[] installed = Font.GetOSInstalledFontNames();
                string baseFontName = "Arial";
                if (installed != null && installed.Length > 0 && !Array.Exists(installed,
                    name => string.Equals(name, baseFontName, StringComparison.OrdinalIgnoreCase)))
                    baseFontName = installed[0];
                _handwritingMarker = Font.CreateDynamicFontFromOSFont(baseFontName, 36);
                if (_handwritingMarker == null) return;
                _handwritingPath = path;
                font = TMP_FontAsset.CreateFontAsset(_handwritingMarker, 90, 9, GlyphRenderMode.SDFAA,
                    2048, 2048, AtlasPopulationMode.Dynamic, true);
                if (font == null) return;
                font.isMultiAtlasTexturesEnabled = true;
                string missing;
                bool ok = font.TryAddCharacters("我你是谁妈妈记住千万别做自己", out missing);
                if (!ok || !string.IsNullOrEmpty(missing))
                {
                    _log.LogWarning("Handwriting font is missing characters: " + missing);
                    return;
                }
                _handwritingMarker.hideFlags = HideFlags.DontUnloadUnusedAsset;
                UnityEngine.Object.DontDestroyOnLoad(_handwritingMarker);
                font.name = "YangRenDongZhuShiTi_Dynamic_SDF";
                font.hideFlags = HideFlags.DontUnloadUnusedAsset;
                UnityEngine.Object.DontDestroyOnLoad(font);
                _handwritingFont = font;
                accepted = true;
                _log.LogInfo("Handwriting SDF created! family=" + font.faceInfo.familyName
                    + " | TryAdd ok=" + ok + ", missing='" + missing + "'");
            }
            catch (Exception ex)
            {
                _log.LogError("InitHandwritingFont failed: " + ex);
            }
            finally
            {
                if (!accepted)
                {
                    _handwritingPath = null;
                    if (font != null) UnityEngine.Object.Destroy(font);
                    if (_handwritingMarker != null) UnityEngine.Object.Destroy(_handwritingMarker);
                    _handwritingMarker = null;
                }
            }
        }

        private static void EnsureAttachedToFont(TMP_FontAsset font)
        {
            if (_handwritingFont == null || font == null || font == _handwritingFont) return;
            if (_handwritingFont.material != null && _handwritingFont.material.shader == null
                && font.material != null && font.material.shader != null)
                _handwritingFont.material.shader = font.material.shader;
            if (font.fallbackFontAssetTable == null)
                font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (font.fallbackFontAssetTable.IndexOf(_handwritingFont) != 0)
            {
                font.fallbackFontAssetTable.Remove(_handwritingFont);
                font.fallbackFontAssetTable.Insert(0, _handwritingFont);
            }
        }

        private static void AttachHandwritingFallbackToTargetFonts()
        {
            if (_handwritingFont == null) return;
            foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                if (font != null && font.name != null
                    && font.name.StartsWith("Nima SDF", StringComparison.OrdinalIgnoreCase))
                    EnsureAttachedToFont(font);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _sceneHandwritingSynced = false;
            AttachHandwritingFallbackToTargetFonts();
            AttachDynamicCjkFallback();
        }

        private static void SyncSceneHandwritingOnce()
        {
            if (_sceneHandwritingSynced) return;
            _sceneHandwritingSynced = true;
            AttachHandwritingFallbackToTargetFonts();
            AttachDynamicCjkFallback();
        }

        private static void OnFontSwappedPrefix(TMP_FontAsset __0)
        {
            if (__0 != null && __0.name != null && __0.name.StartsWith("Nima SDF", StringComparison.OrdinalIgnoreCase))
                EnsureAttachedToFont(__0);
            AttachDynamicCjkFallback();
        }

        private static void SetStoryTextPrefix(ref string __0)
        {
            SyncSceneHandwritingOnce();
            __0 = TranslateDialogue(__0);
        }

        private static void CreateContentViewPrefix(TextMeshProUGUI ___textThought, ref string __1)
        {
            SyncSceneHandwritingOnce();
            if (___textThought != null) EnsureAttachedToFont(___textThought.font);
            __1 = TranslateDialogue(__1);
        }

        private static void SplitDirtyPostfix(ref string __2)
        {
            __2 = TranslateDialogue(__2);
        }

        private static void CreateChoicePrefix(ref string __0)
        {
            __0 = TranslateDialogue(__0);
        }

        private static void ToggleBilingualMode()
        {
            _bilingualMode = !_bilingualMode;
            foreach (Concept concept in UnityEngine.Object.FindObjectsOfType<Concept>(true))
                RefreshConcept(concept);
            _trackedRenderers.RemoveAll(renderer => renderer == null);
            foreach (SpriteRenderer renderer in _trackedRenderers)
                RefreshSprite(renderer);
            _log.LogInfo(_bilingualMode ? "F8: bilingual cards, original artwork." : "F8: Chinese cards and artwork.");
        }

        private static string ToastMessage(bool bilingualMode, bool hasChineseLabels)
        {
            if (hasChineseLabels)
                return bilingualMode ? "F8：词卡中英双语 / 场景原图" : "F8：中文词卡 / 中文重绘图";
            return bilingualMode ? "F8: Bilingual / Original" : "F8: Default";
        }

        private sealed class HotkeyRunner : MonoBehaviour
        {
            private GameObject _toastRoot;
            private TextMeshProUGUI _toastLabel;
            private float _toastRemaining;

            private void Start()
            {
                _log.LogInfo("NimaChineseSearch F8 hotkey listener active.");
                AttachHandwritingFallbackToTargetFonts();
                AttachDynamicCjkFallback();
            }

            private void Update()
            {
                if (_toastRoot != null && _toastRoot.activeSelf)
                {
                    _toastRemaining -= Time.unscaledDeltaTime;
                    if (_toastRemaining <= 0f) _toastRoot.SetActive(false);
                }
                if (Input.GetKeyDown(KeyCode.F8))
                {
                    ToggleBilingualMode();
                    ShowToast(ToastMessage(_bilingualMode, _displayZhByKey.Count > 0));
                }
            }

            private void ShowToast(string message)
            {
                if (_toastRoot == null)
                {
                    _toastRoot = new GameObject("CHS_F8_Toast", typeof(RectTransform), typeof(Canvas),
                        typeof(CanvasScaler), typeof(CanvasGroup));
                    _toastRoot.hideFlags = HideFlags.HideAndDontSave;
                    _toastRoot.transform.SetParent(transform, false);
                    Canvas canvas = _toastRoot.GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder = 32767;
                    CanvasScaler scaler = _toastRoot.GetComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    CanvasGroup group = _toastRoot.GetComponent<CanvasGroup>();
                    group.blocksRaycasts = false;
                    group.interactable = false;

                    GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
                    panel.transform.SetParent(_toastRoot.transform, false);
                    Image background = panel.GetComponent<Image>();
                    background.color = new Color(0.08f, 0.08f, 0.10f, 0.84f);
                    background.raycastTarget = false;
                    RectTransform panelRt = (RectTransform)panel.transform;
                    panelRt.anchorMin = panelRt.anchorMax = panelRt.pivot = new Vector2(1f, 1f);
                    panelRt.anchoredPosition = new Vector2(-28f, -24f);
                    panelRt.sizeDelta = new Vector2(360f, 44f);

                    GameObject text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                    text.transform.SetParent(panel.transform, false);
                    RectTransform textRt = (RectTransform)text.transform;
                    textRt.anchorMin = Vector2.zero;
                    textRt.anchorMax = Vector2.one;
                    textRt.offsetMin = textRt.offsetMax = Vector2.zero;
                    _toastLabel = text.GetComponent<TextMeshProUGUI>();
                    _toastLabel.fontSize = 20f;
                    _toastLabel.alignment = TextAlignmentOptions.Center;
                    _toastLabel.color = Color.white;
                    _toastLabel.raycastTarget = false;
                    _toastLabel.enableWordWrapping = false;
                    _toastLabel.overflowMode = TextOverflowModes.Overflow;
                }
                _toastLabel.text = IgnorePrefix + message;
                _toastRemaining = 2.2f;
                _toastRoot.SetActive(true);
            }
        }

        private static void FilterPrefix(WordBank __instance, int i, out string __state)
        {
            __state = null;
            if (i <= 0 || i >= __instance.filterDropdown.options.Count) return;
            string original = __instance.filterDropdown.options[i].text;
            string category;
            if (_categoryByZh.TryGetValue(original.Trim().TrimStart(new char[] { '\u180e', '\u200b' }).Trim(), out category))
            {
                __state = original;
                __instance.filterDropdown.options[i].text = category;
            }
        }

        private static void FilterPostfix(WordBank __instance, int i, string __state)
        {
            if (__state != null) __instance.filterDropdown.options[i].text = __state;
        }

        private static void ConceptTextPostfix(Concept __instance)
        {
            LocalizeStringEvent locEvent;
            if (__instance.TryGetComponent<LocalizeStringEvent>(out locEvent)
                && Concept.keywordsLocalization != null && !string.IsNullOrEmpty(__instance.conceptText))
                locEvent.enabled = Concept.keywordsLocalization.GetEntry(__instance.conceptText) != null;
            RefreshConcept(__instance);
        }

        private static void LocalizedTextPostfix(LocalizeStringEvent __instance)
        {
            Concept concept = __instance.GetComponent<Concept>();
            if (concept != null) RefreshConcept(concept);
        }

        private static void RefreshConcept(Concept concept)
        {
            if (string.IsNullOrEmpty(concept.conceptText)) return;
            string zh;
            if (!_displayZhByKey.TryGetValue(concept.conceptText.Trim(), out zh)) return;
            TextMeshProUGUI label = concept.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null) return;
            string text = IgnorePrefix + zh;
            if (_bilingualMode && !string.Equals(zh, concept.conceptText, StringComparison.Ordinal))
                text += "\n<size=65%>" + concept.conceptText + "</size>";
            if (label.text != text) label.text = text;
        }

        private static void DiaryPostfix(DiaryController __instance)
        {
            RefreshSprite(__instance.diary);
        }

        private static void RoomSectionPostfix(RoomSection __instance)
        {
            _trackedRenderers.RemoveAll(renderer => renderer == null);
            foreach (GameObject obj in __instance.EnableObjects)
            {
                if (obj == null) continue;
                foreach (SpriteRenderer renderer in obj.GetComponentsInChildren<SpriteRenderer>(true))
                    RefreshSprite(renderer);
            }
        }

        private static string CustomTextureFile(string spriteName, string textureName)
        {
            string name = (spriteName ?? "") + " " + (textureName ?? "");
            if (name.IndexOf("Basement_Corkboard", StringComparison.OrdinalIgnoreCase) >= 0)
                return _textureFiles["Basement_Corkboard"];
            if (name.IndexOf("DiaryPages", StringComparison.OrdinalIgnoreCase) >= 0)
                return _textureFiles[name.IndexOf("Night", StringComparison.OrdinalIgnoreCase) >= 0 ? "DiaryPages_Night" : "DiaryPages"];
            return null;
        }

        private static void RefreshSprite(SpriteRenderer renderer)
        {
            if (renderer == null || renderer.sprite == null) return;
            Sprite original;
            if (!_originalByZh.TryGetValue(renderer.sprite, out original)) original = renderer.sprite;
            string textureFile = CustomTextureFile(original.name, original.texture == null ? null : original.texture.name);
            if (textureFile == null) return;
            // Track even when first encountered in original mode so F8 can restore Chinese later.
            if (!_trackedRenderers.Contains(renderer)) _trackedRenderers.Add(renderer);
            if (_bilingualMode)
            {
                renderer.sprite = original;
                return;
            }
            Texture2D texture;
            if (!_texturesByFile.TryGetValue(textureFile, out texture))
            {
                // Cache a failed attempt as null so a missing variant logs once, independently of the other.
                _texturesByFile.Add(textureFile, null);
                string path = Path.Combine(Paths.BepInExRootPath, "Translation", "zh", "Texture", textureFile);
                if (!File.Exists(path))
                {
                    _log.LogWarning("Chinese texture not found: " + path);
                    return;
                }
                try
                {
                    byte[] png = File.ReadAllBytes(path);
                    Texture2D loaded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!ImageConversion.LoadImage(loaded, png))
                    {
                        UnityEngine.Object.Destroy(loaded);
                        throw new InvalidDataException("Unable to decode custom PNG: " + path);
                    }
                    texture = loaded;
                    _texturesByFile[textureFile] = texture;
                }
                catch (Exception ex)
                {
                    _log.LogError("Chinese texture load failed: " + ex);
                }
            }
            if (texture == null) return;
            Sprite translated;
            if (!_zhByOriginal.TryGetValue(original, out translated))
            {
                Rect rect = original.rect;
                // Preserve the original geometry. The supplied texture is the same full-size asset.
                if (rect.width != texture.width || rect.height != texture.height)
                {
                    _log.LogError("Chinese texture dimensions do not match " + original.name + ": " + rect.size);
                    return;
                }
                Vector2 pivot = new Vector2(original.pivot.x / rect.width, original.pivot.y / rect.height);
                translated = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, original.pixelsPerUnit);
                translated.name = Path.GetFileNameWithoutExtension(textureFile) + "_zh";
                _zhByOriginal.Add(original, translated);
                _originalByZh.Add(translated, original);
            }
            renderer.sprite = translated;
        }

        private static void CreditsPostfix(CreditsController __instance)
        {
            Transform container = null;
            foreach (Transform child in __instance.GetComponentsInChildren<Transform>(true))
                if (child.name == "Credit Container Layout Group") { container = child; break; }
            if (container == null)
            {
                _log.LogWarning("Credits layout container not found.");
                return;
            }
            if (container.Find("CHS_Credits_Header") != null) return;
            VerticalLayoutGroup layout = container.GetComponent<VerticalLayoutGroup>();
            bool dynamicLayout = layout != null && layout.enabled;
            RectTransform headerRt = container.Find("Text Section Header (4)") as RectTransform;
            RectTransform namesRt = container.Find("Credit Section Role & Name (8)") as RectTransform;
            RectTransform thanksRt = container.Find("Text Thanks For Playing") as RectTransform;
            Transform[] templates = dynamicLayout ? new Transform[]
            {
                container.Find("Spacer Medium (9)"), headerRt,
                container.Find("Spacer Smaller (6)"), namesRt
            } : new Transform[] { headerRt, namesRt };
            Transform anchor = container.Find("Spacer Large (2)");
            if (anchor == null) anchor = thanksRt;
            if ((dynamicLayout && anchor == null) || Array.Exists(templates, template => template == null))
            {
                _log.LogWarning("Credits section templates or insertion anchor not found.");
                return;
            }
            string[] names = dynamicLayout
                ? new string[] { "CHS_Credits_SpacerTop", "CHS_Credits_Header", "CHS_Credits_SpacerInner", "CHS_Credits_Names" }
                : new string[] { "CHS_Credits_Header", "CHS_Credits_Names" };
            float chsHeaderY = 0f, chsNamesY = 0f;
            if (!dynamicLayout)
                ComputeStaticCreditsY(headerRt.anchoredPosition.y, namesRt.anchoredPosition.y,
                    thanksRt != null ? thanksRt.anchoredPosition.y : namesRt.anchoredPosition.y - 435f,
                    out chsHeaderY, out chsNamesY);
            int index = anchor != null ? anchor.GetSiblingIndex() : container.childCount;
            for (int i = 0; i < templates.Length; i++)
            {
                Transform clone = UnityEngine.Object.Instantiate(templates[i], container, false);
                clone.name = names[i];
                clone.SetSiblingIndex(index + i);
                foreach (LocalizeStringEvent localizer in clone.GetComponentsInChildren<LocalizeStringEvent>(true))
                    localizer.enabled = false;
                bool isHeader = clone.name == "CHS_Credits_Header";
                if (isHeader || clone.name == "CHS_Credits_Names")
                {
                    Transform textNames = clone.Find("Text Names");
                    TMP_Text label = (textNames != null ? textNames : clone).GetComponentInChildren<TMP_Text>(true);
                    label.text = IgnorePrefix + (isHeader ? "简体中文汉化补丁"
                        : "原版汉化 / 统筹：Azure (Boolean137)\n汉化补充 / 完善：Cec1c");
                }
                if (!dynamicLayout)
                    ((RectTransform)clone).anchoredPosition = new Vector2(
                        isHeader ? headerRt.anchoredPosition.x : namesRt.anchoredPosition.x,
                        isHeader ? chsHeaderY : chsNamesY);
            }
            if (dynamicLayout) LayoutRebuilder.ForceRebuildLayoutImmediate(container as RectTransform);
        }

        private static void ComputeStaticCreditsY(float headerY, float namesY, float thanksY,
            out float chsHeaderY, out float chsNamesY)
        {
            float sectionOffset = namesY - headerY;
            chsHeaderY = thanksY < namesY ? namesY + (thanksY - namesY) * 0.38f : namesY - 165f;
            chsNamesY = chsHeaderY + sectionOffset;
        }

        private static void VersionPostfix(GameVersionText __instance)
        {
            TMP_Text label = __instance.GetComponent<TMP_Text>();
            if (label.text.Contains("Cec1c")) return;
            label.text = IgnorePrefix + label.text + "  <size=78%>| 简中补丁 Boolean137 / Cec1c</size>";
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Overflow;
        }

        private static void AddTerm(string keyUpper, string term)
        {
            if (string.IsNullOrEmpty(keyUpper) || string.IsNullOrEmpty(term)) return;
            string tUpper = term.Trim().ToUpperInvariant();
            if (tUpper.Length == 0) return;

            List<string> list;
            if (!_termsByKey.TryGetValue(keyUpper, out list))
            {
                list = new List<string>();
                _termsByKey.Add(keyUpper, list);
            }
            if (!list.Contains(tUpper))
            {
                list.Add(tUpper);
            }

            string compact = StripPunctuation(tUpper);
            if (compact.Length > 0 && !list.Contains(compact))
            {
                list.Add(compact);
            }
        }

        private static string StripPunctuation(string s)
        {
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c != ' ' && c != '·' && c != '-' && c != '—' && c != '_' && c != '\'' && c != '.' && c != '(' && c != ')' && c != '（' && c != '）')
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private void LoadTranslations()
        {
            try
            {
                string transRoot = Path.Combine(Paths.BepInExRootPath, "Translation");
                if (!Directory.Exists(transRoot)) return;

                string[] langDirs = Directory.GetDirectories(transRoot);
                Array.Sort(langDirs, StringComparer.OrdinalIgnoreCase);

                for (int d = 0; d < langDirs.Length; d++)
                {
                    string textDir = Path.Combine(langDirs[d], "Text");
                    if (!Directory.Exists(textDir)) continue;

                    string[] files = Directory.GetFiles(textDir, "*.txt");
                    Array.Sort(files, StringComparer.OrdinalIgnoreCase);

                    for (int i = 0; i < files.Length; i++)
                    {
                        LoadTranslationFile(files[i],
                            string.Equals(Path.GetFileName(langDirs[d]), "zh", StringComparison.OrdinalIgnoreCase));
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("NimaChineseSearch LoadTranslations failed: " + ex);
            }
        }

        private static void LoadTranslationFile(string path, bool isChinese)
        {
            foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string orig = line.Substring(0, eq).Replace("%3D", "=").Replace("\\r", "\r").Replace("\\n", "\n").Trim();
                if (orig.StartsWith("r:\"") || orig.StartsWith("sr:\"")) continue;
                string trans = line.Substring(eq + 1).Replace("%3D", "=").Replace("\\r", "\r").Replace("\\n", "\n").Trim();
                if (orig.Length == 0 || trans.Length == 0) continue;

                // Only zh supplies dialogue/display translations; other languages remain search-only.
                if (isChinese)
                {
                    if (!_exactTrans.ContainsKey(orig)) _exactTrans.Add(orig, trans);
                    string norm = NormalizePunct(orig);
                    if (!_normTrans.ContainsKey(norm)) _normTrans.Add(norm, trans);
                    string clean = _tagRegex.Replace(norm, "").Trim();
                    if (clean.Length > 0 && !_cleanTrans.ContainsKey(clean)) _cleanTrans.Add(clean, trans);
                }
                if (orig.Length > 60) continue;
                string searchOrig = orig.Replace("\n", " ");
                string searchTrans = trans.Replace("\n", " ");
                string keyUpper = searchOrig.ToUpperInvariant();
                AddTerm(keyUpper, searchOrig);
                AddTerm(keyUpper, searchTrans);
                if (isChinese && (Path.GetFileName(path) == "01_Elements.txt" || !_displayZhByKey.ContainsKey(searchOrig)))
                    _displayZhByKey[searchOrig] = searchTrans;
            }
        }

        private static bool HasNonAscii(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] > 127) return true;
            }
            return false;
        }

        private static bool IsSubsequence(string needle, string haystack)
        {
            if (needle.Length > haystack.Length) return false;
            int ni = 0;
            for (int hi = 0; hi < haystack.Length && ni < needle.Length; hi++)
            {
                if (haystack[hi] == needle[ni]) ni++;
            }
            return ni == needle.Length;
        }

        private static bool TokenMatchesTerm(string token, string term)
        {
            if (term.Contains(token)) return true;
            if (token.Length >= 2 && HasNonAscii(token))
            {
                if (IsSubsequence(token, term)) return true;
            }
            return false;
        }

        private static void IsMatchPostfix(string keyTerm, string searchUpperInvariant, ref bool __result)
        {
            if (__result) return;
            if (string.IsNullOrEmpty(keyTerm) || string.IsNullOrEmpty(searchUpperInvariant)) return;

            string query = searchUpperInvariant.Trim();
            if (query.Length == 0) return;

            string keyUpper = keyTerm.ToUpperInvariant();
            string keyCompact = StripPunctuation(keyUpper);
            List<string> terms;
            _termsByKey.TryGetValue(keyUpper, out terms);

            string[] tokens = query.Split(_spaceSplit, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0) return;

            for (int i = 0; i < tokens.Length; i++)
            {
                string tk = StripPunctuation(tokens[i]);
                if (tk.Length == 0) tk = tokens[i];

                bool tokenMatched = TokenMatchesTerm(tk, keyUpper) || TokenMatchesTerm(tk, keyCompact);
                if (!tokenMatched && terms != null)
                {
                    for (int j = 0; j < terms.Count; j++)
                    {
                        if (TokenMatchesTerm(tk, terms[j]))
                        {
                            tokenMatched = true;
                            break;
                        }
                    }
                }
                if (!tokenMatched) return;
            }

            __result = true;
        }
    }
}
