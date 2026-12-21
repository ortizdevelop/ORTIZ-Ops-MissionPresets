using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MissionPresets
{
    internal class PresetsUI : MonoBehaviour
    {
        private MissionPicker picker;
        private Action refreshTabs;
        private TMP_Text buttonLabel;
        private string note;
        private float noteUntil;

        private void Notify(string text)
        {
            note = text;
            noteUntil = Time.unscaledTime + 5f;
        }

        private bool visible;
        private bool editing;
        private Rect rect;
        private Vector2 scroll, editScroll;
        private int selected = -1;
        private string newName = "";
        private GUIStyle head, ok, small;
        private readonly Dictionary<string, string> textCache = new Dictionary<string, string>();

        private PresetStore Store => Plugin.I.Store;

        internal void Bind(MissionPicker owner, Button close, Action refresh)
        {
            picker = owner;
            refreshTabs = refresh;
            if (close == null || close.GetComponentInChildren<TMP_Text>(true) == null)
            {
                Plugin.Log.LogWarning("Cannot find the Customize mission button template. Use " + Plugin.ToggleKey.Value);
                return;
            }

            // Both the single-player menu and the lobby use a centered Close button.
            // Keep its anchors, pivot, navigation styling and canvas scaling.
            var button = Instantiate(close, close.transform.parent, false);
            button.name = "ORTIZ Mission Presets";
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(Toggle);
            var source = (RectTransform)close.transform;
            var target = (RectTransform)button.transform;
            target.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 210f);
            target.anchoredPosition = source.anchoredPosition +
                Vector2.left * (source.rect.width * source.pivot.x + 12f + target.rect.width * (1f - target.pivot.x));
            buttonLabel = button.GetComponentInChildren<TMP_Text>(true);
            buttonLabel.enableAutoSizing = true;
            buttonLabel.fontSizeMax = close.GetComponentInChildren<TMP_Text>(true).fontSize;
            UpdateLabel();
        }

        private void UpdateLabel()
        {
            if (buttonLabel != null) buttonLabel.text = L.T("Mission presets", "Пресеты миссии");
        }

        private void LanguageChanged(object sender, EventArgs args) => UpdateLabel();

        private void OnEnable()
        {
            L.Language.SettingChanged += LanguageChanged;
            UpdateLabel();
        }

        private void OnDisable()
        {
            L.Language.SettingChanged -= LanguageChanged;
            Hide();
        }

        private void Hide()
        {
            visible = editing = false;
            note = null;
        }

        private void Toggle()
        {
            if (visible) { Hide(); return; }
            if (!isActiveAndEnabled || picker == null || picker.Mission == null) return;
            float height = Mathf.Min(560f, Screen.height - 120f);
            rect = new Rect(Mathf.Max(0, Screen.width - 560), Mathf.Min(90f, Screen.height - height - 110f), 540f, height);
            visible = true;
        }

        private void Update()
        {
            if (Plugin.ToggleKey.Value.IsDown()) Toggle();
        }

        private int stylesFor = -1;
        private GUIStyle accentLabel, accentValue, tileOn;

        private void Styles()
        {
            if (head != null && stylesFor == Theme.Version) return;
            stylesFor = Theme.Version;
            head = Theme.Header;
            ok = Theme.OkLabel;
            small = Theme.Small;
            accentLabel = new GUIStyle(Theme.Header);
            accentLabel.normal.textColor = Theme.AccentColor;
            accentValue = new GUIStyle(Theme.Value);
            accentValue.normal.textColor = Theme.AccentColor;
            tileOn = new GUIStyle(Theme.TileBox);
            tileOn.normal.background = Theme.Tex(new Color(0.18f, 0.19f, 0.22f));
        }

        private void OnGUI()
        {
            if (!visible || picker == null || !picker.isActiveAndEnabled) return;
            Theme.Apply();
            Styles();
            rect = GUILayout.Window(0x4D5053, rect, Draw, "", Theme.Window);
            rect.x = Mathf.Clamp(rect.x, 0, Mathf.Max(0, Screen.width - rect.width));
            rect.y = Mathf.Clamp(rect.y, 0, Mathf.Max(0, Screen.height - rect.height - 100f));
            if (editing && selected >= 0 && selected < Store.presets.Count)
            {
                var er = new Rect(rect.x - 500, rect.y, 490, Mathf.Min(Screen.height - rect.y - 100, 760));
                if (er.x < 0) er.x = Mathf.Min(rect.xMax + 10, Screen.width - er.width);
                GUILayout.Window(0x4D5054, er, DrawEditor, "", Theme.Window);
            }
            if (note != null && Time.unscaledTime < noteUntil)
            {
                var nr = new Rect(Screen.width * 0.5f - 300, 8, 600, 34);
                GUI.Box(nr, note, Theme.Toast);
                GUI.DrawTexture(new Rect(nr.x, nr.y, 3f, nr.height), Theme.Tex(Theme.AccentColor));
            }
        }

        private void Draw(int id)
        {
            var m = picker?.Mission;
            GUILayout.BeginVertical(Theme.Content);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"ORTIZ <color=#{Theme.AccentHex}>OPS</color>", Theme.Title);
            GUILayout.FlexibleSpace();
            GUILayout.Label("MISSIONPRESETS", Theme.Caps);
            GUILayout.EndHorizontal();
            GUILayout.Label(L.T("MISSION", "МИССИЯ"), Theme.Caps);
            GUILayout.Label(m != null ? m.Name : L.T("not selected", "не выбрана"), head);
            Theme.Rule();
            GUILayout.Space(6);

            // ---- auto apply
            GUILayout.BeginHorizontal();
            GUILayout.Label(L.T("Apply automatically", "Применять автоматически"), Theme.RowLabel, GUILayout.Width(180));
            var names = new List<string> { L.T("off", "выкл") };
            names.AddRange(Store.presets.Select(p => p.name));
            int cur = string.IsNullOrEmpty(Store.autoApply) ? 0 : Mathf.Max(0, names.IndexOf(Store.autoApply));
            if (GUILayout.Button("◄", Theme.PrimaryMini, GUILayout.Width(34))) { int ni = (cur - 1 + names.Count) % names.Count; SetAuto(ni == 0 ? "" : names[ni]); }
            GUILayout.Label(names[cur], cur == 0 ? Theme.Value : accentValue, GUILayout.ExpandWidth(true));
            if (GUILayout.Button("►", Theme.PrimaryMini, GUILayout.Width(34))) { int ni = (cur + 1) % names.Count; SetAuto(ni == 0 ? "" : names[ni]); }
            GUILayout.EndHorizontal();
            GUILayout.Label(L.T("This preset is applied by itself whenever you select a mission. You can still tweak things in the game's Customize Mission window afterwards.", "При выборе любой миссии этот пресет применяется сам. Потом можно поправить что-то в окне игры «Настроить миссию»."), small);

            // ---- list
            GUILayout.Space(6);
            scroll = Theme.Scroll(scroll, GUILayout.ExpandHeight(true));
            if (Store.presets.Count == 0) GUILayout.Label(L.T("No presets yet. Set up a mission in the game's window and press \"Save current mission settings as a new preset\".", "Пресетов пока нет. Настрой миссию в окне игры и нажми «Сохранить текущие настройки миссии как новый пресет»."), small);
            for (int i = 0; i < Store.presets.Count; i++)
            {
                var p = Store.presets[i];
                GUILayout.BeginVertical(selected == i ? tileOn : Theme.TileBox);
                GUILayout.BeginHorizontal();
                bool sel = GUILayout.Toggle(selected == i, "", GUILayout.Width(24));
                if (sel && selected != i) { selected = i; newName = p.name; textCache.Clear(); }
                GUILayout.Label(p.name + (Store.autoApply == p.name ? $"  <color=#{Theme.AccentHex}>" + L.T("AUTO", "АВТО") + "</color>" : ""), head);
                GUILayout.FlexibleSpace();
                GUI.enabled = m != null;
                if (GUILayout.Button(L.T("Apply", "Применить"), Theme.Primary, GUILayout.Width(110)))
                {
                    if (Plugin.ApplyToPicker(picker, p, out var msg)) refreshTabs();
                    Notify(msg);
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                if (selected == i)
                {
                    GUILayout.Label(L.T("Taken from mission: ", "Снят с миссии: ") + (string.IsNullOrEmpty(p.capturedFrom) ? "—" : p.capturedFrom), small);
                    GUILayout.Space(4);
                    GUILayout.Label(L.T("WHAT TO APPLY", "ЧТО ПРИМЕНЯТЬ"), Theme.Caps);
                    GUILayout.BeginHorizontal();
                    p.applyParameters = GUILayout.Toggle(p.applyParameters, L.T("Parameters", "Параметры"));
                    p.applyEnvironment = GUILayout.Toggle(p.applyEnvironment, L.T("Environment", "Окружение"));
                    p.applyFactions = GUILayout.Toggle(p.applyFactions, L.T("Factions", "Фракции"));
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                    GUI.enabled = p.applyFactions;
                    p.applySupplies = GUILayout.Toggle(p.applySupplies, L.T("Faction unit supplies", "Запасы техники фракций"));
                    p.applyRestrictions = GUILayout.Toggle(p.applyRestrictions, L.T("Aircraft / weapon bans", "Запреты самолётов и оружия"));
                    GUI.enabled = true;
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                    GUILayout.Space(4);
                    GUILayout.BeginHorizontal();
                    newName = GUILayout.TextField(newName ?? "", GUILayout.ExpandWidth(true));
                    if (GUILayout.Button(L.T("Rename", "Переименовать"), GUILayout.Width(150)) && !string.IsNullOrWhiteSpace(newName))
                    {
                        if (Store.autoApply == p.name) Store.autoApply = newName.Trim();
                        p.name = newName.Trim();
                        Plugin.I.Save();
                    }
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                    GUI.enabled = m != null;
                    if (GUILayout.Button(L.T("Overwrite from mission", "Перезаписать из миссии"), GUILayout.ExpandWidth(true)))
                    {
                        p.RecaptureFrom(m);
                        textCache.Clear();
                        Plugin.I.Save();
                        Notify(L.T($"Preset \"{p.name}\" updated with the settings of \"{m.Name}\"", $"Пресет «{p.name}» обновлён настройками «{m.Name}»"));
                    }
                    GUI.enabled = true;
                    if (GUILayout.Button(editing ? L.T("Close editor", "Закрыть редактор") : L.T("Edit", "Редактировать"), GUILayout.Width(150))) editing = !editing;
                    if (GUILayout.Button(L.T("Delete", "Удалить"), GUILayout.Width(90)))
                    {
                        if (Store.autoApply == p.name) Store.autoApply = "";
                        Store.presets.RemoveAt(i);
                        textCache.Clear();
                        selected = -1;
                        editing = false;
                        Plugin.I.Save();
                        GUILayout.EndHorizontal();
                        GUILayout.EndVertical();
                        break;
                    }
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndVertical();
                if (selected == i && Event.current.type == EventType.Repaint)
                {
                    var tr = GUILayoutUtility.GetLastRect();
                    GUI.DrawTexture(new Rect(tr.x, tr.y, 3f, tr.height), Theme.Tex(Theme.AccentColor));
                }
            }
            GUILayout.EndScrollView();

            // ---- new
            GUI.enabled = m != null;
            if (GUILayout.Button(L.T("Save current mission settings as a new preset", "Сохранить текущие настройки миссии как новый пресет"), Theme.Primary, GUILayout.Height(34)))
            {
                string baseName = m.Name ?? L.T("Preset", "Пресет");
                string name = baseName;
                int k = 2;
                while (Store.presets.Any(x => x.name == name)) name = baseName + " " + k++;
                Store.presets.Add(Preset.Capture(m, name));
                selected = Store.presets.Count - 1;
                newName = name;
                Plugin.I.Save();
                Notify(L.T($"Preset \"{name}\" saved", $"Сохранён пресет «{name}»"));
            }
            GUI.enabled = true;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("Save changes", "Сохранить изменения"))) { Plugin.I.Save(); Notify(L.T("Presets saved", "Пресеты сохранены")); }
            if (GUILayout.Button(L.Ru ? "EN" : "RU", GUILayout.Width(44))) L.Language.Value = L.Ru ? UiLanguage.English : UiLanguage.Russian;
            if (GUILayout.Button(L.T("Hide (", "Скрыть (") + Plugin.ToggleKey.Value + ")")) Hide();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUI.DragWindow(new Rect(0, 0, 10000, 48));
        }

        private void SetAuto(string name)
        {
            Store.autoApply = name ?? "";
            Plugin.I.Save();
        }

        // ================= editor (all values of a preset) =================

        private static readonly Dictionary<string, (string en, string ru)> Labels = new Dictionary<string, (string en, string ru)>
        {
            { "cloudRandom", ("Cloud variation (0–1)", "Разброс облачности (0–1)") },
            { "allowEventContent", ("Event content", "Ивентовый контент") }, { "playerMode", ("Player mode (0/1/2)", "Режим игроков (0/1/2)") }, { "playerStartingRank", ("Starting rank", "Стартовый ранг") },
            { "rankMultiplier", ("Rank multiplier", "Множитель ранга") }, { "allowRespawn", ("Respawn", "Возрождение") }, { "successfulSortieBonus", ("Successful sortie bonus", "Бонус за успешный вылет") },
            { "nuclearEscalationThreshold", ("Nuclear escalation threshold", "Порог ядерной эскалации") }, { "strategicEscalationThreshold", ("Strategic escalation threshold", "Порог стратегической эскалации") },
            { "minRankTacticalWarhead", ("Min. rank: tactical warheads", "Мин. ранг: тактич. ЯО") }, { "minRankStrategicWarhead", ("Min. rank: strategic warheads", "Мин. ранг: стратег. ЯО") },
            { "wrecksMaxNumber", ("Max. wrecks", "Макс. обломков") }, { "wrecksDecayTime", ("Wreck decay time", "Время исчезновения обломков") },
            { "timeOfDay", ("Time of day (0–24)", "Время суток (0–24)") }, { "timeFactor", ("Time speed", "Скорость времени") }, { "weatherIntensity", ("Weather (0–1)", "Погода (0–1)") },
            { "cloudAltitude", ("Cloud altitude, m", "Высота облаков, м") }, { "windSpeed", ("Wind speed", "Скорость ветра") }, { "windTurbulence", ("Turbulence (0–1)", "Турбулентность (0–1)") },
            { "windHeading", ("Wind heading, °", "Направление ветра, °") }, { "windRandomHeading", ("Heading spread, °", "Разброс направления, °") }, { "moonPhase", ("Moon phase", "Фаза луны") },
            { "preventJoin", ("Prevent players joining", "Запрет входа игрокам") }, { "preventDonation", ("Prevent donations", "Запрет пожертвований") }, { "startingBalance", ("Starting balance", "Стартовая казна") },
            { "playerJoinAllowance", ("Money when a player joins", "Деньги при входе игрока") }, { "playerTaxRate", ("Player tax rate (0–1)", "Налог с игроков (0–1)") }, { "regularIncome", ("Regular income", "Регулярный доход") },
            { "excessFundsDistributePercent", ("Excess funds distribution (0–1)", "Раздача излишков (0–1)") }, { "killReward", ("Kill reward (1 = 100%)", "Награда за уничтожение (1 = 100%)") },
            { "airSkillMultiplier", ("AI skill: aircraft", "Навык ИИ: авиация") }, { "surfaceSkillMultiplier", ("AI skill: ground/naval", "Навык ИИ: наземка/флот") },
            { "startingWarheads", ("Starting warheads", "Стартовые боеголовки") }, { "reserveWarheads", ("Reserve warheads", "Резерв боеголовок") }, { "reserveAirframes", ("Reserve airframes", "Резерв самолётов") },
            { "extraReservesPerPlayer", ("Extra reserves per player", "Доп. резерв на игрока") }, { "AIAircraftLimit", ("AI aircraft limit", "Лимит самолётов ИИ") },
            { "reduceAIPerFriendlyPlayer", ("Less AI per friendly player", "Меньше ИИ за союзного игрока") }, { "addAIPerEnemyPlayer", ("More AI per enemy player", "Больше ИИ за вражеского игрока") }
        };

        private void DrawEditor(int id)
        {
            var p = Store.presets[selected];
            GUILayout.BeginVertical(Theme.Content);
            GUILayout.Label(L.T("EDITOR", "РЕДАКТОР"), Theme.Caps);
            GUILayout.Label(p.name, Theme.Title);
            Theme.Rule();
            editScroll = Theme.Scroll(editScroll, GUILayout.ExpandHeight(true));
            GUILayout.Label(L.T("PARAMETERS", "ПАРАМЕТРЫ"), accentLabel);
            Fields(p.parameters, selected + ".par");
            GUILayout.Label(L.T("ENVIRONMENT", "ОКРУЖЕНИЕ"), accentLabel);
            Fields(p.environment, selected + ".env");
            foreach (var f in p.factions)
            {
                GUILayout.Label(L.T("FACTION ", "ФРАКЦИЯ ") + f.factionName, accentLabel);
                Fields(f, selected + ".fac." + f.factionName);
                GUILayout.Label(L.T($"Unit supplies: {f.supplies.Count} entries, restricted aircraft: {f.restrictedAircraft.Count}, weapons: {f.restrictedWeapons.Count} (changed via \"Overwrite from current mission\")", $"Запасы техники: {f.supplies.Count} позиций, запрещено самолётов: {f.restrictedAircraft.Count}, оружия: {f.restrictedWeapons.Count} (меняются через «Перезаписать из текущей миссии»)"), small);
            }
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("Save", "Сохранить"), Theme.Primary)) { Plugin.I.Save(); Notify(L.T("Preset saved", "Пресет сохранён")); }
            if (GUILayout.Button(L.T("Close", "Закрыть"))) { Plugin.I.Save(); editing = false; }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void Fields(object obj, string prefix)
        {
            foreach (var fi in obj.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                bool optional = fi.FieldType == typeof(float?);
                if (!optional && fi.FieldType != typeof(float) && fi.FieldType != typeof(int) && fi.FieldType != typeof(bool)) continue;
                string label = Labels.TryGetValue(fi.Name, out var l) ? L.T(l.en, l.ru) : fi.Name;
                GUILayout.BeginHorizontal();
                GUILayout.Label(label, Theme.RowLabel, GUILayout.Width(260));
                if (fi.FieldType == typeof(bool))
                {
                    bool v = (bool)fi.GetValue(obj);
                    bool nv = GUILayout.Toggle(v, v ? L.T("yes", "да") : L.T("no", "нет"));
                    if (nv != v) fi.SetValue(obj, nv);
                }
                else
                {
                    string key = prefix + "." + fi.Name;
                    string shown = fi.FieldType == typeof(int)
                        ? ((int)fi.GetValue(obj)).ToString(CultureInfo.InvariantCulture)
                        : ((float?)fi.GetValue(obj))?.ToString("0.###", CultureInfo.InvariantCulture) ?? "";
                    if (!textCache.TryGetValue(key, out var text)) text = shown;
                    string nt = GUILayout.TextField(text, GUILayout.Width(130));
                    textCache[key] = nt;
                    string norm = nt.Replace(',', '.');
                    if (nt != text)
                    {
                        if (optional && string.IsNullOrWhiteSpace(norm)) fi.SetValue(obj, null);
                        else if (fi.FieldType == typeof(int) && int.TryParse(norm, NumberStyles.Integer, CultureInfo.InvariantCulture, out int iv)) fi.SetValue(obj, iv);
                        else if ((optional || fi.FieldType == typeof(float)) && float.TryParse(norm, NumberStyles.Float, CultureInfo.InvariantCulture, out float fv)) fi.SetValue(obj, fv);
                    }
                }
                GUILayout.EndHorizontal();
            }
        }
    }
}
