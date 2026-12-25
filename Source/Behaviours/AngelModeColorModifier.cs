using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Elementia;

/// <summary>
/// Recolors this object's visuals based on the <see cref="AngelModeManager">AngelModeManager's</see> current <see cref="AngelMode" />.
/// </summary>
internal class AngelModeColorModifier : MonoBehaviour
{
    internal bool isTintedSprite;
    internal Shader? shader;
    
    private Renderer? _renderer;

    private ParticleSystem _particleSystem;
    
    private const string CanContrastKeyword = "CAN_CONTRAST";
    private const string CanDesaturateKeyword = "CAN_DESATURATE";
    private const string CanHueShiftKeyword =  "CAN_HUESHIFT";
    private static readonly int CanContrastID = Shader.PropertyToID("_CanContrast");
    private static readonly int BrightnessID = Shader.PropertyToID("_Brightness");
    private static readonly int ContrastID = Shader.PropertyToID("_Contrast");
    private static readonly int CanDesaturateID = Shader.PropertyToID("_CanDesaturate");
    private static readonly int DesaturationID = Shader.PropertyToID("_Desaturation");
    private static readonly int CanHueShiftID = Shader.PropertyToID("_CanHueShift");
    private static readonly int HueShiftID = Shader.PropertyToID("_HueShift");

    private AngelModeManager _angelModeManager;
    
    private MaterialPropertyBlock? _materialPropertyBlock;

    private void Awake()
    {
        GameManager.instance.StartCoroutine(Init());
    }

    private IEnumerator Init()
    {
        yield return new WaitUntil(() =>
        {
            _renderer = GetComponent<Renderer>();
            _angelModeManager = FindFirstObjectByType<AngelModeManager>();
            return _angelModeManager && _renderer;
        });
        
        _renderer = GetComponent<Renderer>();
        _angelModeManager = FindFirstObjectByType<AngelModeManager>();

        if (!AngelModeManager.ValidRendererTypes.Contains(_renderer!.GetType()))
        {
            Log.Info("Renderer " + _renderer.name + " is not a valid renderer.");
            yield break;
        }

        if (!AngelModeManager.SupportedShaderNames.Contains(_renderer.material.shader.name))
        {
            Log.Info("Shader  " + _renderer.material.shader.name + " is not a supported shader.");
            yield break;
        }

        _angelModeManager.ParamsChange += OnParamsChange;

        if (isTintedSprite)
        {
            UpdateCurrentColor();
            yield break;
        }
        
        if (_renderer is ParticleSystemRenderer)
        {
            if (TryGetComponent(out ParticleSystem particleSystem))
            {
                _particleSystem = particleSystem;
            }
            UpdateCurrentColor();
            yield break;
        }

        _renderer!.material.shader = shader != null ? shader : AssetManager.Get<Shader>("Sprites-Default-HueShift");
        
        if (TryGetComponent(out tk2dSprite tk2DSprite))
        {
            tk2DSprite.EnableKeyword(CanContrastKeyword);
            tk2DSprite.EnableKeyword(CanDesaturateKeyword);
            tk2DSprite.EnableKeyword(CanHueShiftKeyword);
        }
        else
        {
            var rendMat = _renderer.material;
            rendMat.EnableKeyword(CanContrastKeyword);
            rendMat.EnableKeyword(CanDesaturateKeyword);
            rendMat.EnableKeyword(CanHueShiftKeyword);
        }
        
        _materialPropertyBlock = new MaterialPropertyBlock();
        _renderer.GetPropertyBlock(_materialPropertyBlock);
        _materialPropertyBlock.SetFloat(CanContrastID, 1);
        _materialPropertyBlock.SetFloat(CanDesaturateID, 1);
        _materialPropertyBlock.SetFloat(CanHueShiftID, 1);
        _renderer.SetPropertyBlock(_materialPropertyBlock);

        UpdateCurrentColor();
    }

    private void OnParamsChange(ModeShaderParameters modeShaderParams)
    {
        UpdateColor(modeShaderParams.Brightness, modeShaderParams.Contrast, modeShaderParams.Desaturation, modeShaderParams.HueShift, modeShaderParams.Color);
    }

    private void OnEnable()
    {
        UpdateCurrentColor();
    }

    private void UpdateCurrentColor()
    {
        if (!_angelModeManager) return;
        
        UpdateColor(_angelModeManager.CurrentBrightness, _angelModeManager.CurrentContrast, _angelModeManager.CurrentDesaturation, _angelModeManager.CurrentHueShift, _angelModeManager.CurrentColor);
    }

    private void UpdateColor(float brightness, float contrast, float desaturation, float hueShift, Color color)
    {
        if (!_renderer) return;

        if (isTintedSprite && _renderer is SpriteRenderer spriteRenderer)
        {
            spriteRenderer.color = new Color(color.r, color.g, color.b, spriteRenderer.color.a);
        }
        else if (_particleSystem)
        {
            var main = _particleSystem.main;
            main.startColor = color;
            var colorOverLifetime = _particleSystem.colorOverLifetime;
            colorOverLifetime.color = color;
        }
        else
        {
            if (_materialPropertyBlock == null) return;
            
            _renderer.GetPropertyBlock(_materialPropertyBlock);
            _materialPropertyBlock.SetFloat(BrightnessID, brightness);
            _materialPropertyBlock.SetFloat(ContrastID, contrast);
            _materialPropertyBlock.SetFloat(DesaturationID, desaturation);
            _materialPropertyBlock.SetFloat(HueShiftID, hueShift);
            _renderer.SetPropertyBlock(_materialPropertyBlock);
        }
    }
}