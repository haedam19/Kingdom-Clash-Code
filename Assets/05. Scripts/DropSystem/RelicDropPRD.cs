using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


/// <summary>
/// 렐릭 드롭 확률 보정을 위한 Pseudo-Random Distribution 유틸 클래스.
/// DOTA2의 PRD를 참고하여 구현.
/// 몹마다 드롭 확률이 다른 점을 고려해,
/// 실패한 몹의 기본 드롭 확률을 누적하여 확률 보정에 활용.
/// 게임 전체의 기대 드롭량을 기준으로 파라미터를 설정함.
/// </summary>
public static class RelicDropPRD
{
    // Parameter Search Settings
    const double ExpectedDropRelativeTolerance = 0.05;
    const int SampleCount = 20;
    const int RandomSeed = 42;
    const int SearchSteps = 100;
    const int FirstSearchStep = 5;
    const int LastSearchStep = 95;

    // Probability Parameters
    const float BaseRateRecoveryThreshold = 0.5f; // 설정된 기본 확률회복에 필요한 누적 기준값
    static float a; // 초기 배수
    static float k; // 보정 강도
    static float s; // 실패한 기본 드롭 확률 누적합

    /// <summary>게임 내 모든 몹의 드롭 확률 데이터로부터 파라미터 값을 초기화</summary>
    /// <param name="dropChances"> 게임에서 스폰되는 모든 몹의 드롭 확률 리스트. 각 행은 하나의 웨이브를 나타냄.</param>
    public static void Init(List<List<float>> dropChances)
    {
        
        s = 0f;
        (a, k) = CalculateParameters(dropChances);
    }

    public static bool CanDrop(float p)
    {
        return RollDrop(p, a, k, ref s, null);
    }

    private static bool RollDrop(float p, float a, float k, ref float failedChance, double? randomValue)
    {
        if (p <= 0f) return false;
        if (p >= 1f) return true;

        float chance = CalculateCorrectedDropProbability(p, a, k, failedChance);
        if (chance >= 1f || (randomValue ?? UnityEngine.Random.value) < chance)
        {
            failedChance = 0f;
            return true;
        }

        failedChance += p;
        return false;
    }

    // ================================================================
    // Private Methods
    // ================================================================

    private static float CalculateCorrectedDropProbability(float p, float a, float k, float s)
    {
        if (p >= 1f) return 1f;
        return Mathf.Clamp01(p * (a + k * s));
    }

    private static (float a, float k) CalculateParameters(List<List<float>> dropChances,
        List<(float a, float k, double expectedDrops, double relativeError)> searchPoints = null)
    {
        double expectedValueSum = 0.0;
        foreach(var waveDropChances in dropChances)
        {
            expectedValueSum += waveDropChances.Sum(p => (double)p);
        }

        if (expectedValueSum <= 0.0) return (1f, 0f);
        List<float[]> samples = GenerateSamples(dropChances);

        var selected = (a: 1f, k: 0f, expectedDrops: 0d, relativeError: double.PositiveInfinity);

        // 오름차순으로 탐색해 허용 오차를 만족하는 가장 작은 a를 선택한다.
        for (int i = FirstSearchStep; i <= LastSearchStep; i++)
        {
            // k 유도 과정: BaseRateRecoveryThreshold가 설정된 기본확률 회복에 필요한 누적 기준값이므로 
            // a + k * BaseRateRecoveryThreshold = 1 (설정값의 1배율)
            // k = (1 - a) / BaseRateRecoveryThreshold
            float candidateA = (float)i / SearchSteps;
            float candidateK = (1f - candidateA) / BaseRateRecoveryThreshold;

            double correctedExpectedValueSum = 0.0;

            foreach (var sample in samples)
            {
                correctedExpectedValueSum += CalculateExpectedDropCount(
                    sample, candidateA, candidateK);
            }

            double averageExpectedValue = correctedExpectedValueSum / samples.Count;
            double relativeError = Math.Abs(averageExpectedValue - expectedValueSum) / expectedValueSum;

            searchPoints?.Add((candidateA, candidateK, averageExpectedValue, relativeError));
            if (relativeError <= ExpectedDropRelativeTolerance && double.IsPositiveInfinity(selected.relativeError))
            {
                selected = (candidateA, candidateK, averageExpectedValue, relativeError);
                if (searchPoints == null) break;
            }
        }

        // a=1이면 확률이 그대로이므로 기대값은 기본 확률의 합이다.
        searchPoints?.Add((1f, 0f, expectedValueSum, 0d));

        if (double.IsPositiveInfinity(selected.relativeError))
        {
            Debug.LogWarning("Parameter search failed. Using default values: a=1, k=0");
            return (1f, 0f);
        }

        Debug.Log(
            $"[RelicDropPRD] Parameters calculated\n" +
            $"a: {selected.a:F4}, k: {selected.k:F4}\n" +
            $"Samples: {samples.Count}\n" +
            $"Original Expected Drops: {expectedValueSum:F4}\n" +
            $"Corrected Expected Drops: {selected.expectedDrops:F4}\n" +
            $"Relative Error: {selected.relativeError:P2}");
        return (selected.a, selected.k);
    }

    private static List<float[]> GenerateSamples(List<List<float>> dropChances)
    {
        var random = new System.Random(RandomSeed);
        var samples = new List<float[]>(SampleCount);

        // 가능한 고유 표본이 부족한 경우 무한 반복 방지
        const int MaxAttempts = SampleCount * 20;

        for (int attempt = 0; attempt < MaxAttempts && samples.Count < SampleCount; attempt++)
        {
            var sample = new List<float>();

            foreach (var waveDropChances in dropChances)
            {
                var shuffledWave = waveDropChances.ToArray();
                Shuffle(shuffledWave, random);
                sample.AddRange(shuffledWave);
            }

            float[] candidate = sample.ToArray();
            bool duplicated = samples.Any(existing => existing.SequenceEqual(candidate));
            if (!duplicated) samples.Add(candidate);
        }

        return samples;
    }

    /// <summary> Fisher-Yates Shuffle. </summary>
    private static void Shuffle<T>(T[] array, System.Random random)
    {
        for (int i = array.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (array[i], array[j]) = (array[j], array[i]);
        }
    }

    private static double CalculateExpectedDropCount(float[] dropChances, float a, float k)
    {
        // 확률이 0이나 1인 경우는 제외하고 계산하는 대신 확정 드롭은 기대 드롭량에 직접 반영
        double expectedDropCount = dropChances.Count(p => p >= 1f);

        float[] probabilities = dropChances.Where(p => p > 0f && p < 1f).ToArray();
        int n = probabilities.Length;

        double[] prefixSum = new double[n + 1];
        for (int i = 0; i < n; i++)
        {
            prefixSum[i + 1] = prefixSum[i] + probabilities[i];
        }

        // dp[j]: 마지막 드롭 성공 위치가 j일 확률
        // j = 0이면 아직 성공 이력이 없는 상태
        double[] dp = new double[n + 1];
        dp[0] = 1.0;

        // 도달 가능성이 남아 있는 가장 오래된 상태
        int firstActiveState = 0;

        for (int i = 0; i < n; i++)
        {
            float p = probabilities[i];

            for (int j = firstActiveState; j <= i; j++)
            {
                if (dp[j] == 0.0) continue;

                float accumulatedProbability = (float)(prefixSum[i] - prefixSum[j]);
                float cp = CalculateCorrectedDropProbability(p, a, k, accumulatedProbability);
                double successProbability = dp[j] * cp;
                dp[i + 1] += successProbability; // 성공
                dp[j] *= 1.0 - cp; // 실패
                expectedDropCount += successProbability; // 성공 확률을 기대 드롭량에 반영
            }

            // 더 이상 도달할 수 없는 오래된 상태 제외
            while (firstActiveState <= i && dp[firstActiveState] == 0.0)
            {
                firstActiveState++;
            }
        }

        return expectedDropCount;
    }
}
