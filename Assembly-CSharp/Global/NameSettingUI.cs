using Assets.Scripts.Common;
using Assets.Sources.Scripts.UI.Common;
using Memoria.Assets;
using Memoria.Data;
using Memoria.Prime;
using Memoria.ScreenReader;
using System;
using System.Collections;
using System.Diagnostics;
using System.Text.RegularExpressions;
using UnityEngine;

// ReSharper disable UnusedMember.Local
// ReSharper disable UnusedMember.Global
// ReSharper disable UnassignedField.Global
// ReSharper disable ConvertToAutoPropertyWhenPossible
// ReSharper disable RedundantExplicitArraySize

public sealed class NameSettingUI : UIScene
{
    public UI2DSprite Background;
    public UILabel CharacterProfile;
    public UILabel MaxCharacterLabel;
    public UISprite NameHeader;
    public UIInput NameInputField;
    public GameObject ResetButton;
    public GameObject ConfirmButton;
    public GameObject Warning;
    public GameObject ScreenFadeGameObject;
    private Boolean _isDefaultName;
    private Int32 _subNumber;
    private Int32 _currentCharId;
    private Int32 _currentSlotId;
    private String spokenName;
    private Boolean spokenEditing;
    private Boolean spokenWarning;
    private Boolean pendingReset;
    private Single retryNameAt;

    public static Boolean IsDefaultName(CharacterId subNo)
    {
        return (Int32)subNo < 12;
    }

    public CharacterId SubNo
    {
        get => (CharacterId)_subNumber;
        set => InitID((Int32)value);
    }

    public override void Show(SceneVoidDelegate afterFinished = null)
    {
        SceneDirector.FadeEventSetColor(FadeMode.Sub, Color.black);
        base.Show(afterFinished);
        SetData();
        NameInputField.isSelected = true;
        Warning.SetActive(false);
        spokenName = null;
        spokenWarning = false;
        pendingReset = false;
        retryNameAt = 0f;
        PersistenSingleton<UIManager>.Instance.SetMenuControlEnable(true);
        PersistenSingleton<HonoInputManager>.Instance.DisablePrimaryKey = true;
    }

    public override void Hide(SceneVoidDelegate afterFinished = null)
    {
        SceneVoidDelegate afterHideAction = () => PersistenSingleton<UIManager>.Instance.SetMenuControlEnable(PersistenSingleton<UIManager>.Instance.IsMenuControlEnable);
        if (afterFinished != null)
            afterHideAction += afterFinished;
        base.Hide(afterHideAction);
        PersistenSingleton<HonoInputManager>.Instance.DisablePrimaryKey = false;
    }

    public void OnLocalize()
    {
        if (!isActiveAndEnabled)
            return;
        MaxCharacterLabel.rawText = GetMaxCharacterString();
        CharacterProfile.rawText = FF9TextTool.CharacterProfile(_subNumber);
        spokenName = null;
    }

    private static String VisibleText(UILabel label)
    {
        if (label == null || !label.isActiveAndEnabled || label.CalculateFinalAlpha(Time.frameCount) <= 0f)
            return null;
        return label.Parser?.ParsedText?.Trim();
    }

    private void LateUpdate()
    {
        UIManager ui = PersistenSingleton<UIManager>.Instance;
        var reader = ScreenReaderManager.Instance;
        if (Loading || ui.State != UIManager.UIState.NameSetting || ui.NameSettingScene != this ||
            ui.QuitScene.isShowQuitUI || !reader.Enabled || !HonoInputManager.ApplicationIsActivated() ||
            !NameInputField.isActiveAndEnabled || Time.realtimeSinceStartup < retryNameAt)
            return;

        // Read the native edit buffer after validation, never the raw keystrokes.
        String value = NameInputField.value ?? String.Empty;
        Boolean editing = NameInputField.isSelected;
        Boolean warning = Warning.activeInHierarchy && value.Length == 0;
        if (spokenName == value && spokenEditing == editing && spokenWarning == warning && !pendingReset)
            return;
        UILabel field = NameInputField.label;
        if (field == null || !field.isActiveAndEnabled || field.CalculateFinalAlpha(Time.frameCount) <= 0f)
            return;

        Boolean opening = spokenName == null;
        String message = value.Length == 0 ? "Blank" : value;
        if (warning && !spokenWarning)
        {
            String error = VisibleText(Warning.GetComponent<UILabel>());
            if (String.IsNullOrEmpty(error))
                return;
            message = error;
        }
        else if (opening || editing != spokenEditing || pendingReset)
        {
            message = "Name. " + message + ". ";
            if (editing)
            {
                Boolean selected = value.Length > 0 && Math.Abs(NameInputField.selectionEnd - NameInputField.selectionStart) == value.Length;
                message += selected ? "Editing, all selected. " : "Editing. ";
                message += "Press Enter or controller Confirm to finish editing.";
            }
            else
            {
                message += value.Trim().Length == 0
                    ? "Press Cancel to edit."
                    : "Press Enter or controller Confirm to accept, or Cancel to edit.";
            }
            if (opening)
            {
                String limit = VisibleText(MaxCharacterLabel);
                String profile = VisibleText(CharacterProfile);
                message = (message + " " + limit + Environment.NewLine + profile).Trim();
            }
        }

        Boolean accepted = reader.TrySpeak(message, true);
        if ((opening && accepted) || (!accepted && retryNameAt == 0f))
            Log.Message($"[FF9Access] Name entry speech: editing={editing}; accepted={accepted}; backend={reader.BackendDiagnostic}");
        if (!accepted)
        {
            retryNameAt = Time.realtimeSinceStartup + 0.25f;
            return;
        }
        retryNameAt = 0f;
        spokenName = value;
        spokenEditing = editing;
        spokenWarning = warning;
        pendingReset = false;
    }

    public override Boolean OnKeyConfirm(GameObject go)
    {
        if (!base.OnKeyConfirm(go))
            return true;

        if (NameInputField.isSelected)
            NameInputField.RemoveFocus();
        else
            OnConfirmButtonClick();

        return true;
    }

    public override Boolean OnKeyMenu(GameObject go)
    {
        if (base.OnKeyMenu(go))
            OnResetButtonClick();

        return true;
    }

    public override Boolean OnKeyCancel(GameObject go)
    {
        if (base.OnKeyCancel(go))
            OnFocusTextFieldButtonClick();

        return true;
    }

    public void OnResetButtonClick()
    {
        FF9Sfx.FF9SFX_Play(103);
        NameInputField.value = FF9TextTool.CharacterDefaultName(SubNo);
        pendingReset = true;
    }

    public void OnConfirmButtonClick()
    {
        NameInputField.value = NameInputField.value.Trim();
        if (NameInputField.value == String.Empty)
        {
            FF9Sfx.FF9SFX_Play(102);
            Warning.SetActive(true);
        }
        else
        {
            FF9Sfx.FF9SFX_Play(103);
            SetCharacterName();
        }
    }

    public void OnFocusTextFieldButtonClick()
    {
        StartCoroutine(DelayFocusTextField());
    }

    [DebuggerHidden]
    private IEnumerator DelayFocusTextField()
    {
        yield return new WaitForSeconds(0.5f);
        if (!NameInputField.isSelected)
            NameInputField.isSelected = true;
    }

    private void InitID(Int32 id)
    {
        _isDefaultName = id < 12;
        if (_isDefaultName)
            _subNumber = id;
        else
            _subNumber = id - 12;
        _currentCharId = _subNumber;
        _currentSlotId = _subNumber;
    }

    private void SetData()
    {
        Background.sprite2D = AssetManager.Load<Sprite>("EmbeddedAsset/UI/Sprites/" + GetBackgroundSpritePath(), false);
        MaxCharacterLabel.rawText = GetMaxCharacterString();
        CharacterProfile.rawText = FF9TextTool.CharacterProfile(_subNumber);
        NameInputField.value = _isDefaultName ? FF9TextTool.CharacterDefaultName(SubNo) : FF9StateSystem.Common.FF9.GetPlayer(SubNo).Name;
    }

    private String GetMaxCharacterString()
    {
        String str = Localization.Get("MaxCharacters").Replace("8", "12");
        if (Application.platform == RuntimePlatform.WindowsPlayer)
            str += Localization.Get("MaxCharacters2");
        return str;
    }

    private String GetBackgroundSpritePath()
    {
        if (SubNo == CharacterId.Freya)
            return "name06";
        if (SubNo == CharacterId.Quina)
            return "name04";
        if (SubNo == CharacterId.Eiko)
            return "name05";
        return $"name{_subNumber:D2}";
    }

    public void SetCharacterName()
    {
        FF9StateSystem.Common.FF9.GetPlayer(SubNo).Name = NameInputField.value.Trim();
        Hide(() => PersistenSingleton<UIManager>.Instance.ChangeUIState(UIManager.UIState.FieldHUD));
    }

    private Char ValidateInput(String text, Int32 charIndex, Char addedChar)
    {
        if (Char.IsLetter(addedChar) || (addedChar == ' ' && charIndex > 0))
            return addedChar;
        // Might want to add a couple of allowed characters (Myanmar? things like that, that are not recognised with IsLetter...)
        UnicodeBIDI.CharacterClass unicodeClass = UnicodeBIDI.GetBIDIClass(addedChar);
        if (unicodeClass == UnicodeBIDI.CharacterClass.Arabic_Letter || unicodeClass == UnicodeBIDI.CharacterClass.Arabic_Number)
            return addedChar;
        if (Regex.IsMatch(addedChar.ToString(), "[^\\u3041-\\u3096\\u30A0-\\u30FF\\u3400-\\u4DB5\\u4E00-\\u9FCB\\uF900-\\uFA6A\\u0021-\\u007E\\u00C0-\\u00FF\\uFF41-\\uFF5A]"))
            return '\0';
        return addedChar;
    }

    private void Awake()
    {
        FadingComponent = ScreenFadeGameObject.GetComponent<HonoFading>();
        NameInputField.characterLimit = 12;
        Warning.transform.AddX(-50f);
        Warning.GetComponent<UILabel>().width = 500;
    }

    private void Start()
    {
        NameInputField.onValidate = ValidateInput;
    }
}
