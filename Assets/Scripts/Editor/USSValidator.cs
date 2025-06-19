using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public class USSValidator : EditorWindow
{
    private Vector2 scrollPosition;
    private List<USSIssue> issues = new List<USSIssue>();
    private bool isValidating = false;
    private string[] unsupportedProperties = new string[] {
        "border:", 
        "border-radius:", 
        "box-shadow:",
        "text-shadow:",
        "filter:",
        "backdrop-filter:",
        "transform:"
    };

    [MenuItem("Tools/UI Toolkit/USS Validator")]
    public static void ShowWindow()
    {
        USSValidator window = GetWindow<USSValidator>("USS Validator");
        window.minSize = new Vector2(450, 300);
    }

    private void OnGUI()
    {
        GUILayout.Label("Unity UI Toolkit USS 유효성 검사", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        GUILayout.Label("지원되지 않는 CSS 속성을 검사합니다.", EditorStyles.helpBox);
        EditorGUILayout.Space();

        if (GUILayout.Button("USS 파일 검사하기", GUILayout.Height(30)))
        {
            isValidating = true;
            ValidateUSSFiles();
            isValidating = false;
        }

        EditorGUILayout.Space();

        if (issues.Count > 0)
        {
            GUILayout.Label($"발견된 문제: {issues.Count}개", EditorStyles.boldLabel);
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            foreach (var issue in issues)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                EditorGUILayout.LabelField("파일:", issue.filePath);
                EditorGUILayout.LabelField("라인:", issue.lineNumber.ToString());
                EditorGUILayout.LabelField("문제:", issue.description);

                if (GUILayout.Button("파일 열기"))
                {
                    AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<Object>(issue.filePath), issue.lineNumber);
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space();
            }

            EditorGUILayout.EndScrollView();
        }
        else if (!isValidating)
        {
            if (Event.current.type == EventType.Repaint)
            {
                GUIStyle style = new GUIStyle(EditorStyles.label);
                style.alignment = TextAnchor.MiddleCenter;
                style.fontSize = 14;

                Rect rect = GUILayoutUtility.GetRect(position.width, 50);
                style.Draw(rect, "문제가 발견되지 않았습니다.", false, false, false, false);
            }
            else
            {
                GUILayoutUtility.GetRect(position.width, 50);
            }
        }
    }

    private void ValidateUSSFiles()
    {
        issues.Clear();
        string[] ussFiles = Directory.GetFiles(Application.dataPath, "*.uss", SearchOption.AllDirectories);

        foreach (string filePath in ussFiles)
        {
            string relativePath = "Assets" + filePath.Substring(Application.dataPath.Length);
            string[] lines = File.ReadAllLines(filePath);

            for (int i = 0; i < lines.Length; i++)
            {
                // 지원되지 않는 CSS 속성 검사
                foreach (string property in unsupportedProperties)
                {
                    if (lines[i].Contains(property) && !IsCommentLine(lines[i]))
                    {
                        issues.Add(new USSIssue
                        {
                            filePath = relativePath,
                            lineNumber = i + 1,
                            description = $"지원되지 않는 CSS 속성: '{property.TrimEnd(':')}'"
                        });
                    }
                }

                // 소수점 픽셀 값 검사
                if (!IsCommentLine(lines[i]) && 
                    (lines[i].Contains("px") || 
                     lines[i].Contains("width") || 
                     lines[i].Contains("height") || 
                     lines[i].Contains("margin") || 
                     lines[i].Contains("padding")))
                {
                    // 소수점 픽셀 값 패턴: 숫자.숫자px 또는 소수점 퍼센트 값
                    if (System.Text.RegularExpressions.Regex.IsMatch(lines[i], @"\d+\.\d+px") ||
                        System.Text.RegularExpressions.Regex.IsMatch(lines[i], @"\d+\.\d+%"))
                    {
                        issues.Add(new USSIssue
                        {
                            filePath = relativePath,
                            lineNumber = i + 1,
                            description = "소수점 픽셀/퍼센트 값 - 다른 플랫폼에서 일관되지 않게 렌더링될 수 있습니다"
                        });
                    }
                }
            }
        }
    }

    private bool IsCommentLine(string line)
    {
        string trimmedLine = line.Trim();
        return trimmedLine.StartsWith("/*") || trimmedLine.StartsWith("*") || trimmedLine.StartsWith("//");
    }

    private class USSIssue
    {
        public string filePath;
        public int lineNumber;
        public string description;
    }
}
