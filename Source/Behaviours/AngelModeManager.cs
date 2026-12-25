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
    internal Color Color;
    internal float Brightness;
    internal float Contrast;
    internal float Desaturation;
    internal float HueShift;
}

internal class AngelModeManager : MonoBehaviour
{
    internal static Type[] ValidRendererTypes = [
        typeof(MeshRenderer),
        typeof(ParticleSystemRenderer),
        typeof(SpriteRenderer),
    ];
    
    internal static string[] SupportedShaderNames = [
        "Custom/LavaBase",
        // "Mobile/Particles/Additive",
        "Sprites/Cherry-Default",
        "Sprites/Default",
        "Sprites/Default-ColorFlash",
        "Sprites/Lit",
        "Sprites/Screen",
    ];
    
    private static Dictionary<AngelMode, ModeShaderParameters> _modeColorMap = new() {
        [AngelMode.Electric] = new ModeShaderParameters { Color = new Color(0.969f, 0.314f, 0.678f), Brightness = 1.0f, Desaturation = 0.0f, Contrast = 1.0f, HueShift = 0.25f },   // Pink
        [AngelMode.Ice] = new ModeShaderParameters { Color = new Color(0.0f, 0.0f, 1.0f), Brightness = 1.0f, Desaturation = 0.0f, Contrast = 1.0f, HueShift = 0.1f },               // Deep Blue
        [AngelMode.Magma] = new ModeShaderParameters { Color = new Color(0.699f, 0.335f, 0.057f), Brightness = 1.0f, Desaturation = 0.0f, Contrast = 1.0f, HueShift = 0.55f },      // Orange
        [AngelMode.Muck] = new ModeShaderParameters { Color = new Color(0.631f, 0.722f, 0.514f),Brightness = 1.0f, Desaturation = 0.25f, Contrast = 1.0f, HueShift = 0.72f },       // Yellow-Green
        [AngelMode.Plasmium] = new ModeShaderParameters { Color = new Color(0.192f, 0.929f, 0.929f), Brightness = 1.0f, Desaturation = 0.0f, Contrast = 1.0f, HueShift = 0.0f },    // Teal
        [AngelMode.Void] = new ModeShaderParameters { Color = new Color(0.5f, 0.5f, 0.5f), Brightness = 1.0f, Desaturation = 1.0f, Contrast = 1.0f, HueShift = 0.0f },              // Gray
        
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

    private Color _targetColor;
    private float _targetBrightness;
    private float _targetDesaturation;
    private float _targetContrast;
    private float _targetHueShift;

    internal Color CurrentColor;
    internal float CurrentBrightness;
    internal float CurrentContrast;
    internal float CurrentDesaturation;
    internal float CurrentHueShift;

    internal event Action<AngelMode> ModeChange;
    internal event Action<ModeShaderParameters> ParamsChange;

    internal const float LerpDuration = 2;
    private float _colorLerpDelta = 1;

    internal bool Lerping => _colorLerpDelta <= 1;

    private void Awake()
    {
        ChangeMode(CurrentMode);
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
        CurrentColor = Color.Lerp(CurrentColor, _targetColor, _colorLerpDelta);
        CurrentBrightness = Mathf.Lerp(CurrentBrightness, _targetBrightness, _colorLerpDelta);
        CurrentContrast = Mathf.Lerp(CurrentContrast, _targetContrast, _colorLerpDelta);
        CurrentDesaturation = Mathf.Lerp(CurrentDesaturation, _targetDesaturation, _colorLerpDelta);
        CurrentHueShift = Mathf.Lerp(CurrentHueShift, _targetHueShift, _colorLerpDelta);
        
        ParamsChange?.Invoke(new ModeShaderParameters {
            Color = CurrentColor,
            Brightness = CurrentBrightness,
            Contrast = CurrentContrast,
            Desaturation =  CurrentDesaturation,
            HueShift = CurrentHueShift,
        });
    }
}