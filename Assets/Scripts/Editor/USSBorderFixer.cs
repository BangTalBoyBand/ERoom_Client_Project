using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    /// <summary>
    /// border-style 속성을 프로젝트에서 제거하는 에디터 도구
    /// </summary>
    public class USSBorderFixer : EditorWindow
    {
        [MenuItem("Tools/UI Toolkit/USS Border Style Fixer")]
        public static void ShowWindow()
        {
            GetWindow<USSBorderFixer>("USS Border Fixer");
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("USS 파일에서 border-style 속성 제거", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Unity UI Toolkit은 border-style 속성을 지원하지 않습니다.\n이 도구는 프로젝트의 모든 USS 파일에서 border-style 속성을 찾아 제거합니다.", MessageType.Info);
            EditorGUILayout.Space();

            if (GUILayout.Button("모든 USS 파일 검사 및 수정"))
            {
                int count = FixAllUSSFiles();
                EditorUtility.DisplayDialog("완료", $"{count}개의 border-style 속성을 제거했습니다.", "확인");
            }
        }

        private int FixAllUSSFiles()
        {
            int count = 0;
            string[] ussFiles = Directory.GetFiles(Application.dataPath, "*.uss", SearchOption.AllDirectories);

            foreach (string filePath in ussFiles)
            {
                string content = File.ReadAllText(filePath);
                string newContent = Regex.Replace(content, @"border-style\s*:\s*[^;\n\r]+;", "");

                if (content != newContent)
                {
                    File.WriteAllText(filePath, newContent);
                    count++;
                    Debug.Log($"Fixed: {filePath}");
                }
            }

            AssetDatabase.Refresh();
            return count;
        }
    }
}
