using UnityEngine;

// 타워 건설 모드에서 마우스를 따라다니는 임시 타워
public class ObjectFollowMousePostion : MonoBehaviour
{
    private void Update()
    {
        transform.position = ObjectDetector.Instance.GetPointerWorldPosition();
    }
}
