using System;
using Photon.Pun;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace SpUtilities;

[SpUIPage("Main", Order = -10, Title = "Main", Description = "Created by Spanky (0m3rta_.)")]
public class MainPage : MonoBehaviour, IUIComponent
{
    private const float RefreshInterval = 1f;
    private const float ModRefreshInterval = 0.5f;

    private readonly PressDetector _nextPress = new();
    private readonly PressDetector _prevPress = new();
    private readonly PressDetector _selectPress = new();

    private ExpandController _expand;
    private Text _name;
    private Text _time;
    private Text _day;
    private Text _modName;
    private Text _modStatus;
    private string _modNameCache;
    private string _modStatusCache;
    private int _modIndex;
    private float _timer;
    private float _modTimer;

    public void Initialize(GameObject uiObject, ExpandController expand)
    {
        _expand = expand;

        _name = FindField("Name");
        _time = FindField("Time");
        _day = FindField("Day");
        _modName = FindModField(PageParts.ModNameName);
        _modStatus = FindModField(PageParts.ToggleName);

        if (_name == null || _time == null || _day == null)
            Logging.Warning("Main page is missing its Name, Time or Day text.");

        if (_modName == null || _modStatus == null)
            Logging.Warning("Main page has no ModName or Toggle text, so the mod list stays empty.");

        Refresh();
        RefreshMods();
    }

    public void OnEnable()
    {
        Refresh();
        RefreshMods();
    }

    public void Update()
    {
        HandleModInput();

        _timer += Time.deltaTime;
        if (_timer >= RefreshInterval)
        {
            _timer = 0f;
            Refresh();
        }

        _modTimer += Time.deltaTime;
        if (_modTimer >= ModRefreshInterval)
        {
            _modTimer = 0f;
            RefreshMods();
        }
    }

    private void HandleModInput()
    {
        if (_modName == null) return;

        if (_expand == null || !_expand.IsOpen)
        {
            _nextPress.Release();
            _prevPress.Release();
            _selectPress.Release();
            return;
        }

        if (_nextPress.Pressed(ControllerInput.GripHeld(XRNode.LeftHand)))
            MoveMod(1);

        if (_prevPress.Pressed(ControllerInput.GripHeld(XRNode.RightHand)))
            MoveMod(-1);

        if (_selectPress.Pressed(ControllerInput.TriggerHeld(XRNode.RightHand)))
            SelectMod();
    }

    private void MoveMod(int delta)
    {
        int count = ModRegistry.All.Count;
        if (count == 0) return;

        _modIndex = ((_modIndex + delta) % count + count) % count;
        RefreshMods();
    }

    private void SelectMod()
    {
        int count = ModRegistry.All.Count;
        if (count == 0) return;

        if (_modIndex >= count) _modIndex = 0;

        ModRegistry.Toggle(ModRegistry.All[_modIndex]);
        RefreshMods();
    }

    private void RefreshMods()
    {
        int count = ModRegistry.All.Count;
        if (count == 0)
        {
            ApplyMod(_modName, "No mods", ref _modNameCache);
            ApplyMod(_modStatus, string.Empty, ref _modStatusCache);
            return;
        }

        if (_modIndex >= count) _modIndex = 0;

        ModDefinition mod = ModRegistry.All[_modIndex];
        ApplyMod(_modName, mod.Name, ref _modNameCache);
        ApplyMod(_modStatus, PageBuilder.StatusLabel(mod.Enabled), ref _modStatusCache);
    }

    private static void ApplyMod(Text target, string value, ref string cache)
    {
        if (target == null || string.Equals(cache, value, StringComparison.Ordinal)) return;

        cache = value;
        target.text = value;
    }

    private void Refresh()
    {
        DateTime now = DateTime.Now;

        SetText(_name, PlayerName());
        SetText(_time, now.ToString("h:mm tt"));
        SetText(_day, DayText(now));
    }

    private Text FindField(string fieldName) =>
        NameUtils.FindChildRecursive(transform, fieldName)?.GetComponent<Text>();

    private Text FindModField(string fieldName)
    {
        Transform found = NameUtils.FindChildRecursive(transform, fieldName);
        return found != null ? found.GetComponentInChildren<Text>(true) : null;
    }

    private static void SetText(Text field, string value)
    {
        if (field != null && !string.Equals(field.text, value, StringComparison.Ordinal))
            field.text = value;
    }

    private static string PlayerName()
    {
        string nickName = PhotonNetwork.LocalPlayer?.NickName;
        return string.IsNullOrEmpty(nickName) ? Environment.UserName : nickName;
    }

    private static string DayText(DateTime date)
    {
        int day = date.Day;
        string suffix;
        int tens = day % 100;

        if (tens == 11 || tens == 12 || tens == 13)
        {
            suffix = "th";
        }
        else
        {
            switch (day % 10)
            {
                case 1:
                    suffix = "st";
                    break;
                case 2:
                    suffix = "nd";
                    break;
                case 3:
                    suffix = "rd";
                    break;
                default:
                    suffix = "th";
                    break;
            }
        }

        return $"{date:dddd, MMMM} {day}{suffix}, {date:yyyy}";
    }
}
