using System.Collections;
using System.Collections.Generic;
using System.Text;
using OrganismSim.Core;
using OrganismSim.Diagnoses;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

public class HandbookUIController : MonoBehaviour
{
    [Header("Database")]
    [SerializeField] private HandbookDatabase database;

    [Header("Tabs")]
    [SerializeField] private Button symptomsTabButton;
    [SerializeField] private Button diagnosesTabButton;
    [SerializeField] private Button tipsTabButton;

    [Header("Search")]
    [SerializeField] private TMP_InputField searchInputField;
    [SerializeField] private Button clearSearchButton;

    [Header("List")]
    [SerializeField] private Transform listContainer;
    [SerializeField] private HandbookListItemUI listItemPrefab;

    [Header("Details Panel")]
    [SerializeField] private TextMeshProUGUI detailTitleText;
    [SerializeField] private GameObject symptomTopRow;
    [SerializeField] private Image detailIconImage;
    [SerializeField] private TextMeshProUGUI symptomSideText;
    [SerializeField] private Image urgencyBadgeImage;
    [SerializeField] private TextMeshProUGUI detailBodyText;

    [Header("Urgency Colors")]
    [SerializeField] private Color lowUrgencyColor = new(0.25f, 0.65f, 0.45f);
    [SerializeField] private Color mediumUrgencyColor = new(0.85f, 0.70f, 0.20f);
    [SerializeField] private Color highUrgencyColor = new(0.90f, 0.45f, 0.15f);
    [SerializeField] private Color criticalUrgencyColor = new(0.80f, 0.20f, 0.20f);

    [Header("Tab Bookmarks")]
    [SerializeField] private Sprite activeBookmarkSprite;
    [SerializeField] private Sprite inactiveBookmarkSprite;

    private HandbookTab _currentTab = HandbookTab.Symptoms;
    private string _searchQuery = string.Empty;

    private readonly Dictionary<string, string> _localizedCache = new();
    private readonly Dictionary<SymptomType, string> _symptomTitleCache = new();
    private readonly Dictionary<DiagnosisType, string> _diagnosisTitleCache = new();

    private Coroutine _activeRoutine;
    private int _refreshVersion;

    private void Awake()
    {
        if (symptomsTabButton != null)
            symptomsTabButton.onClick.AddListener(() => SwitchTab(HandbookTab.Symptoms));

        if (diagnosesTabButton != null)
            diagnosesTabButton.onClick.AddListener(() => SwitchTab(HandbookTab.Diagnoses));

        if (tipsTabButton != null)
            tipsTabButton.onClick.AddListener(() => SwitchTab(HandbookTab.ActionsAndTips));

        if (searchInputField != null)
            searchInputField.onValueChanged.AddListener(OnSearchChanged);

        if (clearSearchButton != null)
            clearSearchButton.onClick.AddListener(ClearSearch);
    }

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        StartRebuildAndRefresh(selectFirst: true);
        UpdateTabVisuals();
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        if (_activeRoutine != null)
        {
            StopCoroutine(_activeRoutine);
            _activeRoutine = null;
        }
    }

    private void OnLocaleChanged(Locale _)
    {
        StartRebuildAndRefresh(selectFirst: true);
    }

    private void StartRebuildAndRefresh(bool selectFirst)
    {
        if (!isActiveAndEnabled) return;

        if (_activeRoutine != null)
            StopCoroutine(_activeRoutine);

        int version = ++_refreshVersion;
        _activeRoutine = StartCoroutine(RebuildCacheAndRefreshRoutine(selectFirst, version));
    }

    private void StartRefreshList(bool selectFirst)
    {
        if (!isActiveAndEnabled) return;

        if (_activeRoutine != null)
            StopCoroutine(_activeRoutine);

        int version = ++_refreshVersion;
        _activeRoutine = StartCoroutine(RefreshListRoutine(selectFirst, version));
    }

    private IEnumerator RebuildCacheAndRefreshRoutine(bool selectFirst, int version)
    {
        _localizedCache.Clear();
        _symptomTitleCache.Clear();
        _diagnosisTitleCache.Clear();

        if (database == null)
        {
            _activeRoutine = null;
            yield break;
        }

        var initOp = LocalizationSettings.InitializationOperation;
        if (!initOp.IsDone)
            yield return initOp;

        if (version != _refreshVersion || !isActiveAndEnabled) yield break;

        foreach (var entry in database.Symptoms)
        {
            string nameKey = string.IsNullOrWhiteSpace(entry.nameKey)
                ? $"symptom.{entry.symptom}.name"
                : entry.nameKey;

            string title = string.Empty;
            yield return GetStringRoutine(nameKey, val => title = val);
            if (version != _refreshVersion || !isActiveAndEnabled) yield break;

            if (string.IsNullOrEmpty(title))
                title = entry.symptom.ToString();

            _symptomTitleCache[entry.symptom] = title;
        }

        foreach (var entry in database.Diagnoses)
        {
            string nameKey = string.IsNullOrWhiteSpace(entry.nameKey)
                ? $"diagnosis.{entry.diagnosis}.name"
                : entry.nameKey;

            string title = string.Empty;
            yield return GetStringRoutine(nameKey, val => title = val);
            if (version != _refreshVersion || !isActiveAndEnabled) yield break;

            if (string.IsNullOrEmpty(title))
                title = entry.diagnosis.ToString();

            _diagnosisTitleCache[entry.diagnosis] = title;
        }

        if (version != _refreshVersion || !isActiveAndEnabled) yield break;
        yield return RefreshListRoutine(selectFirst, version);
        _activeRoutine = null;
    }

    private IEnumerator GetStringRoutine(string key, System.Action<string> onResult)
    {
        if (string.IsNullOrWhiteSpace(key) || database == null)
        {
            onResult?.Invoke(string.Empty);
            yield break;
        }

        if (_localizedCache.TryGetValue(key, out var cached))
        {
            onResult?.Invoke(cached);
            yield break;
        }

        var localizedString = new LocalizedString(database.TableCollectionName, key);
        AsyncOperationHandle<string> handle = localizedString.GetLocalizedStringAsync();

        if (!handle.IsDone)
            yield return handle;

        string result = handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null
            ? handle.Result
            : string.Empty;

        _localizedCache[key] = result;
        onResult?.Invoke(result);
    }

    public void SwitchTab(HandbookTab tab)
    {
        _currentTab = tab;
        StartRefreshList(selectFirst: true);
        UpdateTabVisuals();
    }

    private void OnSearchChanged(string value)
    {
        _searchQuery = value != null ? value.Trim().ToLowerInvariant() : string.Empty;
        StartRefreshList(selectFirst: true);
    }

    public void ClearSearch()
    {
        if (searchInputField != null)
            searchInputField.text = string.Empty;
        else
            OnSearchChanged(string.Empty);
    }

    public void RefreshList(bool selectFirst)
    {
        StartRefreshList(selectFirst);
    }

    private IEnumerator RefreshListRoutine(bool selectFirst, int version)
    {
        if (database == null || listContainer == null || listItemPrefab == null)
            yield break;

        for (int i = listContainer.childCount - 1; i >= 0; i--)
            Destroy(listContainer.GetChild(i).gameObject);

        bool selectedAny = false;

        if (_currentTab == HandbookTab.Symptoms)
        {
            foreach (var entry in database.Symptoms)
            {
                if (version != _refreshVersion || !isActiveAndEnabled) yield break;

                string title = GetSymptomTitle(entry.symptom);
                string desc = string.Empty;
                string keywords = string.Empty;

                yield return GetStringRoutine(entry.descriptionKey, val => desc = val);
                yield return GetStringRoutine(entry.keywordsKey, val => keywords = val);
                if (version != _refreshVersion || !isActiveAndEnabled) yield break;

                if (!MatchesSearch(title, desc, keywords)) continue;

                var currentEntry = entry;
                var item = Instantiate(listItemPrefab, listContainer);
                item.Setup(title, entry.icon, () =>
                {
                    if (_activeRoutine != null) StopCoroutine(_activeRoutine);
                    _activeRoutine = StartCoroutine(ShowSymptomDetailsRoutine(currentEntry, _refreshVersion));
                });

                if (selectFirst && !selectedAny)
                {
                    yield return ShowSymptomDetailsRoutine(currentEntry, version);
                    selectedAny = true;
                }
            }
        }
        else if (_currentTab == HandbookTab.Diagnoses)
        {
            foreach (var entry in database.Diagnoses)
            {
                if (version != _refreshVersion || !isActiveAndEnabled) yield break;

                string title = GetDiagnosisTitle(entry.diagnosis);
                string summary = string.Empty;
                string keywords = string.Empty;

                yield return GetStringRoutine(entry.summaryKey, val => summary = val);
                yield return GetStringRoutine(entry.keywordsKey, val => keywords = val);
                if (version != _refreshVersion || !isActiveAndEnabled) yield break;

                if (!MatchesSearch(title, summary, keywords)) continue;

                var currentEntry = entry;
                var item = Instantiate(listItemPrefab, listContainer);
                item.Setup(title, entry.icon, () =>
                {
                    if (_activeRoutine != null) StopCoroutine(_activeRoutine);
                    _activeRoutine = StartCoroutine(ShowDiagnosisDetailsRoutine(currentEntry, _refreshVersion));
                });

                if (selectFirst && !selectedAny)
                {
                    yield return ShowDiagnosisDetailsRoutine(currentEntry, version);
                    selectedAny = true;
                }
            }
        }
        else
        {
            foreach (var entry in database.ActionsAndTips)
            {
                if (version != _refreshVersion || !isActiveAndEnabled) yield break;

                string title = string.Empty;
                yield return GetStringRoutine(entry.titleKey, val => title = val);
                if (string.IsNullOrEmpty(title)) title = entry.id;

                string body = string.Empty;
                string keywords = string.Empty;

                yield return GetStringRoutine(entry.bodyKey, val => body = val);
                yield return GetStringRoutine(entry.keywordsKey, val => keywords = val);
                if (version != _refreshVersion || !isActiveAndEnabled) yield break;

                if (!MatchesSearch(title, body, keywords)) continue;

                var currentEntry = entry;
                var item = Instantiate(listItemPrefab, listContainer);
                item.Setup(title, entry.icon, () =>
                {
                    if (_activeRoutine != null) StopCoroutine(_activeRoutine);
                    _activeRoutine = StartCoroutine(ShowTipDetailsRoutine(currentEntry, _refreshVersion));
                });

                if (selectFirst && !selectedAny)
                {
                    yield return ShowTipDetailsRoutine(currentEntry, version);
                    selectedAny = true;
                }
            }
        }

        if (version != _refreshVersion || !isActiveAndEnabled) yield break;

        if (!selectedAny && selectFirst)
        {
            yield return ShowEmptyDetailsRoutine(version);
        }

        _activeRoutine = null;
    }

    private bool MatchesSearch(params string[] fields)
    {
        if (string.IsNullOrEmpty(_searchQuery)) return true;

        foreach (var field in fields)
        {
            if (!string.IsNullOrEmpty(field) &&
                field.ToLowerInvariant().Contains(_searchQuery))
            {
                return true;
            }
        }

        return false;
    }

    private IEnumerator ShowSymptomDetailsRoutine(SymptomHandbookEntry entry, int version)
    {
        string title = GetSymptomTitle(entry.symptom);
        string description = string.Empty;
        string whenDangerous = string.Empty;
        string firstAidSteps = string.Empty;

        string lblPossibleDiagnoses = string.Empty;
        string lblWhenDangerous = string.Empty;
        string lblHowToHelp = string.Empty;

        yield return GetStringRoutine(entry.descriptionKey, val => description = val);
        yield return GetStringRoutine(entry.whenDangerousKey, val => whenDangerous = val);
        yield return GetStringRoutine(entry.firstAidStepsKey, val => firstAidSteps = val);

        yield return GetStringRoutine("ui.handbook.possible_diagnoses", val => lblPossibleDiagnoses = val);
        yield return GetStringRoutine("ui.handbook.when_dangerous", val => lblWhenDangerous = val);
        yield return GetStringRoutine("ui.handbook.how_to_help", val => lblHowToHelp = val);

        if (version != _refreshVersion || !isActiveAndEnabled) yield break;

        SetHeader(title, entry.urgency, showUrgency: true);

        if (symptomTopRow != null)
            symptomTopRow.SetActive(true);

        if (detailIconImage != null)
        {
            detailIconImage.sprite = entry.icon;
            detailIconImage.gameObject.SetActive(entry.icon != null);
        }

        var sideSb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(description))
            sideSb.AppendLine(description).AppendLine();

        if (symptomSideText != null)
            symptomSideText.text = sideSb.ToString().TrimEnd();

        var bottomSb = new StringBuilder();

        if (entry.possibleDiagnoses != null && entry.possibleDiagnoses.Count > 0)
        {
            bottomSb.AppendLine($"<b>{lblPossibleDiagnoses}</b>");
            foreach (var diag in entry.possibleDiagnoses)
                bottomSb.AppendLine($"• {GetDiagnosisTitle(diag)}");
            bottomSb.AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(whenDangerous))
        {
            bottomSb.AppendLine($"<b>{lblWhenDangerous}</b>");
            bottomSb.AppendLine(whenDangerous).AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(firstAidSteps))
        {
            bottomSb.AppendLine($"<b>{lblHowToHelp}</b>");
            bottomSb.AppendLine(firstAidSteps);
        }

        if (detailBodyText != null)
            detailBodyText.text = bottomSb.ToString().TrimEnd();
    }

    private IEnumerator ShowDiagnosisDetailsRoutine(DiagnosisHandbookEntry entry, int version)
    {
        string title = GetDiagnosisTitle(entry.diagnosis);
        string summary = string.Empty;
        string steps = string.Empty;
        string doNotDo = string.Empty;

        string lblCommonSymptoms = string.Empty;
        string lblActionSteps = string.Empty;
        string lblDoNotDo = string.Empty;

        yield return GetStringRoutine(entry.summaryKey, val => summary = val);
        yield return GetStringRoutine(entry.stepsKey, val => steps = val);
        yield return GetStringRoutine(entry.doNotDoKey, val => doNotDo = val);

        yield return GetStringRoutine("ui.handbook.common_symptoms", val => lblCommonSymptoms = val);
        yield return GetStringRoutine("ui.handbook.action_steps", val => lblActionSteps = val);
        yield return GetStringRoutine("ui.handbook.do_not_do", val => lblDoNotDo = val);

        if (version != _refreshVersion || !isActiveAndEnabled) yield break;

        SetHeader(title, entry.urgency, showUrgency: true);

        if (symptomTopRow != null)
            symptomTopRow.SetActive(false);

        if (symptomSideText != null)
            symptomSideText.text = string.Empty;

        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(summary))
            sb.AppendLine(summary).AppendLine();

        if (entry.commonSymptoms != null && entry.commonSymptoms.Count > 0)
        {
            sb.AppendLine($"<b>{lblCommonSymptoms}</b>");
            foreach (var sym in entry.commonSymptoms)
                sb.AppendLine($"• {GetSymptomTitle(sym)}");
            sb.AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(steps))
        {
            sb.AppendLine($"<b>{lblActionSteps}</b>");
            sb.AppendLine(steps).AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(doNotDo))
        {
            sb.AppendLine($"<b>{lblDoNotDo}</b>");
            sb.AppendLine(doNotDo);
        }

        if (detailBodyText != null)
            detailBodyText.text = sb.ToString().TrimEnd();
    }

    private IEnumerator ShowTipDetailsRoutine(GeneralHandbookEntry entry, int version)
    {
        string title = string.Empty;
        yield return GetStringRoutine(entry.titleKey, val => title = val);
        if (string.IsNullOrEmpty(title)) title = entry.id;

        string body = string.Empty;
        yield return GetStringRoutine(entry.bodyKey, val => body = val);

        if (version != _refreshVersion || !isActiveAndEnabled) yield break;

        SetHeader(title, UrgencyLevel.Low, showUrgency: false);

        if (symptomTopRow != null)
            symptomTopRow.SetActive(false);

        if (symptomSideText != null)
            symptomSideText.text = string.Empty;

        if (detailBodyText != null)
            detailBodyText.text = body;
    }

    private IEnumerator ShowEmptyDetailsRoutine(int version)
    {
        string noResultsTitle = string.Empty;
        string noResultsBody = string.Empty;

        yield return GetStringRoutine("ui.handbook.no_results_title", val => noResultsTitle = val);
        yield return GetStringRoutine("ui.handbook.no_results_body", val => noResultsBody = val);

        if (version != _refreshVersion || !isActiveAndEnabled) yield break;

        if (detailTitleText != null) detailTitleText.text = noResultsTitle;
        if (symptomTopRow != null) symptomTopRow.SetActive(false);
        if (urgencyBadgeImage != null) urgencyBadgeImage.gameObject.SetActive(false);
        if (detailBodyText != null) detailBodyText.text = noResultsBody;
    }

    private void SetHeader(string title, UrgencyLevel urgency, bool showUrgency)
    {
        if (detailTitleText != null)
            detailTitleText.text = title;

        if (urgencyBadgeImage != null)
        {
            urgencyBadgeImage.gameObject.SetActive(showUrgency);
            if (showUrgency)
            {
                urgencyBadgeImage.color = urgency switch
                {
                    UrgencyLevel.Low => lowUrgencyColor,
                    UrgencyLevel.Medium => mediumUrgencyColor,
                    UrgencyLevel.High => highUrgencyColor,
                    UrgencyLevel.Critical => criticalUrgencyColor,
                    _ => mediumUrgencyColor
                };
            }
        }
    }

    private string GetSymptomTitle(SymptomType symptom) =>
        _symptomTitleCache.TryGetValue(symptom, out var title) ? title : symptom.ToString();

    private string GetDiagnosisTitle(DiagnosisType diagnosis) =>
        _diagnosisTitleCache.TryGetValue(diagnosis, out var title) ? title : diagnosis.ToString();

    private void UpdateTabVisuals()
    {
        ApplyTabState(symptomsTabButton, _currentTab == HandbookTab.Symptoms);
        ApplyTabState(diagnosesTabButton, _currentTab == HandbookTab.Diagnoses);
        ApplyTabState(tipsTabButton, _currentTab == HandbookTab.ActionsAndTips);
    }

    private void ApplyTabState(Button tabButton, bool isActive)
    {
        if (tabButton == null) return;

        var img = tabButton.targetGraphic as Image ?? tabButton.GetComponent<Image>();
        if (img != null)
        {
            if (isActive && activeBookmarkSprite != null)
                img.sprite = activeBookmarkSprite;
            else if (!isActive && inactiveBookmarkSprite != null)
                img.sprite = inactiveBookmarkSprite;
        }
    }
}