using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TorreDeGambiarra.Editor
{
    public static class BuildTorre
    {
        [MenuItem("Torre de Gambiarra/Gerar WebGL")]
        public static void BuildWeb()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Debug.LogError("Instale o módulo Web Build Support no Unity Hub.");
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL
                && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Debug.LogError("O Unity não conseguiu ativar a plataforma Web.");
                return;
            }

            PlayerSettings.productName = "Torre de Gambiarra";
            PlayerSettings.companyName = "Projeto A3";
            PlayerSettings.bundleVersion = "1.4.0";
            PlayerSettings.runInBackground = false;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.WebGL.template = "PROJECT:Torre";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            IncludeInterfaceShaders();
            string destination = Path.GetFullPath("Build/WebGL");
            Directory.CreateDirectory(destination);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                target = BuildTarget.WebGL,
                locationPathName = destination,
                scenes = new[] { "Assets/Scenes/Torre.unity" },
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new UnityEditor.Build.BuildFailedException("A build WebGL falhou. Veja o Console do Unity.");

            Debug.Log("Build WebGL pronta em " + destination + ". Total: " + report.summary.totalSize + " bytes.");
        }

        private static void IncludeInterfaceShaders()
        {
            // A cena de entrada não contém UI serializada. Os componentes são criados em runtime.
            Object settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
            var serialized = new SerializedObject(settings);
            SerializedProperty shaders = serialized.FindProperty("m_AlwaysIncludedShaders");
            foreach (string name in new[] { "UI/Default", "UI/Default Font" })
            {
                Shader shader = Shader.Find(name);
                if (shader == null)
                    continue;
                bool found = false;
                for (int index = 0; index < shaders.arraySize; index++)
                    found |= shaders.GetArrayElementAtIndex(index).objectReferenceValue == shader;
                if (!found)
                {
                    int index = shaders.arraySize;
                    shaders.arraySize = index + 1;
                    shaders.GetArrayElementAtIndex(index).objectReferenceValue = shader;
                }
            }
            if (serialized.ApplyModifiedPropertiesWithoutUndo())
                AssetDatabase.SaveAssets();
        }
    }
}


