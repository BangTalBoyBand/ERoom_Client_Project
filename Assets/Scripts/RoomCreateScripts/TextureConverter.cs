using System;
using UnityEngine;

/// <summary>
/// Texture2D와 Base64 문자열 간의 변환을 도와주는 헬퍼 클래스입니다.
/// </summary>
public static class TextureConverter
{
    /// <summary>
    /// Texture2D를 Base64로 인코딩된 문자열로 변환합니다.
    /// PNG 형식으로 압축됩니다.
    /// </summary>
    /// <param name="texture">변환할 Texture2D</param>
    /// <returns>Base64 문자열. 변환 실패 시 null을 반환합니다.</returns>
    public static string Texture2DToBase64(Texture2D texture)
    {
        if (texture == null)
        {
            Debug.LogError("변환할 텍스처가 null입니다.");
            return null;
        }

        try
        {
            // 1. Texture2D를 PNG 형식의 byte 배열로 변환합니다.
            byte[] imageData = texture.EncodeToPNG();
            
            // 2. byte 배열을 Base64 문자열로 인코딩합니다.
            return Convert.ToBase64String(imageData);
        }
        catch (UnityException e)
        {
            // Read/Write 설정이 안된 경우 등 Unity 관련 예외 처리
            Debug.LogError($"텍스처를 PNG로 인코딩하는 데 실패했습니다. 텍스처의 'Read/Write' 설정이 활성화되어 있는지 확인하세요. 오류: {e.Message}");
            return null;
        }
        catch (Exception e)
        {
            Debug.LogError($"Base64 인코딩 중 알 수 없는 오류 발생: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// Base64로 인코딩된 문자열을 Texture2D로 디코딩합니다.
    /// </summary>
    /// <param name="base64String">디코딩할 Base64 문자열</param>
    /// <returns>생성된 Texture2D. 변환 실패 시 null을 반환합니다.</returns>
    public static Texture2D Base64ToTexture2D(string base64String)
    {
        if (string.IsNullOrEmpty(base64String))
        {
            Debug.LogError("디코딩할 Base64 문자열이 비어있습니다.");
            return null;
        }

        try
        {
            // 1. Base64 문자열을 byte 배열로 디코딩합니다.
            byte[] imageData = Convert.FromBase64String(base64String);

            // 2. byte 배열을 Texture2D로 로드합니다.
            // LoadImage는 이미지 크기를 자동으로 감지하고 텍스처 크기를 조절합니다.
            Texture2D texture = new Texture2D(2, 2); 
            if (texture.LoadImage(imageData))
            {
                return texture;
            }
            else
            {
                Debug.LogError("이미지 데이터로부터 텍스처를 로드하는 데 실패했습니다. 데이터가 유효한 이미지 형식이 맞는지 확인하세요.");
                return null;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Base64 디코딩 또는 텍스처 생성 중 오류 발생: {e.Message}");
            return null;
        }
    }
}