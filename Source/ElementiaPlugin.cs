using System.Collections;
using System.Diagnostics.CodeAnalysis;
using BepInEx;
using Silksong.AssetHelper;
using Silksong.AssetHelper.Core;
using Silksong.DataManager;
using Silksong.I18N;
using UnityEngine;

namespace Elementia;

[BepInAutoPlugin(id: "org.codeberg.jngocreates.elementia")]
[BepInDependency(AssetHelperPlugin.Id)]
[BepInDependency(DataManagerPlugin.Id)]
[BepInDependency(I18NPlugin.Id)]
[BepInDependency("org.silksong-modding.fsmutil")]
public partial class ElementiaPlugin : BaseUnityPlugin, ISaveDataMod<SaveData>
{
    internal static ElementiaPlugin Instance { get; private set; }
    
    private SaveData _saveData = new();

    [AllowNull]
    public SaveData SaveData
    {
        get => _saveData;
        set => _saveData = value ?? new SaveData();
    }
    
    private void Awake()
    {
        Instance = this;
        
        Log.Init(Logger);
        
        AssetManager.Initialize();
        PatchManager.Initialize();
    }

    private IEnumerator Start()
    {
        yield return new WaitUntil(() => AddressablesData.IsAddressablesLoaded && GameManager.instance);
        
        yield return AssetManager.Load();
    }

    private void OnDestroy()
    {
        AssetManager.Deinitialize();
        PatchManager.Deinitialize();
    }
}
