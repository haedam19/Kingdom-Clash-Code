using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class ShieldEffectAnimator : MonoBehaviour
{
    public float frequency = 1.0f;
    [Range(0, 1)] public float pulseMin = 0.2f;
    [Range(0, 1)] public float pulseMax = 0.4f;

    Transform root;
    Vector3 offset = Vector3.zero;
    float scale = 1.0f;
    bool bRootSet = false; // root을 한 번이라도 설정했다면 true

    SpriteRenderer sr;
    MaterialPropertyBlock mpb;
    int maxAlphaID;

    // Start is called before the first frame update
    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        mpb = new MaterialPropertyBlock();
        maxAlphaID = Shader.PropertyToID("_MaxAlpha");
    }

    void Update()
    {
        // root이 null인데 이 값이 true면 root가 파괴되었다는 의미
        if(bRootSet && !root)
        {
           Destroy(gameObject);
           return;
        }

        if (root)
            transform.position = root.position + offset;
        // 주기적 투명도 변화 애니메이션 
        float t = 0.5f + 0.5f * Mathf.Cos(Time.time * Mathf.PI * 2f * frequency);
        float a = Mathf.Lerp(pulseMin, pulseMax, t);
        Apply(a);
    }

    public void Apply(float a)
    {
        sr.GetPropertyBlock(mpb);
        mpb.SetFloat(maxAlphaID, a);
        sr.SetPropertyBlock(mpb);
    }

    /// <summary>
    /// 음수 스케일 적용시 제대로 표시되지 않기 때문에 유닛의 자식오브젝트로 부착하지 않고,
    /// transform 계산을 통해 유닛을 직접 따라다니도록 구현
    /// </summary>
    public void SetTransformProperties(Transform root, Vector3 offset, float scale)
    {
        if(root)
        {
            this.root = root;
            bRootSet = true;
        } 
        this.offset = offset;
        this.scale = scale;
        transform.localScale = new Vector3(scale, scale, 1.0f);
    }
}
