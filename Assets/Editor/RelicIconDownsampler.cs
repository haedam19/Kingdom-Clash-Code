using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// TargetFolder 안에 들어오는 렐릭 아이콘을 임포트 시점에
/// 자동으로 TargetSize(32x32) 로 nearest 다운샘플한다.
///
/// 렐릭 아이콘이 1도트 당 5px (총 160x160)로 제작되어 있으므로
/// 1도트를 1px로 맞춘다.
///
/// 반드시 Editor 폴더 안에 둘 것. 예: Assets/Editor/RelicIconDownsampler.cs
/// </summary>
public class RelicIconDownsampler : AssetPostprocessor
{
    // ─────────── 설정 ───────────

    /// <summary>
    /// 이 경로를 포함하는 애셋에만 적용된다.
    ///
    /// 반드시 끝에 슬래시를 붙일 것. 없으면 Contains 특성상
    /// RelicIcons/, RelicIcon_WIP/ 처럼 이름이 같은 문자열로 시작하는
    /// 형제 폴더까지 전부 걸려든다.
    /// 대소문자도 구분하므로 실제 폴더명과 정확히 일치시킬 것.
    /// </summary>
    const string TargetFolder = "Assets/Resources/Sprites/RelicIcon/";

    /// <summary>최종 논리 해상도. 석판의 슬롯 안쪽 크기와 같아야 한다.</summary>
    const int TargetSize = 32;

    /// <summary>
    /// 다운샘플을 적용할 원본 크기 목록. 여기 없는 크기는 손대지 않고 그대로 둔다.
    ///
    /// 정수배라고 무조건 변환하면 위험하다. 예를 들어 64x64 임시 애셋은
    /// 32의 2배라서 자동으로 절반 축소돼 버리는데, 그게 진짜 64도트로 그린
    /// 그림이라면 아무 경고 없이 해상도가 반토막 난다.
    /// 그래서 '실제로 5배로 구워서 넘어오는 크기'만 명시적으로 적어둔다.
    /// </summary>
    static readonly int[] AllowedSourceSizes = { 160 };   // 32도트 x 5배

    /// <summary>이 값 이하의 알파는 '투명'으로 간주.</summary>
    const byte AlphaCutoff = 8;

    // 로직을 수정하면 이 숫자를 올려야 유니티가 전체를 다시 임포트한다.
    public override uint GetVersion() => 1;

    bool IsTarget =>
        assetPath.Replace('\\', '/').Contains(TargetFolder);

    // ─────────── 임포트 설정 강제 ───────────

    void OnPreprocessTexture()
    {
        if (!IsTarget) return;

        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 1f;                        // 1 unit = 1 도트
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.alphaIsTransparency = true;
        ti.sRGBTexture = true;

        // 다운샘플 전 원본이 유니티 쪽에서 먼저 줄어들면 안 되므로 크게 열어둔다
        ti.maxTextureSize = 4096;
        ti.textureCompression = TextureImporterCompression.Uncompressed;

        var s = ti.GetDefaultPlatformTextureSettings();
        s.maxTextureSize = 4096;
        s.textureCompression = TextureImporterCompression.Uncompressed;
        s.format = TextureImporterFormat.RGBA32;
        ti.SetPlatformTextureSettings(s);
    }

    // ─────────── 실제 다운샘플 ───────────

    void OnPostprocessTexture(Texture2D tex)
    {
        if (!IsTarget) return;

        int w = tex.width, h = tex.height;

        if (w == TargetSize && h == TargetSize) return;   // 이미 맞음

        if (w != h)
        {
            Debug.LogWarning($"[RelicIcon] 정사각형이 아니라 건너뜀: {assetPath} ({w}x{h})");
            return;
        }

        if (System.Array.IndexOf(AllowedSourceSizes, w) < 0)
        {
            // 임시/테스트 애셋일 가능성이 높다. 건드리지 않고 원래 크기 그대로 둔다.
            Debug.Log(
                $"[RelicIcon] 변환 대상 크기가 아니라 원본 유지: {assetPath} ({w}x{h}). " +
                $"다운샘플이 필요하면 AllowedSourceSizes 에 {w} 를 추가할 것.");
            return;
        }

        int f = w / TargetSize;                            // 블록 한 변 (160 → 5)
        var src = tex.GetPixels32();                       // 원점: 좌하단
        var dst = new Color32[TargetSize * TargetSize];
        var counts = new Dictionary<uint, int>(f * f);

        for (int y = 0; y < TargetSize; y++)
        {
            for (int x = 0; x < TargetSize; x++)
            {
                counts.Clear();
                int transparent = 0;

                // 블록 중앙 픽셀 — 동표일 때 우선권을 준다
                uint centerKey = Pack(src[(y * f + f / 2) * w + (x * f + f / 2)]);

                for (int by = 0; by < f; by++)
                {
                    for (int bx = 0; bx < f; bx++)
                    {
                        var c = src[(y * f + by) * w + (x * f + bx)];

                        if (c.a <= AlphaCutoff) { transparent++; continue; }

                        uint k = Pack(c);
                        counts.TryGetValue(k, out int n);
                        counts[k] = n + 1;
                    }
                }

                // 블록 절반 이상이 투명하거나 불투명 픽셀이 아예 없으면 투명 처리
                if (counts.Count == 0 || transparent * 2 > f * f)
                {
                    dst[y * TargetSize + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                // 최빈색 선택 (동표면 블록 중앙색)
                uint best = 0;
                int bestCount = -1;
                foreach (var kv in counts)
                {
                    bool win = kv.Value > bestCount ||
                               (kv.Value == bestCount && kv.Key == centerKey);
                    if (win) { best = kv.Key; bestCount = kv.Value; }
                }

                dst[y * TargetSize + x] = Unpack(best);
            }
        }

#if UNITY_2021_2_OR_NEWER
        tex.Reinitialize(TargetSize, TargetSize);
#else
        tex.Resize(TargetSize, TargetSize);
#endif
        tex.SetPixels32(dst);
        tex.Apply(false, false);
    }

    static uint Pack(Color32 c) =>
        (uint)c.r | ((uint)c.g << 8) | ((uint)c.b << 16) | ((uint)c.a << 24);

    static Color32 Unpack(uint k) => new Color32(
        (byte)(k & 0xFF), (byte)((k >> 8) & 0xFF),
        (byte)((k >> 16) & 0xFF), (byte)((k >> 24) & 0xFF));

    // ─────────── 수동 재임포트 ───────────

    [MenuItem("Tools/Relic Icons/Reimport All")]
    static void ReimportAll()
    {
        var guids = AssetDatabase.FindAssets("t:Texture2D");
        int n = 0;

        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.Replace('\\', '/').Contains(TargetFolder)) continue;

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            n++;
        }

        Debug.Log($"[RelicIcon] {n}개 아이콘을 {TargetSize}x{TargetSize}로 다시 임포트했다.");
    }
}