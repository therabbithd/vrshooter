using UnityEngine;
using UnityEditor;

public class SceneSetup : EditorWindow
{
    [MenuItem("Tools/Setup Shooter Scene")]
    public static void SetupScene()
    {
        // 1. OVRCameraRig
        GameObject cameraRig = new GameObject("OVRCameraRig");
        cameraRig.transform.position = new Vector3(0, 0, 0);
        
        // 2. Arma (Gun_Locker importado)
        GameObject gunPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Police_Props/Prefabs/Gun_Locker.prefab");
        if (gunPrefab != null)
        {
            GameObject gun = Instantiate(gunPrefab, cameraRig.transform);
            gun.name = "PlayerWeapon";
            gun.transform.localPosition = new Vector3(0.2f, -0.2f, 0.4f);
            gun.transform.localRotation = Quaternion.Euler(0, 90, 0);
            
            ShooterController sc = gun.AddComponent<ShooterController>();
            sc.muzzle = gun.transform.Find("MuzzlePoint") ?? gun.transform;
        }

        // 3. Galería de Tiro
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.localScale = new Vector3(20, 1, 20);
        
        GameObject wallLeft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wallLeft.name = "WallLeft";
        wallLeft.transform.position = new Vector3(-5, 2, 5);
        wallLeft.transform.localScale = new Vector3(1, 4, 10);
        
        GameObject wallRight = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wallRight.name = "WallRight";
        wallRight.transform.position = new Vector3(5, 2, 5);
        wallRight.transform.localScale = new Vector3(1, 4, 10);

        // 4. Monstruos
        GameObject monsterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/monster_scavenger/prefab/monster_scavenger_Skin_Gray.prefab");
        
        if (monsterPrefab != null)
        {
            for(int i = 0; i < 4; i++)
            {
                GameObject m = Instantiate(monsterPrefab, new Vector3(-3 + (i * 2), 0, 8), Quaternion.identity);
                m.name = "Monster_" + i;
                m.AddComponent<TargetHealth>();
                if (i % 2 != 0) m.AddComponent<MonsterMovement>();
            }
        }

        Debug.Log("Escena completa montada: Cámara, Arma, Galería y Monstruos.");
    }
}
