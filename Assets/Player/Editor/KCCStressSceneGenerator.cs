using System.IO;
using KinematicCharacterController;
using Player.Testing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Player.Tests.Editor
{
    public sealed class KCCStressSceneGenerator : EditorWindow
    {
        private const string ScenePath = "Assets/Player/Testing/KCCStressTest.unity";
        private int _characterCount = 100;
        private int _columns = 10;
        private bool _includeCollisionCourse = true;

        [MenuItem("Tools/KCC/Stress Test Scene Generator")]
        private static void OpenWindow()
        {
            GetWindow<KCCStressSceneGenerator>("KCC Stress Test");
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Repeatable KCC Stress Scene", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Generates a separate scene with a configurable number of moving KCC characters, a rotating/translating PhysicsMover, and optional stairs/slopes.",
                MessageType.Info);

            _characterCount = EditorGUILayout.IntSlider("Character Count", _characterCount, 1, 500);
            _columns = EditorGUILayout.IntSlider("Grid Columns", _columns, 1, 25);
            _includeCollisionCourse = EditorGUILayout.Toggle("Include Stairs and Slope", _includeCollisionCourse);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Output", ScenePath);

            if (GUILayout.Button("Generate Stress Test Scene", GUILayout.Height(30f)))
            {
                GenerateScene();
            }
        }

        private void GenerateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Overwrite KCC Stress Scene?",
                    "The generated stress scene already exists. Replace it?", "Replace", "Cancel"))
            {
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject root = new GameObject("KCC Stress Test");
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Stress Test Floor";
            floor.transform.SetParent(root.transform);
            floor.transform.localScale = new Vector3(25f, 1f, 25f);

            CreateMovingPlatform(root.transform);

            if (_includeCollisionCourse)
            {
                CreateCollisionCourse(root.transform);
            }

            int columns = Mathf.Max(1, Mathf.Min(_columns, _characterCount));
            int rows = Mathf.CeilToInt((float)_characterCount / columns);
            const float spacing = 2.5f;

            for (int i = 0; i < _characterCount; i++)
            {
                int column = i % columns;
                int row = i / columns;
                float x = (column - (columns - 1) * 0.5f) * spacing;
                float z = (row - (rows - 1) * 0.5f) * spacing;

                Vector3 characterPosition = new Vector3(x, 1.05f, z);
                if (i == 0)
                {
                    // Reserve one character as a repeatable moving-platform rider.
                    characterPosition = new Vector3(40f, 1.75f, 0f);
                }

                CreateCharacter(root.transform, i, characterPosition);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                EditorUtility.DisplayDialog("KCC Stress Test", "The scene could not be saved.", "OK");
                return;
            }

            AssetDatabase.Refresh();
            Selection.activeGameObject = root;
            EditorUtility.DisplayDialog("KCC Stress Test",
                $"Generated { _characterCount } characters. Open the saved scene and enter Play Mode, then profile the KCC fixed-step simulation.",
                "OK");
        }

        private static void CreateCharacter(Transform parent, int index, Vector3 position)
        {
            GameObject character = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            character.name = $"KCC Stress Character {index + 1:000}";
            character.transform.SetParent(parent);
            character.transform.position = position;

            KCCStressTestController controller = character.AddComponent<KCCStressTestController>();
            KinematicCharacterMotor motor = character.AddComponent<KinematicCharacterMotor>();
            controller.Motor = motor;
            controller.PhaseOffset = index * 2.39996323f;
            controller.Speed = 2f;
            controller.TurnRate = 0.8f;
            motor.CharacterController = controller;
        }

        private static void CreateMovingPlatform(Transform parent)
        {
            GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = "KCC Stress Moving Platform";
            platform.transform.SetParent(parent);
            platform.transform.position = new Vector3(40f, 0.5f, 0f);
            platform.transform.localScale = new Vector3(5f, 0.5f, 5f);

            platform.AddComponent<Rigidbody>();
            KCCStressTestMoverController moverController = platform.AddComponent<KCCStressTestMoverController>();
            PhysicsMover mover = platform.AddComponent<PhysicsMover>();
            mover.MoverController = moverController;
            mover.MoveWithPhysics = true;
        }

        private static void CreateCollisionCourse(Transform parent)
        {
            for (int i = 0; i < 8; i++)
            {
                float height = 0.25f + i * 0.2f;
                GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.name = $"KCC Stress Step {i + 1:00}";
                step.transform.SetParent(parent);
                step.transform.position = new Vector3(-15f + i * 1.1f, height * 0.5f, 12f);
                step.transform.localScale = new Vector3(1.1f, height, 3f);
            }

            GameObject slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slope.name = "KCC Stress Slope";
            slope.transform.SetParent(parent);
            slope.transform.position = new Vector3(15f, 0.8f, 12f);
            slope.transform.localScale = new Vector3(5f, 0.4f, 8f);
            slope.transform.rotation = Quaternion.Euler(15f, 0f, 0f);

            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "KCC Stress Wall";
            wall.transform.SetParent(parent);
            wall.transform.position = new Vector3(0f, 1.5f, 20f);
            wall.transform.localScale = new Vector3(15f, 3f, 0.5f);
        }
    }
}
