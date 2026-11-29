using UnityEngine;
using UnityEngine.Playables;

public class PourLiquid : MonoBehaviour
{
   public void Pour(Transform liquidHolder)
    {
        if (liquidHolder == null) return;

        LiquidHolder lholder = liquidHolder.GetComponent<LiquidHolder>()
                              ?? liquidHolder.GetComponentInParent<LiquidHolder>();

        if (lholder == null) return;
        if (!lholder.GivePosition(out Vector3 pos)) return;

        transform.SetParent(liquidHolder, false);
        transform.localPosition = pos;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;
    }

    public void PourOut()
    {
        transform.SetParent(null, true);
    }
}
