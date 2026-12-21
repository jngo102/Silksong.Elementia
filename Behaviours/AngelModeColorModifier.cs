using System.Collections;
using System.Linq;
using UnityEngine;

namespace Elementia;

internal class AngelModeColorModifier : MonoBehaviour
{
    private Renderer? _renderer;
    private SpriteRenderer? _spriteRenderer;
    
    private const string CanContrastKeyword = "CAN_CONTRAST";
    private const string CanDesaturateKeyword = "CAN_DESATURATE";
    private const string CanHueShiftKeyword =  "CAN_HUESHIFT";
    private readonly int _canContrastID = Shader.PropertyToID("_CanContrast");
    private readonly int _brightnessID = Shader.PropertyToID("_Brightness");
    private readonly int _contrastID = Shader.PropertyToID("_Contrast");
    private readonly int _canDesaturateID = Shader.PropertyToID("_CanDesaturate");
    private readonly int _desaturationID = Shader.PropertyToID("_Desaturation");
    private readonly int _canHueShiftID = Shader.PropertyToID("_CanHueShift");
    private readonly int _hueShiftID = Shader.PropertyToID("_HueShift");

    private AngelModeManager _angelModeManager;
    
    private MaterialPropertyBlock? _materialPropertyBlock;

    private bool _isTintedSpriteRenderer;

    private IEnumerator Start()
    {
        yield return new WaitUntil(() =>
        {
            _renderer = GetComponent<Renderer>();
            _angelModeManager = FindFirstObjectByType<AngelModeManager>();
            return _angelModeManager && _renderer;
        });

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

        // if (_renderer is SpriteRenderer spriteRenderer)
        // {
        //     var normalizedColor = new Color(spriteRenderer.color.r, spriteRenderer.color.g, spriteRenderer.color.b, 1.0f);
        //     if (normalizedColor != Color.white && normalizedColor != Color.black)
        //     {
        //         _isTintedSpriteRenderer = true;
        //         _spriteRenderer = spriteRenderer;
        //         Log.Info("COLORED SPRITE RENDERER: " + name + "\t\t" + new Color(spriteRenderer.color.r, spriteRenderer.color.g, spriteRenderer.color.b, 1.0f));
        //         yield break;   
        //     }
        // }

        _renderer!.material.shader = AssetManager.Get<Shader>("Sprites-DefaultColorFlash");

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
        _materialPropertyBlock.SetFloat(_canContrastID, 1);
        _materialPropertyBlock.SetFloat(_canDesaturateID, 1);
        _materialPropertyBlock.SetFloat(_canHueShiftID, 1);
        _renderer.SetPropertyBlock(_materialPropertyBlock);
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

        if (_isTintedSpriteRenderer && _spriteRenderer)
        {
            _spriteRenderer.color = new Color(color.r, color.g, color.b, _spriteRenderer.color.a);
        } 
        else
        {
            if (_materialPropertyBlock == null) return;
            
            _renderer.GetPropertyBlock(_materialPropertyBlock);
            _materialPropertyBlock.SetFloat(_brightnessID, brightness);
            _materialPropertyBlock.SetFloat(_contrastID, contrast);
            _materialPropertyBlock.SetFloat(_desaturationID, desaturation);
            _materialPropertyBlock.SetFloat(_hueShiftID, hueShift);
            _renderer.SetPropertyBlock(_materialPropertyBlock);
        }
    }
}