using UnityEngine;

public class LiquidHolder : MonoBehaviour
{
    [SerializeField] Vector3 liquidPosition = Vector3.zero;

    public bool GivePosition(out Vector3 position)
    {
        position = liquidPosition;
        return true;
    }

    public Transform HolderTransform => transform;
}
