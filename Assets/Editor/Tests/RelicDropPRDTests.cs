using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = System.Random;

public class RelicDropPRDTests
{
    [TestCase(new float[] { 1f, 0.25f }, 0.75f, 0.50f)]
    [TestCase(new float[] { 1f }, 0.05f, 1.90f)]
    [TestCase(new float[] { 0.10f, 0.10f }, 0.95f, 0.10f)]
    [TestCase(new float[] { 1f, 0.05f, 0.15f, 0f, 0.10f }, 0.75f, 0.50f)]
    public void CalculateParameters_SelectsSmallestAWithinTolerance(
        float[] waveDropChances, float expectedA, float expectedK)
    {
        MethodInfo calculateParameters = typeof(RelicDropPRD).GetMethod(
            "CalculateParameters", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(calculateParameters);

        List<List<float>> dropChances = new List<List<float>>
        {
            new List<float>(waveDropChances)
        };

        (float a, float k) = ((float, float))calculateParameters.Invoke(null, new object[] { dropChances, null });

        Assert.AreEqual(expectedA, a);
        Assert.AreEqual(expectedK, k, 0.000001f);
    }

    [TestCase("Assets/Resources/Json/SpawnRoutines/Editor/spawn_routine_data_compact.json")]
    [TestCase("Assets/Resources/Json/SpawnRoutines/spawn_routine_data_release.json")]
    public void CompareMeanRelicDrops_WithAndWithoutPRD(string spawnRoutineAssetPath)
    {
        const int sampleCount = 1000;
        const int scheduleSeed = 7631;
        const int shuffleSeed = 7632;
        const int dropSeed = 7633;

        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        TextAsset spawnRoutine = AssetDatabase.LoadAssetAtPath<TextAsset>(spawnRoutineAssetPath);
        Assert.IsNotNull(spawnRoutine, spawnRoutineAssetPath);
        List<List<float>> dropChances = LoadWaveDropChances(spawnRoutine.text, scheduleSeed);

        int mobCount = dropChances.Sum(wave => wave.Count);
        Assert.That(mobCount, Is.Positive, "확정된 스폰 루틴에 적이 없습니다.");
        double expectation = dropChances.Sum(wave => wave.Sum(chance => (double)chance));
        (float a, float k) = ((float, float))typeof(RelicDropPRD)
            .GetMethod("CalculateParameters", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { dropChances, null });

        RollPrd rollPrd = (RollPrd)typeof(RelicDropPRD)
            .GetMethod("RollDrop", BindingFlags.Static | BindingFlags.NonPublic)
            .CreateDelegate(typeof(RollPrd));
        Action<float[], Random> shuffle = (Action<float[], Random>)typeof(RelicDropPRD)
            .GetMethod("Shuffle", BindingFlags.Static | BindingFlags.NonPublic)
            .MakeGenericMethod(typeof(float)).CreateDelegate(typeof(Action<float[], Random>));

        Random shuffleRandom = new Random(shuffleSeed);
        Random dropRandom = new Random(dropSeed);
        DropSample[] prd = new DropSample[sampleCount];
        DropSample[] noPrd = new DropSample[sampleCount];
        for (int sampleIndex = 0; sampleIndex < sampleCount; sampleIndex++)
        {
            float failedChance = 0f;
            foreach (List<float> wave in dropChances)
            {
                float[] killOrder = wave.ToArray();
                shuffle(killOrder, shuffleRandom);

                foreach (float chance in killOrder)
                {
                    double roll = dropRandom.NextDouble();
                    prd[sampleIndex].Record(rollPrd(chance, a, k, ref failedChance, roll));
                    noPrd[sampleIndex].Record(roll < chance);
                }
            }
        }

        var report = new
        {
            spawn_routine = spawnRoutineAssetPath,
            mob_count = mobCount,
            expectation,
            sample_count = sampleCount,
            schedule_seed = scheduleSeed,
            shuffle_seed = shuffleSeed,
            drop_seed = dropSeed,
            prd_parameters = new { a, k },
            prd = Summarize(prd),
            no_prd = Summarize(noPrd)
        };
        string outputDirectory = Path.Combine(projectRoot, "Docs", "test");
        Directory.CreateDirectory(outputDirectory);
        string outputPath = Path.Combine(outputDirectory,
            $"relic_drop_comparison_{Path.GetFileNameWithoutExtension(spawnRoutineAssetPath)}.json");
        File.WriteAllText(outputPath, JsonConvert.SerializeObject(report, Formatting.Indented) + Environment.NewLine);
        TestContext.WriteLine($"렐릭 드롭 비교 결과: {outputPath}");
    }

    [TestCase("Assets/Resources/Json/SpawnRoutines/Editor/spawn_routine_data_compact.json")]
    [TestCase("Assets/Resources/Json/SpawnRoutines/spawn_routine_data_release.json")]
    public void ExportParameterSearch_RecordsAllErrors(string spawnRoutineAssetPath)
    {
        const int scheduleSeed = 7631;
        const double errorLimit = 0.05;
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        TextAsset spawnRoutine = AssetDatabase.LoadAssetAtPath<TextAsset>(spawnRoutineAssetPath);
        Assert.IsNotNull(spawnRoutine, spawnRoutineAssetPath);
        List<List<float>> dropChances = LoadWaveDropChances(spawnRoutine.text, scheduleSeed);

        var searchPoints = new List<(float a, float k, double expectedDrops, double relativeError)>();
        (float a, float k) = ((float, float))typeof(RelicDropPRD)
            .GetMethod("CalculateParameters", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { dropChances, searchPoints });

        Assert.That(searchPoints.Select(point => point.a),
            Is.EqualTo(Enumerable.Range(5, 91).Select(step => step / 100f).Append(1f)));
        var baseline = searchPoints[searchPoints.Count - 1];
        Assert.That(baseline.relativeError, Is.Zero);
        var selected = searchPoints.Where(point => point.a < 1f && point.relativeError <= errorLimit)
            .DefaultIfEmpty(baseline)
            .First();
        Assert.That((a, k), Is.EqualTo((selected.a, selected.k)));

        var report = new
        {
            spawn_routine = spawnRoutineAssetPath,
            schedule_seed = scheduleSeed,
            expectation = baseline.expectedDrops,
            relative_error_limit = errorLimit,
            selected_a = a,
            points = searchPoints.Select(point => new
            {
                point.a,
                point.k,
                expected_drops = point.expectedDrops,
                relative_error = point.relativeError
            }).ToArray()
        };
        string outputDirectory = Path.Combine(projectRoot, "Docs", "test");
        Directory.CreateDirectory(outputDirectory);
        string outputPath = Path.Combine(outputDirectory,
            $"relic_drop_parameter_search_{Path.GetFileNameWithoutExtension(spawnRoutineAssetPath)}.json");
        File.WriteAllText(outputPath, JsonConvert.SerializeObject(report, Formatting.Indented) + Environment.NewLine);
        TestContext.WriteLine($"PRD 파라미터 탐색 결과: {outputPath}");
    }

    private static List<List<float>> LoadWaveDropChances(string spawnRoutine, int seed)
    {
        const string scenePath = "Assets/01. Scenes/Included In Build/MainMap v2.1.0.unity";
        const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        Scene mainMap = SceneManager.GetSceneByPath(scenePath);
        bool closeMainMap = !mainMap.isLoaded;
        if (closeMainMap)
            mainMap = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        Scene isolatedScene = default;
        try
        {
            isolatedScene = EditorSceneManager.NewPreviewScene();
            GameObject testObject = new GameObject(nameof(RelicDropPRDTests)) { hideFlags = HideFlags.HideAndDontSave };
            testObject.SetActive(false);
            SceneManager.MoveGameObjectToScene(testObject, isolatedScene);

            // 메인 씬의 직렬화 설정을 복사해서 테스트용 컴포넌트에만 파싱 결과를 쓴다.
            GameObject[] roots = mainMap.GetRootGameObjects();
            UnitAliasCatalog aliases = CopySceneComponent<UnitAliasCatalog>(roots, testObject);
            EnemySpawnManager spawner = CopySceneComponent<EnemySpawnManager>(roots, testObject);
            ObjectPool pool = CopySceneComponent<ObjectPool>(roots, testObject);

            typeof(UnitAliasCatalog).GetMethod("LoadAliases", privateInstance).Invoke(aliases, null);
            typeof(ObjectPool).GetMethod("CacheUnitIds", privateInstance).Invoke(pool, new object[] { aliases });
            string waveFile = (string)typeof(EnemySpawnManager).GetField("waveJsonFileName", privateInstance)
                .GetValue(spawner);
            string wavePath = $"Json/{Path.ChangeExtension(waveFile, null)}";
            TextAsset waveData = Resources.Load<TextAsset>(wavePath);
            Assert.IsNotNull(waveData, wavePath);
            typeof(EnemySpawnManager).GetMethod("ReadWaveJson", privateInstance)
                .Invoke(spawner, new object[] { waveData.text, aliases });

            JObject routine = JObject.Parse(spawnRoutine);
            Random scheduleRandom = new Random(seed);
            object schedule = typeof(EnemySpawnManager).GetMethod("BuildSpawnRoutine", privateInstance)
                .Invoke(spawner, new object[] { routine, scheduleRandom });
            typeof(EnemySpawnManager).GetMethod("ParseTriggeredWaves", privateInstance)
                .Invoke(spawner, new object[] { routine, scheduleRandom });
            return (List<List<float>>)typeof(EnemySpawnManager).GetMethod("BuildRelicDropChances", privateInstance)
                .Invoke(spawner, new object[] { schedule, pool.GetObjectInfoArray() });
        }
        finally
        {
            if (isolatedScene.IsValid())
                EditorSceneManager.ClosePreviewScene(isolatedScene);
            if (closeMainMap)
                EditorSceneManager.CloseScene(mainMap, true);
        }
    }

    private static T CopySceneComponent<T>(GameObject[] roots, GameObject destination) where T : Component
    {
        T source = roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
        T copy = destination.AddComponent<T>();
        EditorUtility.CopySerialized(source, copy);
        return copy;
    }

    private static object Summarize(DropSample[] samples)
    {
        int[] drops = samples.Select(sample => sample.Drops).ToArray();
        int[] longestStreaks = samples.Select(sample => sample.LongestNoDropStreak).ToArray();
        int[] sortedDrops = drops.OrderBy(count => count).ToArray();
        int[] sortedStreaks = longestStreaks.OrderBy(count => count).ToArray();
        double mean = drops.Average();
        double variance = drops.Sum(count => (count - mean) * (count - mean)) / (drops.Length - 1);
        return new
        {
            drops,
            longest_no_drop_streaks = longestStreaks,
            drop_mean = mean,
            drop_stddev = Math.Sqrt(variance),
            drop_p1 = NearestRankPercentile(sortedDrops, 1),
            drop_p5 = NearestRankPercentile(sortedDrops, 5),
            drop_p95 = NearestRankPercentile(sortedDrops, 95),
            drop_p99 = NearestRankPercentile(sortedDrops, 99),
            longest_no_drop_streak_mean = longestStreaks.Average(),
            longest_no_drop_streak_p1 = NearestRankPercentile(sortedStreaks, 1),
            longest_no_drop_streak_p5 = NearestRankPercentile(sortedStreaks, 5),
            longest_no_drop_streak_p95 = NearestRankPercentile(sortedStreaks, 95),
            longest_no_drop_streak_p99 = NearestRankPercentile(sortedStreaks, 99)
        };
    }

    private static int NearestRankPercentile(int[] sortedValues, int percentile)
    {
        int rank = (int)Math.Ceiling(sortedValues.Length * (percentile / 100.0));
        return sortedValues[rank - 1];
    }

    private delegate bool RollPrd(float chance, float a, float k, ref float failedChance, double? roll);

    private struct DropSample
    {
        public int Drops { get; private set; }
        public int LongestNoDropStreak { get; private set; }
        private int currentNoDropStreak;

        public void Record(bool dropped)
        {
            if (dropped)
            {
                Drops++;
                currentNoDropStreak = 0;
                return;
            }

            // 확률 0인 몹과 첫 드롭 전, 마지막 드롭 후 처치도 같은 방식으로 센다.
            currentNoDropStreak++;
            LongestNoDropStreak = Math.Max(LongestNoDropStreak, currentNoDropStreak);
        }
    }
}
