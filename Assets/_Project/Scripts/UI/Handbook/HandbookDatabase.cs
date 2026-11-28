using System;
using System.Collections.Generic;
using OrganismSim.Core;
using OrganismSim.Diagnoses;
using UnityEngine;

public enum HandbookTab
{
    Symptoms,
    Diagnoses,
    ActionsAndTips
}

public enum UrgencyLevel
{
    Low,
    Medium,
    High,
    Critical
}

[Serializable]
public class SymptomHandbookEntry
{
    public SymptomType symptom;
    public Sprite icon;
    public UrgencyLevel urgency = UrgencyLevel.Medium;

    [Header("Localization Keys (Handbook_Table)")]
    public string nameKey;
    public string descriptionKey;
    public string whenDangerousKey;
    public string firstAidStepsKey;
    public string keywordsKey;

    [Header("Related Diagnoses")]
    public List<DiagnosisType> possibleDiagnoses = new();
}

[Serializable]
public class DiagnosisHandbookEntry
{
    public DiagnosisType diagnosis;
    public Sprite icon;
    public UrgencyLevel urgency = UrgencyLevel.High;

    [Header("Localization Keys (Handbook_Table)")]
    public string nameKey;
    public string summaryKey;
    public string stepsKey;
    public string doNotDoKey;
    public string keywordsKey;

    [Header("Key Symptoms")]
    public List<SymptomType> commonSymptoms = new();
}

[Serializable]
public class GeneralHandbookEntry
{
    public string id;
    public Sprite icon;

    [Header("Localization Keys (Handbook_Table)")]
    public string titleKey;
    public string bodyKey;
    public string keywordsKey;
}

[CreateAssetMenu(fileName = "HandbookDatabase", menuName = "First Aid/Handbook Database")]
public class HandbookDatabase : ScriptableObject
{
    [SerializeField] private string tableCollectionName = "Handbook_Table";
    [SerializeField] private List<SymptomHandbookEntry> symptoms = new();
    [SerializeField] private List<DiagnosisHandbookEntry> diagnoses = new();
    [SerializeField] private List<GeneralHandbookEntry> actionsAndTips = new();

    public string TableCollectionName => tableCollectionName;
    public IReadOnlyList<SymptomHandbookEntry> Symptoms => symptoms;
    public IReadOnlyList<DiagnosisHandbookEntry> Diagnoses => diagnoses;
    public IReadOnlyList<GeneralHandbookEntry> ActionsAndTips => actionsAndTips;

    public SymptomHandbookEntry GetSymptom(SymptomType type) =>
        symptoms.Find(s => s.symptom == type);

    public DiagnosisHandbookEntry GetDiagnosis(DiagnosisType type) =>
        diagnoses.Find(d => d.diagnosis == type);
}