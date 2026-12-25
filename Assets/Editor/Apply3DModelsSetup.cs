#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HighwayFog3D.Editor
{
    [InitializeOnLoad]
    public static class Apply3DModelsSetup
    {
        private const string ResourcesDir = "Assets/Resources";
        private const string LibraryPath = "Assets/Resources/ModelAssetLibrary.asset";
        private const string AtlasPath = "Assets/Models/Vehicles/Blends/Zombie_Atlas.png";
        private const string SharedMatPath = "Assets/Resources/ZombiePack_URP.mat";

        static Apply3DModelsSetup()
        {
            // Auto-wire on editor reload if ModelAssetLibrary has not been created yet
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(LibraryPath))
                {
                    ApplyModelsInternal(showDialog: false);
                }
            };
        }

        [MenuItem("HighwayFog3D/Apply 3D Models (Vehicles, Zombies, Chests)")]
        public static void ApplyModelsMenu()
        {
            ApplyModelsInternal(showDialog: true);
        }

        private static void ApplyModelsInternal(bool showDialog)
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory(ResourcesDir);

            Material urpMat = AssetDatabase.LoadAssetAtPath<Material>(SharedMatPath);
            if (urpMat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                urpMat = new Material(shader);
                urpMat.SetFloat("_Smoothness", 0.25f);
                urpMat.SetFloat("_Metallic", 0.1f);
                Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
                if (atlas != null)
                {
                    urpMat.SetTexture("_BaseMap", atlas);
                    urpMat.mainTexture = atlas;
                }
                AssetDatabase.CreateAsset(urpMat, SharedMatPath);
            }

            ModelAssetLibrary lib = AssetDatabase.LoadAssetAtPath<ModelAssetLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<ModelAssetLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }

            lib.vehiclePickup = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Vehicles/FBX/Vehicle_Pickup.fbx");
            lib.vehiclePickupArmored = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Vehicles/FBX/Vehicle_Pickup_Armored.fbx");
            lib.vehicleTruck = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Vehicles/FBX/Vehicle_Truck.fbx");
            lib.vehicleTruckArmored = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Vehicles/FBX/Vehicle_Truck_Armored.fbx");

            lib.playerCharacter = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Characters/FBX/Characters_Matt.fbx");

            lib.zombies = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Characters/FBX/Zombie_Basic.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Characters/FBX/Zombie_Chubby.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Characters/FBX/Zombie_Arm.fbx"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Characters/FBX/Zombie_Ribcage.fbx")
            };

            lib.chestNormal = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Environment/FBX/Chest.fbx");
            lib.chestSpecial = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Environment/FBX/Chest_Special.fbx");

            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("HighwayFog3D: Auto-created Assets/Resources/ModelAssetLibrary.asset! Press Play to see 3D models.");
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Đã gắn Model 3D!",
                    "Đã tạo Assets/Resources/ModelAssetLibrary.asset kết nối toàn bộ xe (Pickup → Armored → Truck), Zombie, Nhân vật và Rương 3D.\n\nNhấn Play để chơi ngay!",
                    "OK");
            }
        }
    }
}
#endif
