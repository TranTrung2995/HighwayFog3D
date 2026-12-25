using UnityEngine;

namespace HighwayFog3D
{
    [CreateAssetMenu(menuName = "HighwayFog3D/Model Asset Library", fileName = "ModelAssetLibrary")]
    public class ModelAssetLibrary : ScriptableObject
    {
        [Header("Vehicles (upgrade stages)")]
        public GameObject vehiclePickup;
        public GameObject vehiclePickupArmored;
        public GameObject vehicleTruck;
        public GameObject vehicleTruckArmored;

        [Header("Player")]
        public GameObject playerCharacter;

        [Header("Zombies")]
        public GameObject[] zombies;

        [Header("Loot Chests")]
        public GameObject chestNormal;
        public GameObject chestSpecial;

        private static ModelAssetLibrary cached;

        public static ModelAssetLibrary Load()
        {
            if (cached == null)
            {
                cached = Resources.Load<ModelAssetLibrary>("ModelAssetLibrary");
            }
            return cached;
        }

        public GameObject GetVehicleForLevel(int level)
        {
            if (level >= 4 && vehicleTruckArmored != null) return vehicleTruckArmored;
            if (level == 3 && vehicleTruck != null) return vehicleTruck;
            if (level == 2 && vehiclePickupArmored != null) return vehiclePickupArmored;
            return vehiclePickup;
        }

        public GameObject GetRandomZombie()
        {
            if (zombies == null || zombies.Length == 0) return null;
            return zombies[Random.Range(0, zombies.Length)];
        }
    }
}
