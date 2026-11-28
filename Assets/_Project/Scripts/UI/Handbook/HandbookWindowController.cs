using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class HandbookWindowController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private CanvasGroup panelCanvasGroup;
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;

    [Header("Animation & Input")]
    [SerializeField] private float fadeDuration = 0.15f;
    [SerializeField] private Key toggleKey = Key.J;

    private Coroutine _animRoutine;
    private bool _isOpen;

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        if (openButton != null)
            openButton.onClick.AddListener(ToggleHandbook);

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseHandbook);

        SetImmediateState(false);
    }

    private void OnDestroy()
    {
        if (openButton != null)
            openButton.onClick.RemoveListener(ToggleHandbook);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(CloseHandbook);
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb[toggleKey].wasPressedThisFrame)
        {
            ToggleHandbook();
        }
        else if (_isOpen && kb.escapeKey.wasPressedThisFrame)
        {
            CloseHandbook();
        }
    }

    public void ToggleHandbook()
    {
        if (_isOpen) CloseHandbook();
        else OpenHandbook();
    }

    public void OpenHandbook()
    {
        if (_isOpen) return;
        _isOpen = true;

        if (panelRoot != null) panelRoot.SetActive(true);

        ApplyGameplayState(isOpen: true);
        StartFade(targetAlpha: 1f, hideOnComplete: false);
    }

    public void CloseHandbook()
    {
        if (!_isOpen) return;
        _isOpen = false;

        ApplyGameplayState(isOpen: false);
        StartFade(targetAlpha: 0f, hideOnComplete: true);
    }

    private void ApplyGameplayState(bool isOpen)
    {
        Cursor.visible = isOpen;
        Cursor.lockState = isOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    private void StartFade(float targetAlpha, bool hideOnComplete)
    {
        if (panelCanvasGroup == null)
        {
            if (hideOnComplete && panelRoot != null)
                panelRoot.SetActive(false);
            return;
        }

        if (_animRoutine != null)
            StopCoroutine(_animRoutine);

        _animRoutine = StartCoroutine(FadeRoutine(targetAlpha, hideOnComplete));
    }

    private IEnumerator FadeRoutine(float targetAlpha, bool hideOnComplete)
    {
        panelCanvasGroup.interactable = false;
        panelCanvasGroup.blocksRaycasts = false;

        float startAlpha = panelCanvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = fadeDuration > 0f ? Mathf.Clamp01(elapsed / fadeDuration) : 1f;
            panelCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            yield return null;
        }

        panelCanvasGroup.alpha = targetAlpha;

        bool visible = targetAlpha > 0.5f;
        panelCanvasGroup.interactable = visible;
        panelCanvasGroup.blocksRaycasts = visible;

        if (hideOnComplete && panelRoot != null)
        {
            panelRoot.SetActive(false);
        }

        _animRoutine = null;
    }

    private void SetImmediateState(bool open)
    {
        _isOpen = open;
        if (panelRoot != null)
            panelRoot.SetActive(open);

        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = open ? 1f : 0f;
            panelCanvasGroup.interactable = open;
            panelCanvasGroup.blocksRaycasts = open;
        }
    }
}