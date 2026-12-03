using System.IO;
using KinematicCharacterController;
using Player.Experiments;
using Player.Managers.Movement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Player.Editor
{
    public static class MovementTestSceneBuilder
    {
        private const string SceneFolder = "Assets/Player/Tests/Scenes";
        private const string ScenePath = SceneFolder + "/MovementTestScene.unity";
        private const string PlayerPrefabPath = "Assets/Player/Prefabs/Player/Player.prefab";

        [MenuItem("Tools/Character Controller/Generate Movement Test Scene")]
        public static void Generate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog(
                    "Replace Movement Test Scene?",
                    "A generated movement test scene already exists. Replace it?",
                    "Replace",
                    "Cancel"))
                return;

            Directory.CreateDirectory(SceneFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreatePrimitive("Test Floor", PrimitiveType.Cube, new Vector3(0f, -0.25f, 0f), new Vector3(50f, 0.5f, 50f), Quaternion.identity);
            CreatePrimitive("Slope 15 Degrees", PrimitiveType.Cube, new Vector3(9f, 0.45f, 0f), new Vector3(7f, 0.25f, 4f), Quaternion.Euler(0f, 0f, -15f));
            CreatePrimitive("Slope 30 Degrees", PrimitiveType.Cube, new Vector3(17f, 0.7f, 0f), new Vector3(7f, 0.25f, 4f), Quaternion.Euler(0f, 0f, -30f));

            for (var i = 0; i < 7; i++)
                CreatePrimitive("Stair " + (i + 1), PrimitiveType.Cube,
                    new Vector3(-8f + i * 0.8f, 0.15f + i * 0.3f, 5f),
                    new Vector3(0.8f, 0.3f, 3f), Quaternion.identity);

            CreatePrimitive("Ledge Platform", PrimitiveType.Cube, new Vector3(0f, 2f, 12f), new Vector3(8f, 0.5f, 8f), Quaternion.identity);
            CreatePrimitive("Low Ceiling", PrimitiveType.Cube, new Vector3(0f, 3.6f, 12f), new Vector3(4f, 0.25f, 3f), Quaternion.identity);
            CreatePrimitive("Landing Platform", PrimitiveType.Cube, new Vector3(10f, 1f, 14f), new Vector3(5f, 0.5f, 5f), Quaternion.identity);

            var waterObject = CreatePrimitive("Swimming Test Volume", PrimitiveType.Cube,
                new Vector3(0f, 1.5f, 25f), new Vector3(10f, 3f, 10f), Quaternion.identity);
            var waterCollider = waterObject.GetComponent<BoxCollider>();
            waterCollider.isTrigger = true;
            var swimmingVolume = waterObject.AddComponent<SwimmingVolume>();
            var serializedWater = new SerializedObject(swimmingVolume);
            serializedWater.FindProperty("volumeCollider").objectReferenceValue = waterCollider;
            serializedWater.FindProperty("SurfaceOffset").floatValue = 1.5f;
            serializedWater.ApplyModifiedPropertiesWithoutUndo();

            var moverObject = CreatePrimitive("Moving Platform", PrimitiveType.Cube,
                new Vector3(-12f, 1f, 14f), new Vector3(4f, 0.5f, 4f), Quaternion.identity);
            var body = moverObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            var mover = moverObject.AddComponent<PhysicsMover>();
            var platform = moverObject.AddComponent<MovementTestPlatform>();
            var serializedPlatform = new SerializedObject(platform);
            serializedPlatform.FindProperty("mover").objectReferenceValue = mover;
            serializedPlatform.FindProperty("rotationDegreesPerSecond").floatValue = 15f;
            serializedPlatform.ApplyModifiedPropertiesWithoutUndo();

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab != null)
            {
                var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
                player.transform.position = new Vector3(0f, 1f, -8f);
                player.name = "Test Player (project prefab)";
            }
            else
            {
                Debug.LogWarning("Player prefab was not found. The test scene was generated without a player instance.");
            }

            var cameraObject = new GameObject("Test Scene Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 12f, -24f);
            cameraObject.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
            cameraObject.AddComponent<Camera>();

            var lightObject = new GameObject("Test Scene Directional Light");
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            lightObject.AddComponent<Light>().type = LightType.Directional;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"Movement test scene generated at {ScenePath}. Save your current scene before running this command.");
        }

        private static GameObject CreatePrimitive(string name, PrimitiveType type,
            Vector3 position, Vector3 scale, Quaternion rotation)
        {
            var instance = GameObject.CreatePrimitive(type);
            instance.name = name;
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.transform.localScale = scale;
            return instance;
        }
    }
}