using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HandbookListItemUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private Image iconImage;

    public void Setup(string title, Sprite icon, Action onClick)
    {
        if (titleText != null)
            titleText.text = title;

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.gameObject.SetActive(icon != null);
        }

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick?.Invoke());
        }
    }
}