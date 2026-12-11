// 파일명: DynamicCompiler.cs (수정된 버전)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using UnityEngine;

public static class DynamicCompiler
{
    /// <summary>
    /// 디코딩된 C# 스크립트들을 컴파일하여 MonoBehaviour 타입 배열을 반환합니다.
    /// </summary>
    /// <param name="decodedScripts">Key: 파일명, Value: 디코딩된 C# 코드</param>
    /// <returns>컴파일된 MonoBehaviour 타입 배열. 실패 시 null을 반환합니다.</returns>
    public static Type[] CompileScriptsToTypes(Dictionary<string, string> decodedScripts)
    {
        try
        {
            var syntaxTrees = new List<SyntaxTree>();
            foreach (var kvp in decodedScripts)
            {
                // 참고: PreprocessScriptCode 같은 전처리 로직이 필요하다면 여기서 호출 가능
                var tree = CSharpSyntaxTree.ParseText(kvp.Value, new CSharpParseOptions(LanguageVersion.Latest), path: kvp.Key);
                syntaxTrees.Add(tree);
            }

            return CompileToAssembly(syntaxTrees);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DynamicCompiler] 컴파일 과정에서 예외 발생: {ex.Message}");
            return null;
        }
    }
    
    /// <summary>
    /// SyntaxTree 리스트를 받아 실제 어셈블리로 컴파일합니다.
    /// </summary>
    private static Type[] CompileToAssembly(List<SyntaxTree> trees)
    {
        // 1. 현재 AppDomain에 로드된 모든 어셈블리에서 참조를 수집합니다.
        var loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
            .Distinct()
            .ToList();

        var references = loadedAssemblies
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToList();

        // 2. Unity 런타임에 필수적인 어셈블리들을 명시적으로 추가하여 안정성을 높입니다.
        AddAssemblyReferenceByName("Assembly-CSharp", references);
        AddAssemblyReferenceByName("UnityEngine.CoreModule", references);
        AddAssemblyReferenceByName("Unity.InputSystem", references);
        AddAssemblyReferenceByName("TriLibCore", references); // TriLib API를 사용할 수 있으므로 추가

        // 3. Roslyn 컴파일 옵션 설정 및 컴파일 실행
        var compilation = CSharpCompilation.Create(
            assemblyName: "DynamicRoomScripts_" + Guid.NewGuid().ToString("N"),
            syntaxTrees: trees.ToArray(),
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );

        // 4. 컴파일 결과를 메모리 스트림에 생성 (Emit)
        using (var ms = new MemoryStream())
        {
            EmitResult result = compilation.Emit(ms);

            if (!result.Success)
            {
                // 컴파일 오류가 있으면 모든 Diagnostic 메시지를 모아서 예외로 던집니다.
                var errors = string.Join("\n", result.Diagnostics
                    .Where(d => d.Severity == DiagnosticSeverity.Error)
                    .Select(d => $"[컴파일 오류] {d.Location.GetLineSpan().Path}({d.Location.GetLineSpan().StartLinePosition.Line + 1}): {d.GetMessage()}"));
                throw new InvalidOperationException(errors);
            }

            ms.Seek(0, SeekOrigin.Begin);
            var assembly = Assembly.Load(ms.ToArray());

            // 5. 컴파일된 어셈블리에서 MonoBehaviour를 상속한 타입만 골라서 반환합니다.
            return assembly.GetTypes()
                .Where(t => typeof(MonoBehaviour).IsAssignableFrom(t))
                .ToArray();
        }
    }
    
    /// <summary>
    /// 어셈블리 이름으로 참조를 찾아 리스트에 추가하는 헬퍼 메서드
    /// </summary>
    private static void AddAssemblyReferenceByName(string assemblyName, List<MetadataReference> references)
    {
        try
        {
            var assembly = AppDomain.CurrentDomain.GetAssemblies().SingleOrDefault(a => a.GetName().Name == assemblyName);
            if (assembly != null && !string.IsNullOrEmpty(assembly.Location))
            {
                // 중복 추가 방지
                if (!references.OfType<PortableExecutableReference>().Any(r => Path.GetFileName(r.FilePath) == Path.GetFileName(assembly.Location)))
                {
                    references.Add(MetadataReference.CreateFromFile(assembly.Location));
                }
            }
            else
            {
                Debug.LogWarning($"[DynamicCompiler] 필수 참조 어셈블리를 찾지 못했습니다: {assemblyName}");
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[DynamicCompiler] 참조 어셈블리 '{assemblyName}'를 추가하는 중 오류 발생: {e.Message}");
        }
    }
    
    /// <summary>
    /// 스크립트들을 비동기적으로 컴파일하고 MonoBehaviour 타입 배열을 반환합니다.
    /// </summary>
    public static async Task<Type[]> CompileAsync(Dictionary<string, string> encodedScripts)
    {
        // 1. 디코딩 및 전처리
        var syntaxTrees = CreateSyntaxTreesFromScripts(encodedScripts);

        // 2. RuntimeCompiler를 별도 스레드에서 실행하여 UI 멈춤 방지
        CompilationResult compilationResult = await Task.Run(() => 
            RuntimeCompiler.CompileScriptsTogether(syntaxTrees)
        );

        // 3. 컴파일 결과 처리
        LogDiagnostics(compilationResult.Diagnostics);

        if (!compilationResult.Success)
        {
            Debug.LogError("🛑 스크립트 컴파일에 실패했습니다. 상세 내용은 위 로그를 확인하세요.");
            return null; // 실패 시 null 반환
        }

        Debug.Log("✅ 스크립트 컴파일 성공!");
        
        // 4. 성공 시 MonoBehaviour를 상속하는 타입만 추출하여 반환
        return compilationResult.CompiledAssembly.GetTypes()
            .Where(t => typeof(MonoBehaviour).IsAssignableFrom(t))
            .ToArray();
    }

    /// <summary>
    /// 인코딩된 스크립트 딕셔너리로부터 SyntaxTree 리스트를 생성합니다.
    /// </summary>
    private static List<SyntaxTree> CreateSyntaxTreesFromScripts(Dictionary<string, string> encodedScripts)
    {
        var syntaxTrees = new List<SyntaxTree>();
        foreach (var kvp in encodedScripts)
        {
            string decodedCode = DecodeBase64(kvp.Value);
            // string preprocessedCode = PreprocessScriptCode(decodedCode); // 필요시 전처리
            
            var tree = CSharpSyntaxTree.ParseText(
                decodedCode, 
                new CSharpParseOptions(LanguageVersion.Latest), 
                path: kvp.Key
            );
            syntaxTrees.Add(tree);
        }
        return syntaxTrees;
    }

    /// <summary>
    /// 컴파일 결과를 바탕으로 에러와 경고를 로그로 출력합니다.
    /// </summary>
    private static void LogDiagnostics(List<Diagnostic> diagnostics)
    {
        if (diagnostics == null || diagnostics.Count == 0) return;

        foreach (var diagnostic in diagnostics)
        {
            // 예: "MyScript.cs(10,5): error CS0103: The name 'myVar' does not exist in the current context"
            string logMessage = $"{diagnostic.Location.GetLineSpan().Path}({diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1},{diagnostic.Location.GetLineSpan().StartLinePosition.Character + 1}): {diagnostic.Severity.ToString().ToLower()} {diagnostic.Id}: {diagnostic.GetMessage()}";

            switch (diagnostic.Severity)
            {
                case DiagnosticSeverity.Error:
                    Debug.LogError(logMessage);
                    break;
                case DiagnosticSeverity.Warning:
                    Debug.LogWarning(logMessage);
                    break;
            }
        }
    }
    
    // --- Helper Methods (Base64 디코딩 등) ---
    public static string DecodeBase64(string base64String)
    {
        if (!IsBase64String(base64String)) return base64String;
        try
        {
            byte[] bytes = Convert.FromBase64String(base64String);
            return Encoding.UTF8.GetString(bytes);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DynamicCompiler] Base64 디코딩 실패: {ex.Message}");
            return string.Empty;
        }
    }

    private static bool IsBase64String(string str)
    {
         if (string.IsNullOrWhiteSpace(str)) return false;
         return Regex.IsMatch(str, @"^[A-Za-z0-9+/]*={0,2}$") && str.Length % 4 == 0;
    }
    
    /// <summary>
    /// 스크립트 코드 내의 Debug.Log 호출을 ToastManager.Instance.ShowMessage로 변경합니다.
    /// </summary>
    private static string RedirectDebugLogToToast(string originalCode)
    {
        // 정규식을 사용하여 Debug.Log(...) 패턴을 찾습니다.
        // 세미콜론(;)까지 포함하여 한 줄 전체를 확실하게 찾도록 수정
        string pattern = @"Debug\.Log\((.*?)\);";
    
        // 찾은 패턴을 ToastManager 호출로 바꿉니다.
        // string.Format을 사용하여 다양한 타입의 인자를 문자열로 안전하게 변환합니다.
        string replacement = @"ToastManager.Instance.ShowMessage(string.Format(""{0}"", $1));";
    
        return Regex.Replace(originalCode, pattern, replacement);
    }

    /// <summary>
    /// 스크립트를 컴파일하기 전에 Debug.Log를 리디렉션하는 새로운 진입점 메서드
    /// </summary>
    public static Type[] CompileScriptsWithToastRedirect(Dictionary<string, string> decodedScripts)
    {
        var modifiedScripts = new Dictionary<string, string>();
        foreach (var kvp in decodedScripts)
        {
            // 컴파일하기 전에 코드 내용을 변경합니다.
            modifiedScripts[kvp.Key] = RedirectDebugLogToToast(kvp.Value);
        }
    
        // 수정된 코드로 컴파일을 진행합니다.
        return CompileScriptsToTypes(modifiedScripts);
    }
}