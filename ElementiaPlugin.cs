using BepInEx;
using HarmonyLib;

namespace Elementia;

[BepInAutoPlugin(id: "org.codeberg.jngocreates.elementia")]
[BepInDependency("org.silksong-modding.assethelper")]
[BepInDependency("org.silksong-modding.fsmutil")]
[BepInDependency("org.silksong-modding.i18n")]
public partial class ElementiaPlugin : BaseUnityPlugin
{
    private static Harmony _harmony = null!;
    
    private void Awake()
    {
        Log.Init(Logger);
        
        AssetManager.Initialize();
        
        _harmony = new Harmony("org.codeberg.jngocreates.elementia");

        Patches.Initialize();
        _harmony.PatchAll(typeof(Patches));
    }

    private void OnDestroy()
    {
        AssetManager.Deinitialize();
        
        Patches.Deinitialize();
        _harmony.UnpatchSelf();
    }
}
