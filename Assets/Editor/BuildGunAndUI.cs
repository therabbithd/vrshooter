using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using TMPro;

public static class BuildGunAndUI
{
    public static int Run()
    {
        UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        
        // Find Right Hand Anchor
        Transform rightHand = null;
        var transforms = GameObject.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        foreach (Transform t in transforms)
        {
            if (t.name == "RightHandAnchor")
            {
                rightHand = t;
                break;
            }
        }

        if (rightHand != null)
        {
            // Check if gun already exists
            Transform existingGun = rightHand.Find("BlasterGun");
            GameObject gunObj = existingGun != null ? existingGun.gameObject : new GameObject("BlasterGun");
            gunObj.transform.SetParent(rightHand, false);
            gunObj.transform.localPosition = new Vector3(0.05f, -0.05f, 0.1f);
            gunObj.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);

            // Add visual cylinder for gun body
            GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = "Visual";
            cylinder.transform.SetParent(gunObj.transform, false);
            cylinder.transform.localScale = new Vector3(0.08f, 0.2f, 0.08f);
            cylinder.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Object.DestroyImmediate(cylinder.GetComponent<Collider>());

            // Add Muzzle
            Transform muzzle = gunObj.transform.Find("Muzzle");
            GameObject muzzleObj = muzzle != null ? muzzle.gameObject : new GameObject("Muzzle");
            muzzleObj.transform.SetParent(gunObj.transform, false);
            muzzleObj.transform.localPosition = new Vector3(0f, 0f, 0.25f);

            // Add ShooterController
            ShooterController shooter = gunObj.GetComponent<ShooterController>();
            if (shooter == null) shooter = gunObj.AddComponent<ShooterController>();
            shooter.muzzle = muzzleObj.transform;
            
            // Create projectile primitive prefab or simple object
            GameObject projPrefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projPrefab.name = "EnergyBolt";
            projPrefab.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
            projPrefab.AddComponent<Rigidbody>().useGravity = false;
            projPrefab.AddComponent<Projectile>();
            
            // Save as prefab asset or assign directly
            shooter.projectilePrefab = projPrefab;
            
            // Add XRBaseControllerInteractor for haptics (modern XR ITK 3.0+)
            var interactor = rightHand.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor>();
            if (interactor == null)
            {
                interactor = rightHand.gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor>();
            }
        }

        // Create UI Canvas for Score
        GameObject canvasObj = GameObject.Find("ScoreCanvas");
        if (canvasObj == null)
        {
            canvasObj = new GameObject("ScoreCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasObj.transform.position = new Vector3(0f, 2.5f, 4f);
            canvasObj.transform.localScale = new Vector3(0.005f, 0.005f, 0.005f);
            canvasObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            GameObject textObj = new GameObject("ScoreText");
            textObj.transform.SetParent(canvasObj.transform, false);
            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = "Puntos: 0";
            tmp.fontSize = 48;
            tmp.alignment = TextAlignmentOptions.Center;
            RectTransform rt = textObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(400, 100);

            ScoreManager sm = canvasObj.AddComponent<ScoreManager>();
            sm.scoreText = tmp;
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        return 1;
    }
}
