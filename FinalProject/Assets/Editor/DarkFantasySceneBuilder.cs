using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Automated Unity 6 URP scene builder for the Dark Fantasy Courtyard project.
/// Creates/updates PBR materials, builds a complete playable courtyard layout with interactables,
/// configures UI, Player, and Post-Processing, and saves Scene_Night.unity and Scene_Dusk.unity.
/// </summary>
public static class DarkFantasySceneBuilder
{
    private const string MaterialsFolder = "Assets/Materials";
    private const string ModelsFolder = "Assets/Models";
    private const string SettingsFolder = "Assets/Settings";
    private const string ScenesFolder = "Assets/Scenes";

    private const string VolumeProfilePath = SettingsFolder + "/DarkFantasyVolumeProfile.asset";
    private const string NightScenePath = ScenesFolder + "/Scene_Night.unity";
    private const string DuskScenePath = ScenesFolder + "/Scene_Dusk.unity";

    private const string MatStoneName = "Mat_Stone_Dark";
    private const string MatWoodName = "Mat_Wood_Dark";
    private const string MatMetalName = "Mat_Metal_Iron";
    private const string MatCrystalName = "Mat_Emission_Crystal";
    private const string MatFlameName = "Mat_Emission_Flame";

    private const string ControlsHintCopy =
        "WASD: Gerak | Mouse: Kamera | E: Interaksi | ESC: Bebas Kursor";

    private const string LoreTitleCopy = "PRASASTI PEDANG PENJAGA";

    private const string LoreBodyCopy =
        "\"Di bawah langit kelabu Halaman Abu, Pedang Penjaga ditancapkan sebagai sumpah terakhir " +
        "Ordo Senja. Enam anglo suci dinyalakan untuk menahan kabut purba yang merayap dari luar gerbang.\n\n" +
        "Barang siapa melangkah menuju Altar Kristal, nyalakan api di sepanjang jalan—sebab cahaya kecil " +
        "adalah satu-satunya batas antara ingatan dan kegelapan abadi.\"";

    [MenuItem("Tools/Build Dark Fantasy Scenes")]
    public static void BuildDarkFantasyScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        EnsureFolder(MaterialsFolder);
        EnsureFolder(SettingsFolder);
        EnsureFolder(ScenesFolder);

        // 1. Create / update canonical URP Lit materials and remap FBX models to use them cleanly.
        Dictionary<string, Material> materials = CreateOrUpdateMaterials();
        RemapAllModelMaterials(materials);

        // 2. Create / update saved Post-Processing VolumeProfile asset.
        VolumeProfile volumeProfile = CreateOrUpdateVolumeProfile();

        // 3. Create a fresh empty scene with clean Hierarchy groups.
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject environmentRoot = new GameObject("Environment");
        GameObject propsRoot = new GameObject("Props");
        GameObject lightingRoot = new GameObject("Lighting");
        GameObject uiRoot = new GameObject("UI");

        // 4. Build UI Canvas (Controls hint, Crosshair, Interaction prompt, LorePanel).
        TMP_Text interactionPromptText;
        GameObject lorePanel;
        TMP_Text loreBodyText;
        BuildUI(uiRoot.transform, out interactionPromptText, out lorePanel, out loreBodyText);

        // 5. Build Environment (40x40 ground, 24x24 perimeter walls with gate gap, 8 ruined pillars).
        BuildEnvironment(environmentRoot.transform, materials);

        // 6. Build Props & Interactables (Gate, Altar, 6 Braziers, Sword Lore, Old Chest).
        BuildProps(propsRoot.transform, materials, lorePanel, loreBodyText);

        // 7. Build Player + Main Camera with URP Post-Processing enabled.
        Camera mainCamera = BuildPlayer(interactionPromptText);

        // 8. Build Lighting (Directional Light + Global Volume).
        Light directionalLight = BuildLighting(lightingRoot.transform, volumeProfile);

        // 9. Apply Night Lighting preset and save Scene_Night.unity.
        ApplyNightLighting(directionalLight, mainCamera);
        EditorSceneManager.MarkSceneDirty(scene);
        bool nightSaved = EditorSceneManager.SaveScene(scene, NightScenePath);

        // 10. Apply Dusk Lighting preset and save Scene_Dusk.unity.
        ApplyDuskLighting(directionalLight, mainCamera);
        EditorSceneManager.MarkSceneDirty(scene);
        bool duskSaved = EditorSceneManager.SaveScene(scene, DuskScenePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (nightSaved && duskSaved)
        {
            Debug.Log(
                "[DarkFantasySceneBuilder] Successfully built and saved both scenes:\n" +
                $"  • Night Scene: {NightScenePath}\n" +
                $"  • Dusk Scene:  {DuskScenePath}\n" +
                $"  • Volume Profile: {VolumeProfilePath}\n" +
                "  • Materials updated in Assets/Materials/ and wired to all FBX models.\n" +
                "  • PlayerController, BrazierInteractable (x6), GateInteractable, and LoreInteractable wired via SerializedObject."
            );
        }
        else
        {
            Debug.LogError(
                $"[DarkFantasySceneBuilder] Failed to save one or more scenes (Night={nightSaved}, Dusk={duskSaved})."
            );
        }
    }

    #region 1. Materials & FBX Remapping

    private static Dictionary<string, Material> CreateOrUpdateMaterials()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            Debug.LogError("[DarkFantasySceneBuilder] Could not find shader 'Universal Render Pipeline/Lit'.");
            urpLit = Shader.Find("Standard");
        }

        var result = new Dictionary<string, Material>(StringComparer.Ordinal)
        {
            [MatStoneName] = ConfigureStandardMaterial(
                MatStoneName, urpLit,
                baseColor: new Color(0.18f, 0.19f, 0.21f, 1f),
                metallic: 0.0f,
                smoothness: 0.25f),

            [MatWoodName] = ConfigureStandardMaterial(
                MatWoodName, urpLit,
                baseColor: new Color(0.22f, 0.13f, 0.08f, 1f),
                metallic: 0.0f,
                smoothness: 0.35f),

            [MatMetalName] = ConfigureStandardMaterial(
                MatMetalName, urpLit,
                baseColor: new Color(0.24f, 0.26f, 0.30f, 1f),
                metallic: 0.9f,
                smoothness: 0.7f),

            [MatCrystalName] = ConfigureEmissiveMaterial(
                MatCrystalName, urpLit,
                baseColor: new Color(0.32f, 0.24f, 0.72f, 1f),
                emissionBaseColor: new Color(0.38f, 0.52f, 1.0f, 1f),
                emissionIntensity: 3.0f,
                metallic: 0.1f,
                smoothness: 0.85f),

            [MatFlameName] = ConfigureEmissiveMaterial(
                MatFlameName, urpLit,
                baseColor: new Color(0.95f, 0.42f, 0.10f, 1f),
                emissionBaseColor: new Color(1.0f, 0.42f, 0.08f, 1f),
                emissionIntensity: 3.5f,
                metallic: 0.0f,
                smoothness: 0.3f)
        };

        // Also update any previously extracted numbered material duplicates (e.g. "Mat_Stone_Dark 1.mat")
        // so nothing in the project retains default unconfigured gray/white values.
        SyncExtractedMaterialVariants(result);

        AssetDatabase.SaveAssets();
        return result;
    }

    private static Material ConfigureStandardMaterial(
        string materialName,
        Shader shader,
        Color baseColor,
        float metallic,
        float smoothness)
    {
        Material mat = LoadOrCreateMaterial(materialName, shader);
        ApplyStandardPbr(mat, shader, baseColor, metallic, smoothness);
        return mat;
    }

    private static Material ConfigureEmissiveMaterial(
        string materialName,
        Shader shader,
        Color baseColor,
        Color emissionBaseColor,
        float emissionIntensity,
        float metallic,
        float smoothness)
    {
        Material mat = LoadOrCreateMaterial(materialName, shader);
        ApplyEmissivePbr(mat, shader, baseColor, emissionBaseColor, emissionIntensity, metallic, smoothness);
        return mat;
    }

    private static Material LoadOrCreateMaterial(string materialName, Shader shader)
    {
        string path = $"{MaterialsFolder}/{materialName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = materialName };
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    private static void ApplyStandardPbr(
        Material mat,
        Shader shader,
        Color baseColor,
        float metallic,
        float smoothness)
    {
        if (shader != null && mat.shader != shader)
        {
            mat.shader = shader;
        }

        mat.SetFloat("_WorkflowMode", 1f);
        mat.SetFloat("_Surface", 0f);
        mat.SetColor("_BaseColor", baseColor);
        mat.SetColor("_Color", baseColor);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Glossiness", smoothness);

        mat.DisableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", Color.black);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;

        EditorUtility.SetDirty(mat);
    }

    private static void ApplyEmissivePbr(
        Material mat,
        Shader shader,
        Color baseColor,
        Color emissionBaseColor,
        float emissionIntensity,
        float metallic,
        float smoothness)
    {
        if (shader != null && mat.shader != shader)
        {
            mat.shader = shader;
        }

        mat.SetFloat("_WorkflowMode", 1f);
        mat.SetFloat("_Surface", 0f);
        mat.SetColor("_BaseColor", baseColor);
        mat.SetColor("_Color", baseColor);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Glossiness", smoothness);

        // Linear HDR emission color so URP Bloom (threshold 0.9) produces a vibrant glow.
        Color hdrEmission = emissionBaseColor * emissionIntensity;
        hdrEmission.a = 1f;

        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", hdrEmission);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        EditorUtility.SetDirty(mat);
    }

    private static void SyncExtractedMaterialVariants(Dictionary<string, Material> canonicalMaterials)
    {
        string[] guids = AssetDatabase.FindAssets("t:Material", new[] { MaterialsFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                continue;
            }

            foreach (var kvp in canonicalMaterials)
            {
                if (mat == kvp.Value)
                {
                    continue;
                }

                if (mat.name.StartsWith(kvp.Key + " ", StringComparison.Ordinal))
                {
                    mat.CopyPropertiesFromMaterial(kvp.Value);
                    EditorUtility.SetDirty(mat);
                    break;
                }
            }
        }
    }

    private static void RemapAllModelMaterials(Dictionary<string, Material> materials)
    {
        string[] fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder });
        foreach (string guid in fbxGuids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer == null)
            {
                continue;
            }

            bool changed = false;
            var existingMap = importer.GetExternalObjectMap();

            foreach (var entry in existingMap)
            {
                if (entry.Key.type != typeof(Material))
                {
                    continue;
                }

                if (materials.TryGetValue(entry.Key.name, out Material canonicalMat) &&
                    entry.Value != canonicalMat)
                {
                    importer.AddRemap(entry.Key, canonicalMat);
                    changed = true;
                }
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }
    }

    private static void EnsureCanonicalMaterialsOnInstance(GameObject root, Dictionary<string, Material> materials)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            Material[] sharedMats = renderer.sharedMaterials;
            bool modified = false;

            for (int i = 0; i < sharedMats.Length; i++)
            {
                if (sharedMats[i] == null)
                {
                    continue;
                }

                string matName = sharedMats[i].name;
                foreach (var kvp in materials)
                {
                    if (matName.Equals(kvp.Key, StringComparison.Ordinal) ||
                        matName.StartsWith(kvp.Key + " ", StringComparison.Ordinal))
                    {
                        if (sharedMats[i] != kvp.Value)
                        {
                            sharedMats[i] = kvp.Value;
                            modified = true;
                        }
                        break;
                    }
                }
            }

            if (modified)
            {
                renderer.sharedMaterials = sharedMats;
            }
        }
    }

    #endregion

    #region 2. Environment Layout (Ground, Perimeter Walls, Pillars)

    private static void BuildEnvironment(Transform environmentRoot, Dictionary<string, Material> materials)
    {
        // Ground Plane: 40m x 40m (Unity Plane is 10x10 at scale 1).
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.SetParent(environmentRoot, false);
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(4f, 1f, 4f);

        Renderer groundRenderer = ground.GetComponent<Renderer>();
        if (groundRenderer != null && materials.TryGetValue(MatStoneName, out Material stoneMat))
        {
            groundRenderer.sharedMaterial = stoneMat;
        }

        SetStaticRecursive(ground);

        // Perimeter Walls (~24m x 24m enclosure: X in [-12, +12], Z in [-12, +12]).
        // DF_Wall_Ruined is 4.0m wide x 2.6m tall x 0.6m thick.
        GameObject wallsGroup = new GameObject("PerimeterWalls");
        wallsGroup.transform.SetParent(environmentRoot, false);

        GameObject wallAsset = LoadModelAsset("DF_Wall_Ruined.fbx");
        if (wallAsset != null)
        {
            // North wall (Z = +12): 6 segments spanning X = -12 to +12.
            float[] fullSpanOffsets = { -10f, -6f, -2f, 2f, 6f, 10f };
            for (int i = 0; i < fullSpanOffsets.Length; i++)
            {
                PlaceStaticWall(
                    wallAsset, $"Wall_North_{i + 1:00}", wallsGroup.transform,
                    new Vector3(fullSpanOffsets[i], 0f, 12f), 180f, materials);
            }

            // West wall (X = -12): 6 segments spanning Z = -12 to +12.
            for (int i = 0; i < fullSpanOffsets.Length; i++)
            {
                PlaceStaticWall(
                    wallAsset, $"Wall_West_{i + 1:00}", wallsGroup.transform,
                    new Vector3(-12f, 0f, fullSpanOffsets[i]), 90f, materials);
            }

            // East wall (X = +12): 6 segments spanning Z = -12 to +12.
            for (int i = 0; i < fullSpanOffsets.Length; i++)
            {
                PlaceStaticWall(
                    wallAsset, $"Wall_East_{i + 1:00}", wallsGroup.transform,
                    new Vector3(12f, 0f, fullSpanOffsets[i]), -90f, materials);
            }

            // South entrance wall (Z = -12): leaves a centered 3.4m gap (-1.7 to +1.7)
            // that cleanly overlaps the 3.6m wide DF_Gate_Frame (-1.8 to +1.8) with zero gaps.
            float[] southLeftX = { -10.0f, -6.8f, -3.7f };
            for (int i = 0; i < southLeftX.Length; i++)
            {
                PlaceStaticWall(
                    wallAsset, $"Wall_South_Left_{i + 1:00}", wallsGroup.transform,
                    new Vector3(southLeftX[i], 0f, -12f), 0f, materials);
            }

            float[] southRightX = { 3.7f, 6.8f, 10.0f };
            for (int i = 0; i < southRightX.Length; i++)
            {
                PlaceStaticWall(
                    wallAsset, $"Wall_South_Right_{i + 1:00}", wallsGroup.transform,
                    new Vector3(southRightX[i], 0f, -12f), 0f, materials);
            }
        }

        // 8 Ruined Pillars lining the central pathway from the Gate (Z = -12) to the Altar (Z = +7.5).
        GameObject pillarsGroup = new GameObject("Pillars");
        pillarsGroup.transform.SetParent(environmentRoot, false);

        GameObject pillarAsset = LoadModelAsset("DF_Pillar_Ruined.fbx");
        if (pillarAsset != null)
        {
            float[] pillarZPositions = { -8.0f, -3.5f, 1.0f, 5.5f };
            float[] leftYaws = { 0f, 90f, 180f, 270f };
            float[] rightYaws = { 180f, 270f, 0f, 90f };

            for (int i = 0; i < pillarZPositions.Length; i++)
            {
                GameObject leftPillar = InstantiateModel(
                    pillarAsset, $"Pillar_Left_{i + 1:00}", pillarsGroup.transform,
                    new Vector3(-3.8f, 0f, pillarZPositions[i]), leftYaws[i], materials);
                AddFittedBoxCollider(leftPillar);
                SetStaticRecursive(leftPillar);

                GameObject rightPillar = InstantiateModel(
                    pillarAsset, $"Pillar_Right_{i + 1:00}", pillarsGroup.transform,
                    new Vector3(3.8f, 0f, pillarZPositions[i]), rightYaws[i], materials);
                AddFittedBoxCollider(rightPillar);
                SetStaticRecursive(rightPillar);
            }
        }
    }

    private static void PlaceStaticWall(
        GameObject wallAsset,
        string name,
        Transform parent,
        Vector3 position,
        float yawDegrees,
        Dictionary<string, Material> materials)
    {
        GameObject wall = InstantiateModel(wallAsset, name, parent, position, yawDegrees, materials);
        AddFittedBoxCollider(wall);
        SetStaticRecursive(wall);
    }

    #endregion

    #region 3. Props & Interactables (Gate, Braziers, Altar, Sword Lore, Chest)

    private static void BuildProps(
        Transform propsRoot,
        Dictionary<string, Material> materials,
        GameObject lorePanel,
        TMP_Text loreBodyText)
    {
        BuildGate(propsRoot, materials);
        BuildBraziers(propsRoot, materials);
        BuildAltar(propsRoot, materials);
        BuildSideAlcoveProps(propsRoot, materials, lorePanel, loreBodyText);
    }

    private static void BuildGate(Transform propsRoot, Dictionary<string, Material> materials)
    {
        GameObject gateAsset = LoadModelAsset("DF_Gate.fbx");
        if (gateAsset == null)
        {
            return;
        }

        // Upright root at courtyard entrance (0, 0, -12) facing +Z into the courtyard.
        GameObject gateRoot = new GameObject("DF_Gate");
        gateRoot.transform.SetParent(propsRoot, false);
        gateRoot.transform.position = new Vector3(0f, 0f, -12f);
        gateRoot.transform.rotation = Quaternion.identity;

        // Instantiate and unpack the FBX instance so we can insert upright local-Y hinge pivots.
        // Because DF_Gate.fbx comes from Blender with a -90 deg X root rotation, the door meshes'
        // local Z is world UP. Wrapping each door under an upright pivot makes GateInteractable's
        // local Y rotation swing both doors smoothly inward into the courtyard.
        GameObject gateModel = (GameObject)PrefabUtility.InstantiatePrefab(gateAsset);
        gateModel.transform.SetParent(gateRoot.transform, false);
        PrefabUtility.UnpackPrefabInstance(gateModel, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        EnsureCanonicalMaterialsOnInstance(gateModel, materials);

        Transform frameTransform = FindChildRecursive(gateModel.transform, "DF_Gate_Frame");
        Transform doorLeftMesh = FindChildRecursive(gateModel.transform, "DF_Gate_Door_Left");
        Transform doorRightMesh = FindChildRecursive(gateModel.transform, "DF_Gate_Door_Right");

        // Reparent frame directly under gateRoot (preserving world transform) and add passable jamb colliders.
        if (frameTransform != null)
        {
            frameTransform.SetParent(gateRoot.transform, true);
            AddGateFrameColliders(gateRoot.transform);
        }

        // Determine which door hinge sits on viewer-left (-X) vs viewer-right (+X) in gateRoot space
        // so both doors always swing INWARD (+Z) away from the player at the entrance.
        Transform pivotLeft = null;
        Transform pivotRight = null;

        if (doorLeftMesh != null && doorRightMesh != null)
        {
            float leftLocalX = gateRoot.transform.InverseTransformPoint(doorLeftMesh.position).x;
            float rightLocalX = gateRoot.transform.InverseTransformPoint(doorRightMesh.position).x;

            Transform negativeXDoor = leftLocalX <= rightLocalX ? doorLeftMesh : doorRightMesh;
            Transform positiveXDoor = leftLocalX <= rightLocalX ? doorRightMesh : doorLeftMesh;

            pivotLeft = CreateUprightDoorPivot("DoorPivot_Left", gateRoot.transform, negativeXDoor);
            pivotRight = CreateUprightDoorPivot("DoorPivot_Right", gateRoot.transform, positiveXDoor);
        }
        else
        {
            if (doorLeftMesh != null)
            {
                pivotLeft = CreateUprightDoorPivot("DoorPivot_Left", gateRoot.transform, doorLeftMesh);
            }
            if (doorRightMesh != null)
            {
                pivotRight = CreateUprightDoorPivot("DoorPivot_Right", gateRoot.transform, doorRightMesh);
            }
        }

        // Remove the unpacked wrapper hierarchy once all visible meshes have been reparented.
        if (gateModel.GetComponentsInChildren<Renderer>(true).Length == 0)
        {
            UnityEngine.Object.DestroyImmediate(gateModel);
        }

        // Attach and wire GateInteractable via SerializedObject.
        GateInteractable gateInteractable = gateRoot.AddComponent<GateInteractable>();
        SerializedObject so = new SerializedObject(gateInteractable);
        SetObjectProperty(so, "leftDoor", pivotLeft);
        SetObjectProperty(so, "rightDoor", pivotRight);
        SetFloatProperty(so, "leftOpenAngle", -90f);
        SetFloatProperty(so, "rightOpenAngle", 90f);
        SetFloatProperty(so, "rotationSpeed", 3f);
        SetBoolProperty(so, "isOpen", false);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(gateInteractable);
    }

    private static Transform CreateUprightDoorPivot(string pivotName, Transform gateRoot, Transform doorMesh)
    {
        GameObject pivotGo = new GameObject(pivotName);
        pivotGo.transform.SetParent(gateRoot, false);
        pivotGo.transform.position = doorMesh.position;
        pivotGo.transform.rotation = gateRoot.rotation; // Local Y points straight UP.

        doorMesh.SetParent(pivotGo.transform, true);

        // Add fitted BoxCollider to the door mesh so it blocks while closed and swings out of the way when open.
        AddFittedBoxCollider(doorMesh.gameObject);
        return pivotGo.transform;
    }

    private static void AddGateFrameColliders(Transform gateRoot)
    {
        // DF_Gate_Frame spans X = [-1.8, 1.8], Y = [0, 3.5], Z = [-0.42, 0.42]
        // with a clear 2.0m x 3.1m doorway opening in X = [-1.0, 1.0], Y = [0, 3.1].
        CreateGateFrameColliderChild(
            gateRoot, "Collider_LeftJamb",
            center: new Vector3(-1.42f, 1.75f, 0f),
            size: new Vector3(0.76f, 3.5f, 0.84f));

        CreateGateFrameColliderChild(
            gateRoot, "Collider_RightJamb",
            center: new Vector3(1.42f, 1.75f, 0f),
            size: new Vector3(0.76f, 3.5f, 0.84f));

        CreateGateFrameColliderChild(
            gateRoot, "Collider_TopLintel",
            center: new Vector3(0f, 3.30f, 0f),
            size: new Vector3(2.08f, 0.40f, 0.84f));
    }

    private static void CreateGateFrameColliderChild(
        Transform parent,
        string name,
        Vector3 center,
        Vector3 size)
    {
        GameObject colGo = new GameObject(name);
        colGo.transform.SetParent(parent, false);
        BoxCollider col = colGo.AddComponent<BoxCollider>();
        col.center = center;
        col.size = size;
    }

    private static void BuildBraziers(Transform propsRoot, Dictionary<string, Material> materials)
    {
        GameObject brazierAsset = LoadModelAsset("DF_Brazier.fbx");
        if (brazierAsset == null)
        {
            return;
        }

        GameObject braziersGroup = new GameObject("Braziers");
        braziersGroup.transform.SetParent(propsRoot, false);

        // 6 Braziers: entrance pair, mid-courtyard pair, and altar flanking pair.
        Vector3[] brazierPositions =
        {
            new Vector3(-2.4f, 0f, -9.8f),
            new Vector3( 2.4f, 0f, -9.8f),
            new Vector3(-2.6f, 0f, -1.25f),
            new Vector3( 2.6f, 0f, -1.25f),
            new Vector3(-3.0f, 0f,  7.5f),
            new Vector3( 3.0f, 0f,  7.5f)
        };

        for (int i = 0; i < brazierPositions.Length; i++)
        {
            GameObject brazier = InstantiateModel(
                brazierAsset, $"DF_Brazier_{i + 1:00}", braziersGroup.transform,
                brazierPositions[i], 0f, materials);

            // Add BoxCollider on the brazier root for raycast interaction and collision.
            AddFittedBoxCollider(brazier, padding: new Vector3(0.12f, 0.05f, 0.12f));

            // Find the flame child mesh inside DF_Brazier.fbx ("DF_Brazier_Flame").
            Transform flameTransform = FindChildRecursive(brazier.transform, "DF_Brazier_Flame")
                                       ?? FindChildContains(brazier.transform, "flame");
            GameObject flameObj = flameTransform != null ? flameTransform.gameObject : null;

            // Create warm orange Point Light positioned cleanly above the brazier bowl.
            GameObject lightGo = new GameObject("BrazierPointLight");
            Vector3 lightWorldPos = brazierPositions[i] + new Vector3(0f, 1.95f, 0f);
            if (flameTransform != null)
            {
                Renderer flameRenderer = flameTransform.GetComponent<Renderer>();
                if (flameRenderer != null)
                {
                    Bounds fb = flameRenderer.bounds;
                    lightWorldPos = new Vector3(fb.center.x, fb.max.y + 0.18f, fb.center.z);
                }
            }

            lightGo.transform.position = lightWorldPos;
            lightGo.transform.SetParent(brazier.transform, true);

            Light pointLight = lightGo.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.0f, 0.52f, 0.18f, 1f);
            pointLight.intensity = 5.0f;
            pointLight.range = 10.5f;
            pointLight.shadows = LightShadows.Soft;
            pointLight.shadowStrength = 0.75f;
            pointLight.shadowBias = 0.05f;

            // Attach BrazierInteractable and wire private serialized fields safely via SerializedObject.
            BrazierInteractable interactable = brazier.AddComponent<BrazierInteractable>();
            SerializedObject so = new SerializedObject(interactable);
            SetObjectProperty(so, "brazierLight", pointLight);
            SetObjectProperty(so, "flameObject", flameObj);
            SetBoolProperty(so, "isLit", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(interactable);
        }
    }

    private static void BuildAltar(Transform propsRoot, Dictionary<string, Material> materials)
    {
        GameObject altarAsset = LoadModelAsset("DF_Altar.fbx");
        if (altarAsset == null)
        {
            return;
        }

        GameObject altar = InstantiateModel(
            altarAsset, "DF_Altar", propsRoot,
            new Vector3(0f, 0f, 7.5f), 0f, materials);

        AddFittedBoxCollider(altar);

        // Subtle cyan-purple accent Point Light near the hovering crystal ("DF_Altar_Crystal").
        Transform crystalTransform = FindChildRecursive(altar.transform, "DF_Altar_Crystal")
                                     ?? FindChildContains(altar.transform, "crystal");

        Vector3 crystalLightPos = new Vector3(0f, 1.85f, 7.5f);
        if (crystalTransform != null)
        {
            Renderer crystalRenderer = crystalTransform.GetComponent<Renderer>();
            if (crystalRenderer != null)
            {
                crystalLightPos = crystalRenderer.bounds.center + new Vector3(0f, 0.1f, 0f);
            }
            else
            {
                crystalLightPos = crystalTransform.position;
            }
        }

        GameObject crystalLightGo = new GameObject("AltarCrystalLight");
        crystalLightGo.transform.position = crystalLightPos;
        crystalLightGo.transform.SetParent(altar.transform, true);

        Light crystalLight = crystalLightGo.AddComponent<Light>();
        crystalLight.type = LightType.Point;
        crystalLight.color = new Color(0.45f, 0.58f, 1.0f, 1f);
        crystalLight.intensity = 3.0f;
        crystalLight.range = 6.5f;
        crystalLight.shadows = LightShadows.None;
    }

    private static void BuildSideAlcoveProps(
        Transform propsRoot,
        Dictionary<string, Material> materials,
        GameObject lorePanel,
        TMP_Text loreBodyText)
    {
        // West side alcove: DF_Sword_Lore facing inward toward the central pathway (+X).
        GameObject swordAsset = LoadModelAsset("DF_Sword_Lore.fbx");
        if (swordAsset != null)
        {
            GameObject swordLore = InstantiateModel(
                swordAsset, "DF_Sword_Lore", propsRoot,
                new Vector3(-7.8f, 0f, -1.25f), 90f, materials);

            AddFittedBoxCollider(swordLore, padding: new Vector3(0.15f, 0.05f, 0.15f));

            LoreInteractable loreInteractable = swordLore.AddComponent<LoreInteractable>();
            SerializedObject so = new SerializedObject(loreInteractable);
            SetObjectProperty(so, "lorePanel", lorePanel);
            SetObjectProperty(so, "loreTextComponent", loreBodyText);
            SetStringProperty(so, "loreContent", LoreBodyCopy);
            SetBoolProperty(so, "hidePanelOnStart", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(loreInteractable);
        }

        // East side alcove: DF_Chest_Old facing inward toward the central pathway (-X).
        GameObject chestAsset = LoadModelAsset("DF_Chest_Old.fbx");
        if (chestAsset != null)
        {
            GameObject chest = InstantiateModel(
                chestAsset, "DF_Chest_Old", propsRoot,
                new Vector3(8.0f, 0f, -1.25f), -90f, materials);

            AddFittedBoxCollider(chest);
        }
    }

    #endregion

    #region 4. Player & Main Camera

    private static Camera BuildPlayer(TMP_Text interactionPromptText)
    {
        // Position Player just outside the entrance gate (Z = -12) facing +Z toward the Gate & Altar.
        // CharacterController height = 2.0 centered at (0,0,0) with Player at y = 1.05 puts feet on the
        // ground and the child camera at local (0, 0.7, 0) at natural ~1.7m standing eye height.
        GameObject playerGo = new GameObject("Player");
        playerGo.tag = "Player";
        playerGo.transform.position = new Vector3(0f, 1.05f, -14.8f);
        playerGo.transform.rotation = Quaternion.identity;

        CharacterController controller = playerGo.AddComponent<CharacterController>();
        controller.height = 2.0f;
        controller.radius = 0.4f;
        controller.center = Vector3.zero;
        controller.slopeLimit = 45f;
        controller.stepOffset = 0.35f;
        controller.skinWidth = 0.08f;

        // Main Camera child at eye height (0, 0.7, 0).
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(playerGo.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        camGo.transform.localRotation = Quaternion.identity;

        Camera cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 150f;
        cam.clearFlags = CameraClearFlags.SolidColor;

        camGo.AddComponent<AudioListener>();

        UniversalAdditionalCameraData urpCamData = camGo.GetComponent<UniversalAdditionalCameraData>();
        if (urpCamData == null)
        {
            urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
        }
        urpCamData.renderPostProcessing = true;

        // Attach PlayerController and wire all serialized fields safely via SerializedObject.
        PlayerController playerController = playerGo.AddComponent<PlayerController>();
        SerializedObject so = new SerializedObject(playerController);
        SetFloatProperty(so, "moveSpeed", 5f);
        SetFloatProperty(so, "mouseSensitivity", 2f);
        SetFloatProperty(so, "interactDistance", 3.5f);
        SetObjectProperty(so, "cameraTransform", camGo.transform);
        SetObjectProperty(so, "interactionPromptText", interactionPromptText);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(playerController);

        return cam;
    }

    #endregion

    #region 5. UI Canvas (Controls Hint, Crosshair, Prompt, LorePanel)

    private static void BuildUI(
        Transform uiRoot,
        out TMP_Text interactionPromptText,
        out GameObject lorePanel,
        out TMP_Text loreBodyText)
    {
        TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;

        // Canvas
        GameObject canvasGo = new GameObject("Canvas");
        canvasGo.layer = LayerMask.NameToLayer("UI");
        canvasGo.transform.SetParent(uiRoot, false);

        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        // EventSystem (standard Unity UI companion object)
        GameObject eventSystemGo = new GameObject("EventSystem");
        eventSystemGo.transform.SetParent(uiRoot, false);
        eventSystemGo.AddComponent<EventSystem>();
        eventSystemGo.AddComponent<StandaloneInputModule>();

        // 1) Controls hint in top-left corner with subtle dark backing for contrast.
        GameObject hintBackdrop = CreateUiRect("ControlsHintPanel", canvasGo.transform);
        RectTransform hintBgRt = hintBackdrop.GetComponent<RectTransform>();
        hintBgRt.anchorMin = new Vector2(0f, 1f);
        hintBgRt.anchorMax = new Vector2(0f, 1f);
        hintBgRt.pivot = new Vector2(0f, 1f);
        hintBgRt.anchoredPosition = new Vector2(24f, -20f);
        hintBgRt.sizeDelta = new Vector2(740f, 44f);

        Image hintBgImg = hintBackdrop.AddComponent<Image>();
        hintBgImg.color = new Color(0.04f, 0.04f, 0.06f, 0.55f);
        hintBgImg.raycastTarget = false;

        TextMeshProUGUI hintTmp = CreateTmpElement(
            "ControlsHintText", hintBackdrop.transform, defaultFont,
            ControlsHintCopy, fontSize: 20f,
            color: new Color(0.92f, 0.90f, 0.84f, 0.95f),
            alignment: TextAlignmentOptions.MidlineLeft);
        StretchRect(hintTmp.rectTransform, left: 16f, right: 16f, top: 4f, bottom: 4f);

        // 2) Small crosshair dot in the center of the screen.
        GameObject crosshairGo = CreateUiRect("Crosshair", canvasGo.transform);
        RectTransform chRt = crosshairGo.GetComponent<RectTransform>();
        chRt.anchorMin = new Vector2(0.5f, 0.5f);
        chRt.anchorMax = new Vector2(0.5f, 0.5f);
        chRt.pivot = new Vector2(0.5f, 0.5f);
        chRt.anchoredPosition = Vector2.zero;
        chRt.sizeDelta = new Vector2(8f, 8f);

        Image chImg = crosshairGo.AddComponent<Image>();
        Sprite knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        if (knobSprite != null)
        {
            chImg.sprite = knobSprite;
        }
        chImg.color = new Color(1f, 1f, 1f, 0.85f);
        chImg.raycastTarget = false;

        // 3) Interaction prompt TMP_Text near bottom-center (wired to PlayerController).
        TextMeshProUGUI promptTmp = CreateTmpElement(
            "InteractionPromptText", canvasGo.transform, defaultFont,
            "[E] Interact", fontSize: 28f,
            color: new Color(0.98f, 0.88f, 0.65f, 1f),
            alignment: TextAlignmentOptions.Center);
        promptTmp.fontStyle = FontStyles.Bold;

        RectTransform promptRt = promptTmp.rectTransform;
        promptRt.anchorMin = new Vector2(0.5f, 0f);
        promptRt.anchorMax = new Vector2(0.5f, 0f);
        promptRt.pivot = new Vector2(0.5f, 0.5f);
        promptRt.anchoredPosition = new Vector2(0f, 120f);
        promptRt.sizeDelta = new Vector2(640f, 56f);

        interactionPromptText = promptTmp;

        // 4) LorePanel (dark semi-transparent panel with readable dark fantasy lore text, inactive by default).
        lorePanel = CreateUiRect("LorePanel", canvasGo.transform);
        RectTransform loreRt = lorePanel.GetComponent<RectTransform>();
        loreRt.anchorMin = new Vector2(0.5f, 0.5f);
        loreRt.anchorMax = new Vector2(0.5f, 0.5f);
        loreRt.pivot = new Vector2(0.5f, 0.5f);
        loreRt.anchoredPosition = Vector2.zero;
        loreRt.sizeDelta = new Vector2(820f, 430f);

        Image loreBg = lorePanel.AddComponent<Image>();
        loreBg.color = new Color(0.05f, 0.05f, 0.08f, 0.88f);
        loreBg.raycastTarget = false;

        Outline loreBorder = lorePanel.AddComponent<Outline>();
        loreBorder.effectColor = new Color(0.58f, 0.48f, 0.30f, 0.85f);
        loreBorder.effectDistance = new Vector2(2f, -2f);

        // Lore Title
        TextMeshProUGUI titleTmp = CreateTmpElement(
            "LoreTitleText", lorePanel.transform, defaultFont,
            LoreTitleCopy, fontSize: 30f,
            color: new Color(0.92f, 0.78f, 0.48f, 1f),
            alignment: TextAlignmentOptions.Center);
        titleTmp.fontStyle = FontStyles.Bold;

        RectTransform titleRt = titleTmp.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -28f);
        titleRt.sizeDelta = new Vector2(-64f, 46f);

        // Lore Body
        TextMeshProUGUI bodyTmp = CreateTmpElement(
            "LoreText", lorePanel.transform, defaultFont,
            LoreBodyCopy, fontSize: 22f,
            color: new Color(0.90f, 0.87f, 0.80f, 1f),
            alignment: TextAlignmentOptions.TopLeft);
        bodyTmp.textWrappingMode = TextWrappingModes.Normal;
        StretchRect(bodyTmp.rectTransform, left: 48f, right: 48f, top: 94f, bottom: 64f);

        // Lore Close Hint
        TextMeshProUGUI closeHintTmp = CreateTmpElement(
            "LoreCloseHintText", lorePanel.transform, defaultFont,
            "[ Tekan E untuk menutup ]", fontSize: 17f,
            color: new Color(0.72f, 0.68f, 0.60f, 0.9f),
            alignment: TextAlignmentOptions.Center);
        closeHintTmp.fontStyle = FontStyles.Italic;

        RectTransform closeRt = closeHintTmp.rectTransform;
        closeRt.anchorMin = new Vector2(0f, 0f);
        closeRt.anchorMax = new Vector2(1f, 0f);
        closeRt.pivot = new Vector2(0.5f, 0f);
        closeRt.anchoredPosition = new Vector2(0f, 20f);
        closeRt.sizeDelta = new Vector2(-64f, 32f);

        lorePanel.SetActive(false);
        loreBodyText = bodyTmp;
    }

    private static GameObject CreateUiRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go;
    }

    private static TextMeshProUGUI CreateTmpElement(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string text,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject go = CreateUiRect(name, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            tmp.font = font;
        }
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void StretchRect(RectTransform rt, float left, float right, float top, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    #endregion

    #region 6 & 7. Post-Processing Volume & Lighting Variations

    private static VolumeProfile CreateOrUpdateVolumeProfile()
    {
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath) != null)
        {
            AssetDatabase.DeleteAsset(VolumeProfilePath);
        }

        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, VolumeProfilePath);

        // Tonemapping (ACES)
        Tonemapping tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.name = "Tonemapping";
        tonemapping.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
        tonemapping.mode.Override(TonemappingMode.ACES);
        AssetDatabase.AddObjectToAsset(tonemapping, profile);

        // Color Adjustments (Contrast 15, Saturation -20)
        ColorAdjustments colorAdjustments = profile.Add<ColorAdjustments>(true);
        colorAdjustments.name = "ColorAdjustments";
        colorAdjustments.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
        colorAdjustments.contrast.Override(15f);
        colorAdjustments.saturation.Override(-20f);
        AssetDatabase.AddObjectToAsset(colorAdjustments, profile);

        // Bloom (Threshold 0.9, Intensity 0.8)
        Bloom bloom = profile.Add<Bloom>(true);
        bloom.name = "Bloom";
        bloom.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(0.8f);
        bloom.scatter.Override(0.65f);
        AssetDatabase.AddObjectToAsset(bloom, profile);

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    private static Light BuildLighting(Transform lightingRoot, VolumeProfile volumeProfile)
    {
        // Directional Light
        GameObject dirLightGo = new GameObject("Directional Light");
        dirLightGo.transform.SetParent(lightingRoot, false);
        Light dirLight = dirLightGo.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.shadows = LightShadows.Soft;
        dirLight.shadowStrength = 0.85f;
        dirLight.shadowBias = 0.05f;
        dirLight.shadowNormalBias = 0.4f;

        // Global Post-Processing Volume
        GameObject volumeGo = new GameObject("Global Volume");
        volumeGo.transform.SetParent(lightingRoot, false);
        Volume volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.weight = 1f;
        volume.sharedProfile = volumeProfile;

        return dirLight;
    }

    private static void ApplyNightLighting(Light directionalLight, Camera mainCamera)
    {
        directionalLight.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
        directionalLight.color = new Color(0.55f, 0.70f, 1.0f, 1f);
        directionalLight.intensity = 0.4f;
        directionalLight.shadows = LightShadows.Soft;
        directionalLight.shadowStrength = 0.85f;

        Color nightFogColor = new Color(0.03f, 0.05f, 0.10f, 1f);

        RenderSettings.sun = directionalLight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = nightFogColor;
        RenderSettings.fogDensity = 0.032f;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.07f, 0.10f, 0.18f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.05f, 0.06f, 0.10f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.03f, 0.03f, 0.04f, 1f);
        RenderSettings.reflectionIntensity = 0.35f;

        if (mainCamera != null)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = nightFogColor;
        }
    }

    private static void ApplyDuskLighting(Light directionalLight, Camera mainCamera)
    {
        directionalLight.transform.rotation = Quaternion.Euler(18f, 145f, 0f);
        directionalLight.color = new Color(0.92f, 0.68f, 0.54f, 1f);
        directionalLight.intensity = 1.3f;
        directionalLight.shadows = LightShadows.Soft;
        directionalLight.shadowStrength = 0.75f;

        Color duskFogColor = new Color(0.36f, 0.31f, 0.32f, 1f);

        RenderSettings.sun = directionalLight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = duskFogColor;
        RenderSettings.fogDensity = 0.022f;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.38f, 0.30f, 0.34f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.32f, 0.27f, 0.25f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.14f, 0.12f, 0.12f, 1f);
        RenderSettings.reflectionIntensity = 0.6f;

        if (mainCamera != null)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = duskFogColor;
        }
    }

    #endregion

    #region Helpers (Asset Loading, Placement, Colliders, Hierarchy, SerializedObject)

    private static GameObject LoadModelAsset(string fileName)
    {
        string path = $"{ModelsFolder}/{fileName}";
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null)
        {
            Debug.LogError($"[DarkFantasySceneBuilder] Missing FBX asset at '{path}'.");
        }
        return asset;
    }

    private static GameObject InstantiateModel(
        GameObject modelAsset,
        string instanceName,
        Transform parent,
        Vector3 worldPosition,
        float yawDegrees,
        Dictionary<string, Material> materials)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        instance.name = instanceName;
        instance.transform.SetParent(parent, false);
        instance.transform.position = worldPosition;

        // Compose world-Y yaw rotation on the left so Blender's -90 deg X root rotation is preserved.
        instance.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f) * modelAsset.transform.localRotation;

        EnsureCanonicalMaterialsOnInstance(instance, materials);
        return instance;
    }

    /// <summary>
    /// Computes a tight BoxCollider in target's local space from all child MeshFilters,
    /// handling rotated FBX roots (-90 X) and arbitrary Y yaw without AABB bloat.
    /// </summary>
    private static BoxCollider AddFittedBoxCollider(GameObject target, Vector3 padding = default)
    {
        BoxCollider collider = target.GetComponent<BoxCollider>();
        if (collider == null)
        {
            collider = target.AddComponent<BoxCollider>();
        }

        MeshFilter[] meshFilters = target.GetComponentsInChildren<MeshFilter>(true);
        bool hasBounds = false;
        Vector3 min = Vector3.zero;
        Vector3 max = Vector3.zero;

        foreach (MeshFilter mf in meshFilters)
        {
            if (mf.sharedMesh == null)
            {
                continue;
            }

            Bounds mb = mf.sharedMesh.bounds;
            Vector3 c = mb.center;
            Vector3 e = mb.extents;

            for (int ix = -1; ix <= 1; ix += 2)
            {
                for (int iy = -1; iy <= 1; iy += 2)
                {
                    for (int iz = -1; iz <= 1; iz += 2)
                    {
                        Vector3 localMeshCorner = new Vector3(c.x + e.x * ix, c.y + e.y * iy, c.z + e.z * iz);
                        Vector3 worldCorner = mf.transform.TransformPoint(localMeshCorner);
                        Vector3 targetLocalCorner = target.transform.InverseTransformPoint(worldCorner);

                        if (!hasBounds)
                        {
                            min = targetLocalCorner;
                            max = targetLocalCorner;
                            hasBounds = true;
                        }
                        else
                        {
                            min = Vector3.Min(min, targetLocalCorner);
                            max = Vector3.Max(max, targetLocalCorner);
                        }
                    }
                }
            }
        }

        if (hasBounds)
        {
            collider.center = (min + max) * 0.5f;
            Vector3 localPadding = new Vector3(
                Mathf.Abs(target.transform.InverseTransformVector(new Vector3(padding.x, 0f, 0f)).x) +
                Mathf.Abs(target.transform.InverseTransformVector(new Vector3(0f, padding.y, 0f)).x) +
                Mathf.Abs(target.transform.InverseTransformVector(new Vector3(0f, 0f, padding.z)).x),
                Mathf.Abs(target.transform.InverseTransformVector(new Vector3(padding.x, 0f, 0f)).y) +
                Mathf.Abs(target.transform.InverseTransformVector(new Vector3(0f, padding.y, 0f)).y) +
                Mathf.Abs(target.transform.InverseTransformVector(new Vector3(0f, 0f, padding.z)).y),
                Mathf.Abs(target.transform.InverseTransformVector(new Vector3(padding.x, 0f, 0f)).z) +
                Mathf.Abs(target.transform.InverseTransformVector(new Vector3(0f, padding.y, 0f)).z) +
                Mathf.Abs(target.transform.InverseTransformVector(new Vector3(0f, 0f, padding.z)).z));

            collider.size = (max - min) + localPadding;
        }

        return collider;
    }

    private static void SetStaticRecursive(GameObject root)
    {
        root.isStatic = true;
        foreach (Transform child in root.transform)
        {
            SetStaticRecursive(child.gameObject);
        }
    }

    private static Transform FindChildRecursive(Transform parent, string exactName)
    {
        foreach (Transform child in parent)
        {
            if (child.name.Equals(exactName, StringComparison.Ordinal))
            {
                return child;
            }

            Transform found = FindChildRecursive(child, exactName);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    private static Transform FindChildContains(Transform parent, string substring)
    {
        foreach (Transform child in parent)
        {
            if (child.name.IndexOf(substring, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return child;
            }

            Transform found = FindChildContains(child, substring);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
        string folderName = Path.GetFileName(folderPath);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }

        if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folderName))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }

    private static void SetObjectProperty(SerializedObject so, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
        }
        else
        {
            Debug.LogWarning($"[DarkFantasySceneBuilder] Serialized property '{propertyName}' not found on {so.targetObject.GetType().Name}.");
        }
    }

    private static void SetFloatProperty(SerializedObject so, string propertyName, float value)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.floatValue = value;
        }
        else
        {
            Debug.LogWarning($"[DarkFantasySceneBuilder] Serialized property '{propertyName}' not found on {so.targetObject.GetType().Name}.");
        }
    }

    private static void SetBoolProperty(SerializedObject so, string propertyName, bool value)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.boolValue = value;
        }
        else
        {
            Debug.LogWarning($"[DarkFantasySceneBuilder] Serialized property '{propertyName}' not found on {so.targetObject.GetType().Name}.");
        }
    }

    private static void SetStringProperty(SerializedObject so, string propertyName, string value)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.stringValue = value;
        }
        else
        {
            Debug.LogWarning($"[DarkFantasySceneBuilder] Serialized property '{propertyName}' not found on {so.targetObject.GetType().Name}.");
        }
    }

    #endregion
}
