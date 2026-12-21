using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
        ("Coral_29", "Zap Worm Lightning"),
        ("Coral_29", "Zap Hazard Parent/Zap Death Pool"),
        ("Coral_29", "Zap Hazard Parent/Zap Hazard Collider"),
        
        ("Peak_04", "Water"),
        ("Peak_04", "Crystal Drifter"),
        
        ("Dock_13", "HeatPlane"),
        ("Dock_13", "Lava Box"),
        ("Dock_13", "lava haze"),
        ("Dock_13", "lava_set"),
        ("localpoolprefabs_assets_areadocks", "Assets/Prefabs/Enemies/Projectiles/DF Bomb Rock.prefab"),
        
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
    ];

    private static Dictionary<string, ManagedAsset<GameObject>> _managedAssets = new();
    private static Dictionary<string, bool> _assetsLoaded = new();

    internal static bool IsLoaded => _assetsLoaded.Count > 0 &&  _assetsLoaded.All(pair => pair.Value);
    
    internal static void Initialize()
    {
        foreach ((string containerName, string assetPath) in _assetList)
        {
            if (containerName.Contains("_assets_"))
            {
                Log.Debug($"Loading asset \"{assetPath}\" from bundle \"{containerName}\"");
                var managedAsset = ManagedAsset<GameObject>.FromNonSceneAsset(assetPath, containerName);
                string assetName = assetPath.Split('/').Last().Replace(".prefab", string.Empty);
                _managedAssets[assetName] = managedAsset;
                _assetsLoaded[assetName] = false;
            }
            else
            {
                Log.Debug($"Loading asset \"{assetPath}\" from scene \"{containerName}\"");
                var managedAsset = ManagedAsset<GameObject>.FromSceneAsset(containerName, assetPath);
                string assetName = assetPath.Split('/').Last().Replace(".prefab", string.Empty);
                _managedAssets[assetName] = managedAsset;
                _assetsLoaded[assetName] = false;
            }
        }
    }

    internal static IEnumerator Load()
    {
        foreach (var (assetName, managedAsset) in _managedAssets)
        {
            managedAsset.Load();
            managedAsset.Handle.Completed += obj => OnLoadComplete(assetName, obj);
        }
        
        yield return new WaitUntil(() =>
        {
            foreach ((string assetName, var managedAsset) in _managedAssets)
            {
                if (!managedAsset.IsLoaded)
                {
                    return false;
                }
                if (managedAsset.Handle.OperationException != null)
                {
                    Log.Error($"Failed to load \"{assetName}\":\t{managedAsset.Handle.OperationException}");
                    return false;
                }
                Log.Debug($"Loaded asset \"{assetName}\"");
            }
            return true;
        });
    }

    private static void OnLoadComplete(string assetName, AsyncOperationHandle<GameObject> loadedObject)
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

    internal static Object Get(string assetName)
    {
        if (_managedAssets.TryGetValue(assetName, out var managedAsset))
        {
            var handle = managedAsset.Handle;
            if (handle.OperationException != null)
            {
                throw handle.OperationException;
            }
        
            return handle.Result;   
        }
        throw new NullReferenceException($"Asset \"{assetName}\" does not exist!");
    }

    internal static void Deinitialize()
    {
        foreach (var (_, managedAsset) in _managedAssets)
        {
            managedAsset.Unload();
        }
        _managedAssets.Clear();
    }
}