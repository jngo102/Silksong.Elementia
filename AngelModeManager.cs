using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Elementia;

internal enum AngelMode
{
    Ice,
    Magma,
    Muck,
    Plasmium,
    Void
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
        [AngelMode.Ice] = new ModeShaderParameters { HueShift = 0.1f },                          // Deep Blue
        [AngelMode.Magma] = new ModeShaderParameters { Brightness = 2, HueShift = 0.55f },       // Orange
        [AngelMode.Muck] = new ModeShaderParameters { Desaturation = 0.25f, HueShift = 0.72f },  // Yellow-Green
        [AngelMode.Plasmium] = new ModeShaderParameters { HueShift = 0.0f },                     // Teal
        [AngelMode.Void] = new ModeShaderParameters { Desaturation = 1.0f },                     // Purple
    };

    private static AngelMode _currentMode =  AngelMode.Plasmium;
    private static AngelMode _pendingMode = _currentMode;
    internal static AngelMode CurrentMode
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

    private static float _targetBrightness;
    private static float _targetDesaturation;
    private static float _targetContrast;
    private static float _targetHueShift;

    internal float CurrentBrightness { get; private set; }
    internal float CurrentContrast { get; private set; }
    internal float CurrentDesaturation { get; private set; }
    internal float CurrentHueShift { get; private set; }

    internal static Shader? ShaderWithKeywords;

    internal const float LerpDuration = 2;
    private static float _colorLerpDelta = 1;

    internal bool Lerping => _colorLerpDelta <= 1;
    
    private void Start()
    {
        ShaderWithKeywords = FindObjectsByType<Material>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID).FirstOrDefault(material => material.name.Contains("(using keywords)"))?.shader;
        ChangeMode(CurrentMode);
    }
    
    internal static void ChangeMode(AngelMode mode)
    {
        if (mode == CurrentMode) return;
        
        _colorLerpDelta = 0;
        CurrentMode = mode;
        BlueAngelArenaModifier.ChangeMode(mode);

        RemoveAvailableMode(mode);
    }

    private static List<AngelMode> _availableModes = Enum.GetValues(typeof(AngelMode)).Cast<AngelMode>().ToList();
    
    internal static void ChangeRandomMode()
    {
        var randomMode = _availableModes[Random.Range(0, _availableModes.Count)];
        ChangeMode(randomMode);
    }

    private static void RemoveAvailableMode(AngelMode mode)
    {
        if (!_availableModes.Contains(mode))
        {
            _availableModes =  Enum.GetValues(typeof(AngelMode)).Cast<AngelMode>().ToList();
        }
        _availableModes.Remove(mode);
    }

    private void Update()
    {
        if (!Lerping)
        {
            if (_currentMode != _pendingMode)
            {
                _currentMode = _pendingMode;
            }
            return;
        }
        
        _colorLerpDelta += (Time.deltaTime / LerpDuration) % 1.0f;
        CurrentBrightness = Mathf.Lerp(CurrentBrightness, _targetBrightness, _colorLerpDelta);
        CurrentContrast = Mathf.Lerp(CurrentContrast, _targetContrast, _colorLerpDelta);
        CurrentDesaturation = Mathf.Lerp(CurrentDesaturation, _targetDesaturation, _colorLerpDelta);
        CurrentHueShift = Mathf.Lerp(CurrentHueShift, _targetHueShift, _colorLerpDelta);
    }
}