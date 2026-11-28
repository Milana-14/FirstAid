using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using OrganismSim.Core;
using OrganismSim.Diagnoses;
using UnityEditor;
using UnityEngine;

public class HandbookLocalizationLinker : EditorWindow
{
    [SerializeField] private HandbookDatabase targetDatabase;
    [SerializeField] private TextAsset handbookCsv;
    [SerializeField] private bool addMissingEntries = true;
    [SerializeField] private bool overwriteExistingKeys = false;
    [SerializeField] private bool checkAgainstCsv = true;

    private string _report = string.Empty;
    private Vector2 _scroll;

    [MenuItem("Tools/Handbook/Link Localization Keys")]
    public static void OpenWindow()
    {
        var window = GetWindow<HandbookLocalizationLinker>("Handbook Key Linker");
        window.minSize = new Vector2(460, 300);

        if (window.targetDatabase == null)
        {
            string guid = AssetDatabase.FindAssets("t:HandbookDatabase").FirstOrDefault();
            if (!string.IsNullOrEmpty(guid))
                window.targetDatabase = AssetDatabase.LoadAssetAtPath<HandbookDatabase>(AssetDatabase.GUIDToAssetPath(guid));
        }

        if (window.handbookCsv == null)
        {
            string csvGuid = AssetDatabase.FindAssets("Handbook_Table t:TextAsset").FirstOrDefault();
            if (!string.IsNullOrEmpty(csvGuid))
                window.handbookCsv = AssetDatabase.LoadAssetAtPath<TextAsset>(AssetDatabase.GUIDToAssetPath(csvGuid));
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Связывание HandbookDatabase с ключами локализации", EditorStyles.boldLabel);

        targetDatabase = (HandbookDatabase)EditorGUILayout.ObjectField(
            "Handbook Database", targetDatabase, typeof(HandbookDatabase), false);

        handbookCsv = (TextAsset)EditorGUILayout.ObjectField(
            "Handbook_Table.csv", handbookCsv, typeof(TextAsset), false);

        EditorGUILayout.Space(4);
        addMissingEntries = EditorGUILayout.ToggleLeft("Добавлять недостающие записи (симптомы, диагнозы, советы)", addMissingEntries);
        overwriteExistingKeys = EditorGUILayout.ToggleLeft("Перезаписывать уже заполненные ключи", overwriteExistingKeys);
        checkAgainstCsv = EditorGUILayout.ToggleLeft("Проверять наличие ключей в CSV", checkAgainstCsv);

        EditorGUILayout.Space(8);
        using (new EditorGUI.DisabledScope(targetDatabase == null))
        {
            if (GUILayout.Button("Связать ключи", GUILayout.Height(30)))
            {
                LinkAll();
            }
        }

        if (!string.IsNullOrEmpty(_report))
        {
            EditorGUILayout.Space(8);
            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));
            EditorGUILayout.TextArea(_report, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }
    }

    private void LinkAll()
    {
        Undo.RecordObject(targetDatabase, "Link Handbook Localization Keys");

        var so = new SerializedObject(targetDatabase);
        var symptomsProp = so.FindProperty("symptoms");
        var diagnosesProp = so.FindProperty("diagnoses");
        var tipsProp = so.FindProperty("actionsAndTips");

        HashSet<string> csvKeys = (checkAgainstCsv && handbookCsv != null)
            ? ReadCsvKeys(handbookCsv.text)
            : null;

        List<string> csvTipIds = (handbookCsv != null)
            ? ExtractTipIds(ReadCsvKeys(handbookCsv.text))
            : new List<string>();

        var logs = new List<string>();
        int missingCount = 0;

        // Симптомы
        var seenSymptoms = new HashSet<SymptomType>();
        for (int i = 0; i < symptomsProp.arraySize; i++)
        {
            var item = symptomsProp.GetArrayElementAtIndex(i);
            var type = (SymptomType)item.FindPropertyRelative("symptom").enumValueIndex;
            seenSymptoms.Add(type);
            BindSymptom(item, type, csvKeys, ref missingCount, logs, force: false);
        }

        if (addMissingEntries)
        {
            foreach (SymptomType type in Enum.GetValues(typeof(SymptomType)))
            {
                if (seenSymptoms.Contains(type)) continue;
                symptomsProp.arraySize++;
                var item = symptomsProp.GetArrayElementAtIndex(symptomsProp.arraySize - 1);
                item.FindPropertyRelative("symptom").enumValueIndex = (int)type;
                item.FindPropertyRelative("urgency").enumValueIndex = (int)UrgencyLevel.Medium;
                item.FindPropertyRelative("possibleDiagnoses").arraySize = 0;
                BindSymptom(item, type, csvKeys, ref missingCount, logs, force: true);
            }
        }

        // Диагнозы
        var seenDiagnoses = new HashSet<DiagnosisType>();
        for (int i = 0; i < diagnosesProp.arraySize; i++)
        {
            var item = diagnosesProp.GetArrayElementAtIndex(i);
            var type = (DiagnosisType)item.FindPropertyRelative("diagnosis").enumValueIndex;
            seenDiagnoses.Add(type);
            BindDiagnosis(item, type, csvKeys, ref missingCount, logs, force: false);
        }

        if (addMissingEntries)
        {
            foreach (DiagnosisType type in Enum.GetValues(typeof(DiagnosisType)))
            {
                if (seenDiagnoses.Contains(type)) continue;
                diagnosesProp.arraySize++;
                var item = diagnosesProp.GetArrayElementAtIndex(diagnosesProp.arraySize - 1);
                item.FindPropertyRelative("diagnosis").enumValueIndex = (int)type;
                item.FindPropertyRelative("urgency").enumValueIndex = (int)UrgencyLevel.High;
                item.FindPropertyRelative("commonSymptoms").arraySize = 0;
                BindDiagnosis(item, type, csvKeys, ref missingCount, logs, force: true);
            }
        }

        // Советы
        var seenTips = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < tipsProp.arraySize; i++)
        {
            var item = tipsProp.GetArrayElementAtIndex(i);
            string id = item.FindPropertyRelative("id").stringValue;
            if (!string.IsNullOrWhiteSpace(id))
                seenTips.Add(id);
            BindTip(item, id, csvKeys, ref missingCount, logs, force: false);
        }

        if (addMissingEntries)
        {
            foreach (string tipId in csvTipIds)
            {
                if (seenTips.Contains(tipId)) continue;
                tipsProp.arraySize++;
                var item = tipsProp.GetArrayElementAtIndex(tipsProp.arraySize - 1);
                item.FindPropertyRelative("id").stringValue = tipId;
                BindTip(item, tipId, csvKeys, ref missingCount, logs, force: true);
            }
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(targetDatabase);
        AssetDatabase.SaveAssets();

        logs.Insert(0, $"Готово. Не найдено в CSV: {missingCount}");
        _report = string.Join("\n", logs);
    }

    private void BindSymptom(SerializedProperty item, SymptomType type, HashSet<string> csvKeys, ref int missingCount, List<string> logs, bool force)
    {
        string p = $"symptom.{type}";
        SetKey(item.FindPropertyRelative("nameKey"), $"{p}.name", csvKeys, ref missingCount, logs, force);
        SetKey(item.FindPropertyRelative("descriptionKey"), $"{p}.desc", csvKeys, ref missingCount, logs, force);
        SetKey(item.FindPropertyRelative("whenDangerousKey"), $"{p}.danger", csvKeys, ref missingCount, logs, force);
        SetKey(item.FindPropertyRelative("firstAidStepsKey"), $"{p}.aid", csvKeys, ref missingCount, logs, force);
        SetKey(item.FindPropertyRelative("keywordsKey"), $"{p}.keywords", csvKeys, ref missingCount, logs, force);
    }

    private void BindDiagnosis(SerializedProperty item, DiagnosisType type, HashSet<string> csvKeys, ref int missingCount, List<string> logs, bool force)
    {
        string p = $"diagnosis.{type}";
        SetKey(item.FindPropertyRelative("nameKey"), $"{p}.name", csvKeys, ref missingCount, logs, force);
        SetKey(item.FindPropertyRelative("summaryKey"), $"{p}.summary", csvKeys, ref missingCount, logs, force);
        SetKey(item.FindPropertyRelative("stepsKey"), $"{p}.steps", csvKeys, ref missingCount, logs, force);
        SetKey(item.FindPropertyRelative("doNotDoKey"), $"{p}.donot", csvKeys, ref missingCount, logs, force);
        SetKey(item.FindPropertyRelative("keywordsKey"), $"{p}.keywords", csvKeys, ref missingCount, logs, force);
    }

    private void BindTip(SerializedProperty item, string id, HashSet<string> csvKeys, ref int missingCount, List<string> logs, bool force)
    {
        if (string.IsNullOrWhiteSpace(id)) return;
        string p = $"tip.{id}";
        SetKey(item.FindPropertyRelative("titleKey"), $"{p}.title", csvKeys, ref missingCount, logs, force);
        SetKey(item.FindPropertyRelative("bodyKey"), $"{p}.body", csvKeys, ref missingCount, logs, force);
        SetKey(item.FindPropertyRelative("keywordsKey"), $"{p}.keywords", csvKeys, ref missingCount, logs, force);
    }

    private void SetKey(SerializedProperty prop, string key, HashSet<string> csvKeys, ref int missingCount, List<string> logs, bool force)
    {
        if (prop == null) return;

        if (force || overwriteExistingKeys || string.IsNullOrWhiteSpace(prop.stringValue))
            prop.stringValue = key;

        string activeKey = prop.stringValue;
        if (csvKeys != null && !string.IsNullOrWhiteSpace(activeKey) && !csvKeys.Contains(activeKey))
        {
            missingCount++;
            logs.Add($"Нет в CSV: {activeKey}");
        }
    }

    private static HashSet<string> ReadCsvKeys(string csv)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrEmpty(csv)) return set;

        using var reader = new StringReader(csv);
        string line;
        bool header = true;

        while ((line = reader.ReadLine()) != null)
        {
            if (header) { header = false; continue; }
            if (string.IsNullOrWhiteSpace(line)) continue;

            string key = FirstColumn(line).Trim();
            if (!string.IsNullOrEmpty(key) && !key.StartsWith("meta."))
                set.Add(key);
        }
        return set;
    }

    private static string FirstColumn(string line)
    {
        if (line.StartsWith("\""))
        {
            var sb = new StringBuilder();
            for (int i = 1; i < line.Length; i++)
            {
                if (line[i] == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; continue; }
                    break;
                }
                sb.Append(line[i]);
            }
            return sb.ToString();
        }

        int idx = line.IndexOf(',');
        return idx >= 0 ? line.Substring(0, idx) : line;
    }

    private static List<string> ExtractTipIds(HashSet<string> keys)
    {
        var list = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var rx = new Regex(@"^tip\.([^.]+)\.(title|body|keywords)$", RegexOptions.Compiled);

        foreach (var k in keys)
        {
            var m = rx.Match(k);
            if (m.Success && seen.Add(m.Groups[1].Value))
                list.Add(m.Groups[1].Value);
        }
        return list;
    }
}