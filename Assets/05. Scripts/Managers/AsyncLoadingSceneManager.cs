using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// 로딩 화면 씬에 부착하여 로딩 화면이 떠 있는 동안 비동기적으로 다음 씬을 로딩시킵니다.
/// </summary>
public class AsyncLoadingSceneManager : MonoBehaviour
{
    public static string nextScene = null;
    [SerializeField] Image progressImg;

    private void Start()
    {
        if (nextScene != null)
        {
            // 로딩화면 뜸과 동시에 다음 씬 로드 시작
            StartCoroutine(LoadScene());
        }
    }

    public static void LoadScene(string sceneName)
    {
        nextScene = sceneName;
        SceneManager.LoadScene("LoadingScene");
    }

    IEnumerator LoadScene()
    {
        yield return null;
        AsyncOperation op = SceneManager.LoadSceneAsync(nextScene);
        op.allowSceneActivation = false;
        float timer = 0.0f;
        while (!op.isDone)
        {
            yield return null;
            
            // 로딩 이미지 갱신
            timer += Time.deltaTime;
            if (op.progress < 0.9f)
            {
                progressImg.fillAmount = Mathf.Lerp(progressImg.fillAmount, op.progress, timer);
                if (progressImg.fillAmount >= op.progress)
                {
                    timer = 0f;
                }
            }
            else
            {
                progressImg.fillAmount = Mathf.Lerp(progressImg.fillAmount, 1f, timer);
                if (progressImg.fillAmount == 1.0f)
                {
                    Cursor.visible = true; // 로딩이 끝나면 커서 보이게 함
                    op.allowSceneActivation = true;
                    yield break;
                }
            }
        }
    }
}