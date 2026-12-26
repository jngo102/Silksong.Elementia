using System.Collections;
using System.Diagnostics.CodeAnalysis;
using BepInEx;
using HarmonyLib;
using Silksong.AssetHelper;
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
    private static Harmony _harmony = null!;
    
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
        
        _harmony = new Harmony(Id);

        Patches.Initialize();
        _harmony.PatchAll(typeof(Patches));
    }

    private IEnumerator Start()
    {
        yield return new WaitUntil(() => GameManager.instance);

        StartCoroutine(AssetManager.Load());
    }

    private void OnDestroy()
    {
        AssetManager.Deinitialize();
        
        Patches.Deinitialize();
        _harmony.UnpatchSelf();
    }
}
