using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;

[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace NimaChineseSearch
{
    [BepInPlugin("com.nima.chinesesearch", "Nima Chinese Search", "2.0.0")]
    public class NimaChineseSearchPlugin : BaseUnityPlugin
    {
        private static readonly Dictionary<string, List<string>> _termsByKey = new Dictionary<string, List<string>>();
        private static readonly Dictionary<string, string> _displayZhByKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly char[] _spaceSplit = new char[] { ' ', '\t', '\u3000' };
        private static readonly Dictionary<string, string> _categoryByZh = new Dictionary<string, string>
        {
            { "身体与健康", "Body & Health" }, { "生死", "Life & Death" },
            { "心理", "Mental" }, { "地点", "Locations" }, { "自然", "Nature" },
            { "物品", "Objects" }, { "人际关系", "Relationships" },
            { "预言", "Prophetic" }, { "番茄男孩", "Tomato Boy" }, { "收藏", "Favourite" }
        };
        private static bool _bilingualMode;
        private static ManualLogSource _log;
        private Harmony _harmony;
        private static readonly Dictionary<string, Texture2D> _diaryTextures = new Dictionary<string, Texture2D>();
        // A controller may be recreated, or an asset may use a different pivot/PPU.
        private static readonly Dictionary<Sprite, Sprite> _diaryZhByOriginal = new Dictionary<Sprite, Sprite>();
        private static readonly Dictionary<Sprite, Sprite> _diaryOriginalByZh = new Dictionary<Sprite, Sprite>();

        private void Awake()
        {
            _log = Logger;
            LoadTranslations();
            try
            {
                _harmony = new Harmony("com.nima.chinesesearch");
                Patch(typeof(ConceptSearchTermsManager), "IsMatch", new Type[] { typeof(string), typeof(string) }, null, "IsMatchPostfix");
                Patch(typeof(WordBank), "ddfilter", new Type[] { typeof(int) }, "FilterPrefix", "FilterPostfix");
                Patch(typeof(Concept), "SetText", Type.EmptyTypes, null, "ConceptTextPostfix");
                // This runs AFTER Unity's persistent localization listeners, including asynchronous updates.
                Patch(typeof(LocalizeStringEvent), "UpdateString", new Type[] { typeof(string) }, null, "LocalizedTextPostfix");
                Patch(typeof(DiaryController), "OnEnable", Type.EmptyTypes, null, "DiaryPostfix");
                Logger.LogInfo("NimaChineseSearch v2.0.0 loaded. Search keys: " + _termsByKey.Count + "; Chinese labels: " + _displayZhByKey.Count + ". F8: bilingual cards / original diary.");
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

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.F8)) return;
            _bilingualMode = !_bilingualMode;
            foreach (Concept concept in UnityEngine.Object.FindObjectsOfType<Concept>())
                RefreshConcept(concept);
            if (DiaryController.inst != null && DiaryController.inst.isActiveAndEnabled)
                RefreshDiary(DiaryController.inst);
            Logger.LogInfo(_bilingualMode ? "F8: bilingual cards, original diary." : "F8: Chinese cards and diary.");
        }

        private static void FilterPrefix(WordBank __instance, int i, out string __state)
        {
            __state = null;
            if (i <= 0 || i >= __instance.filterDropdown.options.Count) return;
            string original = __instance.filterDropdown.options[i].text;
            string category;
            if (_categoryByZh.TryGetValue(original.Trim().TrimStart(new char[] { '\u180e' }).Trim(), out category))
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
            string text = "\u180e" + zh;
            if (_bilingualMode && !string.Equals(zh, concept.conceptText, StringComparison.Ordinal))
                text += "\n<size=65%>" + concept.conceptText + "</size>";
            if (label.text != text) label.text = text;
        }

        private static void DiaryPostfix(DiaryController __instance)
        {
            RefreshDiary(__instance);
        }

        private static string DiaryTextureFile(string spriteName, string textureName)
        {
            string name = (spriteName ?? "") + " " + (textureName ?? "");
            if (name.IndexOf("DiaryPages", StringComparison.OrdinalIgnoreCase) < 0) return null;
            return name.IndexOf("Night", StringComparison.OrdinalIgnoreCase) >= 0
                ? "DiaryPages_Night.png" : "DiaryPages.png";
        }

        private static void RefreshDiary(DiaryController controller)
        {
            SpriteRenderer renderer = controller.diary;
            if (renderer == null || renderer.sprite == null) return;
            Sprite original;
            if (!_diaryOriginalByZh.TryGetValue(renderer.sprite, out original)) original = renderer.sprite;
            string textureFile = DiaryTextureFile(original.name, original.texture == null ? null : original.texture.name);
            if (textureFile == null) return;
            if (_bilingualMode)
            {
                renderer.sprite = original;
                return;
            }
            Texture2D texture;
            if (!_diaryTextures.TryGetValue(textureFile, out texture))
            {
                // Cache a failed attempt as null so a missing variant logs once, independently of the other.
                _diaryTextures.Add(textureFile, null);
                string path = Path.Combine(Paths.BepInExRootPath, "Translation", "zh", "Texture", textureFile);
                if (!File.Exists(path))
                {
                    _log.LogWarning("Chinese diary texture not found: " + path);
                    return;
                }
                try
                {
                    byte[] png = File.ReadAllBytes(path);
                    Texture2D loaded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!ImageConversion.LoadImage(loaded, png))
                    {
                        UnityEngine.Object.Destroy(loaded);
                        throw new InvalidDataException("Unable to decode diary PNG: " + path);
                    }
                    texture = loaded;
                    _diaryTextures[textureFile] = texture;
                }
                catch (Exception ex)
                {
                    _log.LogError("Chinese diary load failed: " + ex);
                }
            }
            if (texture == null) return;
            Sprite translated;
            if (!_diaryZhByOriginal.TryGetValue(original, out translated))
            {
                Rect rect = original.rect;
                // Preserve the original geometry. The supplied texture is the same full-size asset.
                if (rect.width != texture.width || rect.height != texture.height)
                {
                    _log.LogError("Chinese diary dimensions do not match original sprite: " + rect.size);
                    return;
                }
                Vector2 pivot = new Vector2(original.pivot.x / rect.width, original.pivot.y / rect.height);
                translated = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, original.pixelsPerUnit);
                translated.name = Path.GetFileNameWithoutExtension(textureFile) + "_zh";
                _diaryZhByOriginal.Add(original, translated);
                _diaryOriginalByZh.Add(translated, original);
            }
            renderer.sprite = translated;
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
                        string[] lines = File.ReadAllLines(files[i], Encoding.UTF8);
                        for (int j = 0; j < lines.Length; j++)
                        {
                            string line = lines[j].Trim();
                            if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;

                            int eq = line.IndexOf('=');
                            if (eq <= 0) continue;

                            string orig = line.Substring(0, eq).Replace("%3D", "=").Trim();
                            if (orig.StartsWith("r:\"") || orig.StartsWith("sr:\"")) continue;

                            string trans = line.Substring(eq + 1).Replace("%3D", "=").Replace("\\n", " ").Trim();
                            if (orig.Length == 0 || orig.Length > 60 || trans.Length == 0) continue;

                            string keyUpper = orig.ToUpperInvariant();
                            AddTerm(keyUpper, orig);
                            AddTerm(keyUpper, trans);
                            if (string.Equals(Path.GetFileName(langDirs[d]), "zh", StringComparison.OrdinalIgnoreCase)
                                && (Path.GetFileName(files[i]) == "01_Elements.txt" || !_displayZhByKey.ContainsKey(orig)))
                                _displayZhByKey[orig] = trans;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("NimaChineseSearch LoadTranslations failed: " + ex);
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
