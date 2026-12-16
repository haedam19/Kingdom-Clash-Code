using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// 복수의 AudioSource를 라운드 로빈 방식으로 순환하며 오디오를 재생하는 그룹 컴포넌트입니다.
/// </summary>
public class AudioGroup : MonoBehaviour
{
    [SerializeField] private AudioMixerGroup _mixerGroup;
    [SerializeField] private AudioSource[] _carousel;
    [SerializeField] private int _index = 0;

    [Header("위치 사운드의 좌우 방향감")]
    [SerializeField, Range(0f, 1f)] private float _maxStereoPan = 0.2f;
    [SerializeField, Range(0f, 0.95f)] private float _centeredScreenWidth = 0.5f;

    private Transform[] _followTargets;
    private Vector3[] _originalLocalPositions;
    private bool[] _spatialPlaybacks;
    private float[] _baseVolumes;
    private Camera _camera;
    private AudioListener _listener;

    private void Awake()
    {
        _followTargets = new Transform[_carousel.Length];
        _originalLocalPositions = new Vector3[_carousel.Length];
        _spatialPlaybacks = new bool[_carousel.Length];
        _baseVolumes = new float[_carousel.Length];
        for (int i = 0; i < _carousel.Length; i++)
        {
            _originalLocalPositions[i] = _carousel[i].transform.localPosition;
            _baseVolumes[i] = _carousel[i].volume;
            _carousel[i].spatialBlend = 0f;
            _carousel[i].panStereo = 0f;
        }

        ApplyMixerGroup();
    }

    private void LateUpdate()
    {
        bool referencesUpdated = false;
        for (int i = 0; i < _carousel.Length; i++)
        {
            if (!_spatialPlaybacks[i])
                continue;

            AudioSource source = _carousel[i];
            if (!source.isPlaying)
            {
                ResetSpatialPlayback(i);
                continue;
            }

            // 부모는 풀에 유지하고, 대상이 파괴되면 마지막 위치에서 재생을 마칩니다.
            Transform target = _followTargets[i];
            if (target != null)
                source.transform.position = target.position;
            else
                _followTargets[i] = null;

            if (!referencesUpdated)
            {
                RefreshSpatialReferences();
                referencesUpdated = true;
            }
            UpdatePositionalAudio(i);
        }
    }

    private void ResetSpatialPlayback(int index)
    {
        _followTargets[index] = null;
        _spatialPlaybacks[index] = false;
        _carousel[index].spatialBlend = 0f;
        _carousel[index].panStereo = 0f;
        _carousel[index].volume = _baseVolumes[index];
        _carousel[index].transform.localPosition = _originalLocalPositions[index];
    }

    private void RefreshSpatialReferences()
    {
        Camera currentCamera = Camera.main;
        if (_camera != currentCamera)
        {
            _camera = currentCamera;
            _listener = _camera != null ? _camera.GetComponent<AudioListener>() : null;
        }

        if (_listener != null && _listener.isActiveAndEnabled)
            return;

        _listener = null;
        foreach (AudioListener listener in FindObjectsOfType<AudioListener>())
        {
            if (listener.isActiveAndEnabled)
            {
                _listener = listener;
                break;
            }
        }
    }

    private void UpdatePositionalAudio(int index)
    {
        AudioSource source = _carousel[index];
        float attenuation = 1f;
        if (_listener != null)
        {
            float distance = Vector3.Distance(_listener.transform.position, source.transform.position);
            attenuation = CalculateAttenuation(source, distance);
        }

        // 거리별 음량과 화면상의 좌우 위치를 따로 처리합니다.
        source.volume = _baseVolumes[index] * attenuation;
        source.panStereo = CalculateStereoPan(source.transform.position);
    }

    private static float CalculateAttenuation(AudioSource source, float distance)
    {
        float minDistance = Mathf.Max(0.0001f, source.minDistance);
        float maxDistance = Mathf.Max(minDistance, source.maxDistance);
        if (distance <= minDistance)
            return 1f;

        float clampedDistance = Mathf.Min(distance, maxDistance);
        switch (source.rolloffMode)
        {
            case AudioRolloffMode.Linear:
                if (distance >= maxDistance)
                    return 0f;
                return 1f - Mathf.InverseLerp(minDistance, maxDistance, distance);
            case AudioRolloffMode.Custom:
                AnimationCurve curve = source.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
                return curve != null
                    ? Mathf.Clamp01(curve.Evaluate(clampedDistance / maxDistance))
                    : minDistance / clampedDistance;
            default:
                return minDistance / clampedDistance;
        }
    }

    private float CalculateStereoPan(Vector3 position)
    {
        if (_camera == null)
            return 0f;

        Vector3 viewport = _camera.WorldToViewportPoint(position);
        if (viewport.z <= 0f)
            return 0f;

        float horizontalOffset = (viewport.x - 0.5f) * 2f;
        float amount = Mathf.InverseLerp(_centeredScreenWidth, 1f, Mathf.Abs(horizontalOffset));
        return Mathf.Sign(horizontalOffset) * Mathf.SmoothStep(0f, 1f, amount) * _maxStereoPan;
    }

    public void SetMixerGroup(AudioMixerGroup mixerGroup)
    {
        _mixerGroup = mixerGroup;
        ApplyMixerGroup();
    }

    private void ApplyMixerGroup()
    {
        for (int i = 0; i < _carousel.Length; i++)
        {
            _carousel[i].outputAudioMixerGroup = _mixerGroup;
        }
    }

    public AudioSource PlayAudio(AudioClip clip, float volume = 1f, float pitch = 1f, bool loop = false, float startTime = 0f, Transform followTarget = null)
    {
        AudioSource source = _carousel[_index];
        source.Stop();
        ResetSpatialPlayback(_index);
        source.volume = volume;
        _baseVolumes[_index] = source.volume;
        if (followTarget != null)
        {
            _followTargets[_index] = followTarget;
            _spatialPlaybacks[_index] = true;
            source.transform.position = followTarget.position;
            RefreshSpatialReferences();
            UpdatePositionalAudio(_index);
        }

        source.pitch = pitch;
        source.loop = loop;
        source.clip = clip;
        source.time = startTime;

        source.Play();

        _index = Next(_index, _carousel.Length);
        return source;
    }

    public int Next(int index, int max)
    {
        return ++index % max;
    }
}
