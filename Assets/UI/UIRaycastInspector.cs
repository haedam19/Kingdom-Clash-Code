using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEditor;  // 에디터에서 Selection 사용

public class UIRaycastInspector : MonoBehaviour
{
    public GraphicRaycaster raycaster;
    public EventSystem eventSystem;

    private PointerEventData pointerData;
    private List<RaycastResult> raycastResults = new List<RaycastResult>();

    void Start()
    {
        if (raycaster == null)
            raycaster = GetComponent<GraphicRaycaster>();

        if (eventSystem == null)
            eventSystem = EventSystem.current;

        pointerData = new PointerEventData(eventSystem);
    }

    void Update()
    {
        // 마우스 클릭 시 레이캐스트 실행
        if (Input.GetMouseButtonDown(0))  // 좌클릭 시
        {
            PerformRaycast();
        }
    }

    void PerformRaycast()
    {
        
        // 마우스 포인터 위치 설정
        pointerData.position = Input.mousePosition;

        // 레이캐스트 결과 초기화
        raycastResults.Clear();

        // 레이캐스트 수행
        raycaster.Raycast(pointerData, raycastResults);
        Debug.Log(raycastResults[0]);

        // 레이캐스트 결과 확인
        if (raycastResults.Count > 0)
        {
            // 첫 번째로 히트된 UI 오브젝트 선택
            GameObject selectedObject = raycastResults[0].gameObject;

            // 선택된 오브젝트 이름을 콘솔에 출력
            Debug.Log("Selected UI Element: " + selectedObject.name);
        }
    }

}
