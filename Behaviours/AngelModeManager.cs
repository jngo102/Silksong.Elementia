using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Elementia;

internal enum AngelMode
{
    Electric,
    Ice,
    Magma,
    Muck,
    Plasmium,
    Void,
}

internal struct ModeShaderParameters
{
    internal float Brightness;
    internal float Contrast;
    internal float Desaturation;
    internal float HueShift;
}

internal class AngelModeManager : MonoBehaviour
{
    internal static Type[] ValidRendererTypes = [
        typeof(MeshRenderer),
        typeof(SpriteRenderer)
    ];
    
    internal static string[] SupportedShaderNames = [
        // "Sprites/Default",
        "Sprites/Default-ColorFlash",
        "Sprites/Screen",
    ];
    
    private static Dictionary<AngelMode, ModeShaderParameters> _modeColorMap = new() {
        [AngelMode.Electric] = new ModeShaderParameters { Brightness = 1.0f, Desaturation = 0.0f, Contrast = 1.0f, HueShift = 0.25f },   // Pink
        [AngelMode.Ice] = new ModeShaderParameters { Brightness = 1.0f, Desaturation = 0.0f, Contrast = 1.0f, HueShift = 0.1f },        // Deep Blue
        [AngelMode.Magma] = new ModeShaderParameters { Brightness = 1.0f, Desaturation = 0.0f, Contrast = 1.0f, HueShift = 0.55f },     // Orange
        [AngelMode.Muck] = new ModeShaderParameters { Brightness = 1.0f, Desaturation = 0.25f, Contrast = 1.0f, HueShift = 0.72f },     // Yellow-Green
        [AngelMode.Plasmium] = new ModeShaderParameters { Brightness = 1.0f, Desaturation = 0.0f, Contrast = 1.0f, HueShift = 0.0f },   // Teal
        [AngelMode.Void] = new ModeShaderParameters { Brightness = 1.0f, Desaturation = 1.0f, Contrast = 1.0f, HueShift = 0.0f },       // Gray
        
    };

    private AngelMode _currentMode =  AngelMode.Plasmium;
    private AngelMode _pendingMode;
    internal AngelMode CurrentMode
    {
        get => _currentMode;
        set
        {
            _pendingMode = value;
            if (_modeColorMap.TryGetValue(value, out var modeShaderParams))
            {
                _targetBrightness = modeShaderParams.Brightness;
                _targetContrast = modeShaderParams.Contrast;
                _targetDesaturation = modeShaderParams.Desaturation;
                _targetHueShift = modeShaderParams.HueShift;
            }
        }
    }

    private float _targetBrightness;
    private float _targetDesaturation;
    private float _targetContrast;
    private float _targetHueShift;

    internal float CurrentBrightness;
    internal float CurrentContrast;
    internal float CurrentDesaturation;
    internal float CurrentHueShift;

    internal event Action<AngelMode> ModeChange;
    internal event Action<ModeShaderParameters> ParamsChange;

    internal Shader? ShaderWithKeywords;

    internal const float LerpDuration = 2;
    private float _colorLerpDelta = 1;

    internal bool Lerping => _colorLerpDelta <= 1;

    private void Awake()
    {
        ChangeMode(CurrentMode);
    }

    private void Start()
    {
        ShaderWithKeywords = FindObjectsByType<Material>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID).FirstOrDefault(material => material.name.Contains("(using keywords)"))?.shader;
    }
    
    internal void ChangeMode(AngelMode mode)
    {
        _colorLerpDelta = 0;
        RemoveAvailableMode(mode);
        CurrentMode = mode;
        
        ModeChange?.Invoke(mode);
    }

    private List<AngelMode> _availableModes = Enum.GetValues(typeof(AngelMode)).Cast<AngelMode>().ToList();
    
    internal void ChangeRandomMode()
    {
        if (_availableModes.Count <= 0)
        {
            _availableModes = Enum.GetValues(typeof(AngelMode)).Cast<AngelMode>().Where(mode => mode != CurrentMode).ToList();
        }
        var randomMode = _availableModes[Random.Range(0, _availableModes.Count)];
        ChangeMode(randomMode);
    }

    private void RemoveAvailableMode(AngelMode mode)
    {
        _availableModes.Remove(mode);
    }

    private void Update()
    {
        if (!Lerping)
        {
            _currentMode = _pendingMode;
            return;
        }
        
        _colorLerpDelta += Time.deltaTime / LerpDuration;
        CurrentBrightness = Mathf.Lerp(CurrentBrightness, _targetBrightness, _colorLerpDelta);
        CurrentContrast = Mathf.Lerp(CurrentContrast, _targetContrast, _colorLerpDelta);
        CurrentDesaturation = Mathf.Lerp(CurrentDesaturation, _targetDesaturation, _colorLerpDelta);
        CurrentHueShift = Mathf.Lerp(CurrentHueShift, _targetHueShift, _colorLerpDelta);
        
        ParamsChange?.Invoke(new ModeShaderParameters {
            Brightness = CurrentBrightness,
            Contrast = CurrentContrast,
            Desaturation =  CurrentDesaturation,
            HueShift = CurrentHueShift,
        });
    }
}