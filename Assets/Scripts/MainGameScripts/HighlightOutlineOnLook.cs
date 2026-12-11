using UnityEngine;

public class HighlightOutlineOnLook : MonoBehaviour
{
    public Camera cam;
    public float maxDistance = 10f;
    public Material outlineMaterial;

    private MeshRenderer currentRenderer = null;
    private bool outlineAdded = false;
    private int originalMaterialCount = 0; // 원래 머티리얼 개수 저장

    void Update()
    {
        MeshRenderer targetRenderer = null;

        if (cam != null)
        {
            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, maxDistance))
            {
                targetRenderer = hit.collider.GetComponent<MeshRenderer>();
            }
        }

        // 하이라이트 해야 할 오브젝트가 바뀌었을 때 기존 하이라이트 제거
        if (currentRenderer != null && currentRenderer != targetRenderer)
        {
            RemoveOutline(currentRenderer);
            currentRenderer = null;
            outlineAdded = false;
        }

        // 새롭게 하이라이트 할 오브젝트면 추가
        if (targetRenderer != null && targetRenderer != currentRenderer)
        {
            AddOutline(targetRenderer);
            currentRenderer = targetRenderer;
            outlineAdded = true;
        }
    }

    void AddOutline(MeshRenderer renderer)
    {
        if (renderer == null) return;

        // 이미 outline이 들어갔는지 체크
        var materials = renderer.sharedMaterials;
        
        // 원래 머티리얼 개수 저장
        originalMaterialCount = materials.Length;
        
        foreach (var mat in materials)
        {
            if (mat == outlineMaterial) return;
        }
        
        Material[] newMats = new Material[materials.Length + 1];
        System.Array.Copy(materials, newMats, materials.Length);
        newMats[materials.Length] = outlineMaterial;
        renderer.sharedMaterials = newMats; // sharedMaterials 사용
        
        // Debug.Log($"아웃라인 추가: {renderer.gameObject.name}, 머티리얼 개수: {newMats.Length}");
    }

    void RemoveOutline(MeshRenderer renderer)
    {
        if (renderer == null) return;
        
        // 예외 상황 체크
        var materials = renderer.sharedMaterials; // sharedMaterials 사용
        if (materials.Length == 0) return;
        
        // 아웃라인 머티리얼이 있는지 확인
        bool hasOutline = false;
        int outlineIndex = -1;
        
        for (int i = 0; i < materials.Length; i++)
        {
            if (materials[i] == outlineMaterial)
            {
                hasOutline = true;
                outlineIndex = i;
                break;
            }
        }
        
        // 아웃라인 머티리얼이 있으면 제거
        if (hasOutline)
        {
            Material[] newMats = new Material[materials.Length - 1];
            int newIndex = 0;
            
            for (int i = 0; i < materials.Length; i++)
            {
                if (i != outlineIndex)
                {
                    newMats[newIndex] = materials[i];
                    newIndex++;
                }
            }
            
            renderer.sharedMaterials = newMats;
            // Debug.Log($"아웃라인 제거: {renderer.gameObject.name}, 남은 머티리얼 개수: {newMats.Length}");
        }
        // 원래 머티리얼 개수보다 많아진 경우 강제로 원래 개수로 복원
        else if (materials.Length > originalMaterialCount && originalMaterialCount > 0)
        {
            Material[] newMats = new Material[originalMaterialCount];
            System.Array.Copy(materials, newMats, originalMaterialCount);
            renderer.sharedMaterials = newMats;
            // Debug.Log($"아웃라인 강제 복원: {renderer.gameObject.name}, 원래 머티리얼 개수: {originalMaterialCount}");
        }
    }

    void OnDisable()
    {
        if (currentRenderer != null)
        {
            RemoveOutline(currentRenderer);
            currentRenderer = null;
            outlineAdded = false;
        }
    }
    
    // 씬 종료 시에도 정리
    void OnDestroy()
    {
        if (currentRenderer != null)
        {
            RemoveOutline(currentRenderer);
        }
    }
}