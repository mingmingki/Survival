using System.IO;
using UnityEditor;
using UnityEngine;

namespace Survival.EditorTools
{
    /// <summary>
    /// Runs once when the project opens in Unity: names the physics layers, creates the two
    /// base materials the game copies at runtime (so phone builds include the right shaders),
    /// and sets landscape orientation. Also adds a "Survival" menu.
    /// </summary>
    [InitializeOnLoad]
    public static class SurvivalProjectSetup
    {
        const string MatFolder = "Assets/Survival/Resources/SurvivalMaterials";

        static SurvivalProjectSetup()
        {
            EditorApplication.delayCall += () => Apply(false);
        }

        [MenuItem("Survival/프로젝트 설정 다시 적용")]
        static void ApplyMenu() => Apply(true);

        static void Apply(bool verbose)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            NameLayers();
            CreateMaterials();
            if (PlayerSettings.productName != "서바이벌" && (verbose || PlayerSettings.productName == "Survival" || PlayerSettings.productName.StartsWith("New Unity Project") || PlayerSettings.productName.StartsWith("My project")))
                PlayerSettings.productName = "서바이벌";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            if (verbose) Debug.Log("[Survival] 프로젝트 설정을 적용했어요.");
        }

        static void NameLayers()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var layers = so.FindProperty("layers");
            if (layers == null) return;
            bool changed = false;
            for (int i = 0; i < Layers.CustomNames.Length; i++)
            {
                var p = layers.GetArrayElementAtIndex(Layers.FirstCustom + i);
                if (string.IsNullOrEmpty(p.stringValue))
                {
                    p.stringValue = Layers.CustomNames[i];
                    changed = true;
                }
                else if (p.stringValue != Layers.CustomNames[i])
                {
                    Debug.LogWarning($"[Survival] 레이어 {Layers.FirstCustom + i}번이 이미 '{p.stringValue}'로 쓰이고 있어요. 게임은 이 번호를 '{Layers.CustomNames[i]}' 용도로 씁니다.");
                }
            }
            if (changed) so.ApplyModifiedProperties();
        }

        static void CreateMaterials()
        {
            if (!Directory.Exists(MatFolder)) Directory.CreateDirectory(MatFolder);
            var lit = MatFolder + "/SurvivalLit.mat";
            var transparent = MatFolder + "/SurvivalTransparent.mat";
            bool created = false;
            if (AssetDatabase.LoadAssetAtPath<Material>(lit) == null)
            {
                var m = new Material(MaterialLibrary.FindLitShader());
                AssetDatabase.CreateAsset(m, lit);
                created = true;
            }
            if (AssetDatabase.LoadAssetAtPath<Material>(transparent) == null)
            {
                var m = new Material(MaterialLibrary.FindLitShader());
                MaterialLibrary.MakeTransparent(m);
                AssetDatabase.CreateAsset(m, transparent);
                created = true;
            }
            if (created)
            {
                AssetDatabase.SaveAssets();
                Debug.Log("[Survival] 기본 재질을 만들었어요: " + MatFolder);
            }
        }

        [MenuItem("Survival/세이브 폴더 열기")]
        static void OpenSaveFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath + "/");

        [MenuItem("Survival/세이브 지우기")]
        static void DeleteSave()
        {
            if (EditorUtility.DisplayDialog("세이브 지우기", "저장된 게임을 지울까요?", "지우기", "취소"))
            {
                SaveSystem.Delete();
                Debug.Log("[Survival] 세이브를 지웠어요.");
            }
        }
    }
}
