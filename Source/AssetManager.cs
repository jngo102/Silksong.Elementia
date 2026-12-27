using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GlobalSettings;
using Silksong.AssetHelper.ManagedAssets;
using TeamCherry.SharedUtils;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using Object = UnityEngine.Object;

namespace Elementia;

internal static class AssetManager
{
    private static (string, string)[] _assetList = [
        ("Coral_29", "Audio Zap Atmos"),
        ("Coral_29", "coral_zap_mounds (1)/coral_yellow_gas_mounds (32)/pink-coral_set_0003_1 (3)"),
        ("Coral_29", "coral_zap_mounds (1)/coral_yellow_gas_mounds (33)/pink-coral_set_0003_1 (2)"),
        ("Coral_29", "coral_zap_mounds (1)/coral_yellow_gas_mounds (32)/pink-coral_set_0003_1 (4)"),
        ("Coral_29", "Boss Scene/Zap Clusters/Cluster 1/Mega Jelly Zap"),
        ("Coral_29", "Zap Grass Cluster (1)"),
        ("Coral_29", "coral_zap_mounds_shorter (2)/Zap Grass Cluster (22)/Grass L/Grass L"),
        ("Coral_29", "Zap Hazard Parent/Zap Death Pool"),
        ("Coral_29", "Zap Hazard Parent/Zap Hazard Collider"),
        
        ("Peak_04", "Water"),
        ("Peak_04", "Crystal Drifter"),
        
        ("Bone_East_08_boss_beastfly", "Boss Scene Beastfly/Beastfly States/Active/Bone Flyer Giant/Audio Loop LavaBubble"),
        ("Bone_East_08_boss_beastfly", "Boss Scene Beastfly/Beastfly States/Active/Bone Flyer Giant/Audio Loop LavaRumble"),
        ("Bone_East_08_boss_beastfly", "Boss Scene Beastfly/Beastfly States/Active/Bone Flyer Giant/Pt LavaAntic"),
        ("Bone_East_08_boss_beastfly", "Boss Scene Beastfly/Beastfly States/Active/Bone Flyer Giant/Pt LavaSplash"),
        ("Dock_13", "HeatPlane"),
        ("Dock_13", "Lava Box"),
        ("Dock_13", "lava haze"),
        ("Dock_13", "lava_set"),
        ("localpoolprefabs_assets_areadocks", "Assets/Prefabs/Enemies/Projectiles/DF Bomb Rock.prefab"),
        ("sfxstatic_assets_areabone", "Assets/Audio/SFX/Props/lavafall_hit_lava_04.wav"),
        ("sfxstatic_assets_shared", "Assets/Audio/SFX/Enemy/enemy_death_in_lava.wav"),
        
        ("localpoolprefabs_assets_areadust", "Assets/Prefabs/Hornet Enemies/Chef Maggot Blob.prefab"),
        ("Shadow_28", "Audio Swamp Water"),
        ("Shadow_28", "Group/Surface Water Region (3)"),
        ("Shadow_28", "Group/swamp_maggot_animated0000 (19)"),
        ("Shadow_28", "Group/swamp_water_set (8)"),
        
        ("localpoolprefabs_assets_lifeblood", "Assets/Prefabs/Hornet Enemies/Lifeblood Projectile.prefab"),
        
        ("Abyss_07", "Abyss Tendril Hero Damager"),
        ("Abyss_07", "Abyss Tendrils (3)"),
        ("Abyss_07", "Abyss Water Control"),
        ("Abyss_07", "abyss_black-water"),
        ("localpoolprefabs_assets_areaabyss", "Assets/Prefabs/Enemies/Abyss Attacks/Abyss Vomit Glob.prefab"),
        
        ("shaders_assets_all", "Assets/Shaders/Sprites-DefaultColorFlash.shader"),
        ("shaders_assets_all", "Assets/Shaders/Cherry-Sprites-HueShift.shader"),
    ];

    private static Dictionary<string, ManagedAsset<AudioClip>> _managedAudioClipAssets = new();
    private static Dictionary<string, ManagedAsset<GameObject>> _managedGameObjectAssets = new();
    private static Dictionary<string, ManagedAsset<Shader>> _managedShaderAssets = new();
    private static Dictionary<string, ManagedAsset<FsmTemplate>> _managedFsmTemplateAssets = new();

    private static Dictionary<string, Shader> _loadedShaders = new();
    
    private static Dictionary<string, bool> _assetsLoaded = new();

    internal static bool IsLoaded => _assetsLoaded.Count > 0 &&  _assetsLoaded.All(pair => pair.Value);
    
    internal static void Initialize()
    {
        foreach ((string containerName, string assetPath) in _assetList)
        {
            string assetName = GetAssetName(assetPath);
            if (containerName.Contains("assets"))
            {
                if (containerName.StartsWith("localpoolprefabs"))
                {
                    Log.Debug($"Loading GameObject \"{assetPath}\" from bundle \"{containerName}\"");
                    var managedAsset = ManagedAsset<GameObject>.FromNonSceneAsset(assetPath, containerName);
                    _managedGameObjectAssets[assetName] = managedAsset;
                }
                else if (containerName.StartsWith("shaders"))
                {
                    Log.Debug($"Loading Shader \"{assetPath}\" from bundle \"{containerName}\"");
                    var managedAsset = ManagedAsset<Shader>.FromNonSceneAsset(assetPath, containerName);
                    _managedShaderAssets[assetName] = managedAsset;
                }
                else if (containerName.StartsWith("fsmtemplates"))
                {
                    Log.Debug($"Loading FsmTemplate \"{assetPath}\" from bundle \"{containerName}\"");
                    var managedAsset = ManagedAsset<FsmTemplate>.FromNonSceneAsset(assetPath, containerName);
                    _managedFsmTemplateAssets[assetName] = managedAsset;
                }
                else if (containerName.StartsWith("sfxstatic"))
                {
                    Log.Debug($"Loading AudioClip \"{assetPath}\" from bundle \"{containerName}\"");
                    var managedAsset = ManagedAsset<AudioClip>.FromNonSceneAsset(assetPath, containerName);
                    _managedAudioClipAssets[assetName] = managedAsset;
                }
                _assetsLoaded[assetName] = false;
            }
            else
            {
                Log.Debug($"Loading GameObject \"{assetPath}\" from scene \"{containerName}\"");
                var managedAsset = ManagedAsset<GameObject>.FromSceneAsset(containerName, assetPath);
                _managedGameObjectAssets[assetName] = managedAsset;
                _assetsLoaded[assetName] = false;
            }
        }
    }

    private static string GetAssetName(string assetPath)
    {
        return assetPath.Split('/').Last().Split('.').First();
    }

    internal static IEnumerator Load()
    {
        GameManager.instance.StartCoroutine(LoadEmbeddedAssets());
        
        foreach (var (assetName, managedAsset) in _managedAudioClipAssets)
        {
            managedAsset.Load();
            managedAsset.Handle.Completed += _ =>  _assetsLoaded[assetName] = true;
        }
        foreach (var (assetName, managedAsset) in _managedGameObjectAssets)
        {
            managedAsset.Load();
            managedAsset.Handle.Completed += obj => OnGameObjectLoadComplete(assetName, obj);
        }
        foreach (var (assetName, managedAsset) in _managedShaderAssets)
        {
            managedAsset.Load();
            managedAsset.Handle.Completed += _ =>  _assetsLoaded[assetName] = true;
        }
        foreach (var (assetName, managedAsset) in _managedFsmTemplateAssets)
        {
            managedAsset.Load();
            managedAsset.Handle.Completed += _ =>  _assetsLoaded[assetName] = true;
        }
        
        yield return new WaitUntil(() =>
        {
            foreach ((string assetName, var managedAsset) in _managedAudioClipAssets)
            {
                if (!managedAsset.IsLoaded)
                {
                    return false;
                }
                if (managedAsset.Handle.OperationException != null)
                {
                    Log.Error($"Failed to load AudioClip \"{assetName}\":\t{managedAsset.Handle.OperationException}");
                    return false;
                }
                Log.Debug($"Loaded asset \"{assetName}\"");
            }
            foreach ((string assetName, var managedAsset) in _managedGameObjectAssets)
            {
                if (!managedAsset.IsLoaded)
                {
                    return false;
                }
                if (managedAsset.Handle.OperationException != null)
                {
                    Log.Error($"Failed to load GameObject \"{assetName}\":\t{managedAsset.Handle.OperationException}");
                    return false;
                }
                Log.Debug($"Loaded asset \"{assetName}\"");
            }
            foreach ((string assetName, var managedAsset) in _managedShaderAssets)
            {
                if (!managedAsset.IsLoaded)
                {
                    return false;
                }
                if (managedAsset.Handle.OperationException != null)
                {
                    Log.Error($"Failed to load Shader \"{assetName}\":\t{managedAsset.Handle.OperationException}");
                    return false;
                }
                Log.Debug($"Loaded asset \"{assetName}\"");
            }
            foreach ((string assetName, var managedAsset) in _managedFsmTemplateAssets)
            {
                if (!managedAsset.IsLoaded)
                {
                    return false;
                }
                if (managedAsset.Handle.OperationException != null)
                {
                    Log.Error($"Failed to load FsmTemplate \"{assetName}\":\t{managedAsset.Handle.OperationException}");
                    return false;
                }
                Log.Debug($"Loaded asset \"{assetName}\"");
            }

            return true;
        });
    }

    /// <summary>
    /// Load assets embedded in the mod assembly.
    /// </summary>
    private static IEnumerator LoadEmbeddedAssets()
    {
        var assembly = Assembly.GetExecutingAssembly();
        foreach (string resourceName in assembly.GetManifestResourceNames()) {
            if (Application.platform == RuntimePlatform.LinuxPlayer && !resourceName.Contains("lin") ||
                Application.platform == RuntimePlatform.OSXPlayer && !resourceName.Contains("osx") ||
                Application.platform == RuntimePlatform.WindowsPlayer && !resourceName.Contains("win"))
            {
                continue;
            }
            
            using Stream? stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null) continue;

            AssetBundleCreateRequest loadRequest = AssetBundle.LoadFromStreamAsync(stream);
            yield return loadRequest;

            AssetBundle bundle = loadRequest.assetBundle;
            foreach (var shader in bundle.LoadAllAssets<Shader>())
            {
                _loadedShaders.Add(GetAssetName(shader.name), shader);   
            }
        }
    }

    private static void OnGameObjectLoadComplete(string assetName, AsyncOperationHandle<GameObject> loadedObject)
    {
        Log.Debug("Loaded asset " + assetName);
        var gameObject = loadedObject.Result;
        switch (assetName)
        {
            case "Abyss Water Control":
                gameObject.GetComponentInChildren<AbyssWater>().overrideActive = new OverrideBool {
                    IsEnabled = true,
                    Value = true,
                };
                break;
            case "DF Bomb Rock":
            case "Lava Box":
                foreach (var damageEnemies in gameObject.GetComponentsInChildren<DamageEnemies>(true))
                {
                    damageEnemies.enabled = false;
                }
                break;
            case "lava_set":
                foreach (string childName in (string[]) [
                    "LavaBase (1)",
                    "LavaTop (1)",
                    "LavaBase (2)",
                ])
                {
                    Object.Destroy(gameObject.transform.Find(childName).gameObject);
                }
                break;
            case "Surface Water Region (3)":
                var maggotRegion =  gameObject.GetComponentInChildren<MaggotRegion>();
                maggotRegion.overrideActive = new OverrideBool {
                    IsEnabled = true,
                    Value = true,
                };
                maggotRegion.forceSwampColour = true;
                maggotRegion.surfaceWater.Color = Effects.MossEffectsTintDust;
                break;
        }
        
        _assetsLoaded[assetName] = true;
    }

    internal static T Get<T>(string assetName) where T : Object
    {
        if (typeof(T) == typeof(AudioClip)) 
        {
            if (_managedAudioClipAssets.TryGetValue(assetName, out var managedAsset))
            {
                var handle = managedAsset.Handle;
                if (handle.OperationException != null)
                {
                    throw handle.OperationException;
                }
        
                return handle.Result as T;   
            }            
        } 
        else if (typeof(T) == typeof(GameObject)) 
        {
            if (_managedGameObjectAssets.TryGetValue(assetName, out var managedAsset))
            {
                var handle = managedAsset.Handle;
                if (handle.OperationException != null)
                {
                    throw handle.OperationException;
                }
        
                return handle.Result as T;   
            }            
        } 
        else if (typeof(T) == typeof(Shader))
        {
            if (_managedShaderAssets.ContainsKey(assetName))
            {
                if (_managedShaderAssets.TryGetValue(assetName, out var managedAsset))
                {
                    var handle = managedAsset.Handle;
                    if (handle.OperationException != null)
                    {
                        throw handle.OperationException;
                    }

                    return handle.Result as T;
                }
            }
            else if (_loadedShaders.ContainsKey(assetName))
            {
                if (_loadedShaders.TryGetValue(assetName, out var loadedShader))
                {
                    return loadedShader as T;
                }
            }
        }
        else if (typeof(T) == typeof(FsmTemplate))
        {
            if (_managedFsmTemplateAssets.TryGetValue(assetName, out var managedAsset))
            {
                var handle = managedAsset.Handle;
                if (handle.OperationException != null)
                {
                    throw handle.OperationException;
                }
        
                return handle.Result as T;   
            }
        }
        throw new NullReferenceException($"Asset \"{assetName}\" does not exist!");
    }

    internal static void Deinitialize()
    {
        foreach (var (_, managedAsset) in _managedAudioClipAssets)
        {
            managedAsset.Unload();
        }
        foreach (var (_, managedAsset) in _managedGameObjectAssets)
        {
            managedAsset.Unload();
        }
        _managedGameObjectAssets.Clear();
        foreach (var (_, managedAsset) in _managedShaderAssets)
        {
            managedAsset.Unload();
        }
        _managedShaderAssets.Clear();
        foreach (var (_, managedAsset) in _managedFsmTemplateAssets)
        {
            managedAsset.Unload();
        }
        _managedFsmTemplateAssets.Clear();
    }
}