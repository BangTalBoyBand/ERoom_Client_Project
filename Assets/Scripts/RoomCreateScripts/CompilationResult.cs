using System.Collections.Generic;
using System.Reflection;
using Microsoft.CodeAnalysis;

public class CompilationResult
{
    public bool Success { get; set; }
    public Assembly CompiledAssembly { get; set; }

    // ← 여기를 추가합니다.
    // 컴파일 중 발생한 Error/Warning 진단 정보를 보관할 List<Diagnostic>
    public List<Diagnostic> Diagnostics { get; set; }
}

