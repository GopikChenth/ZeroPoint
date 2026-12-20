using UnityEngine;
namespace ZeroPoint.ThirdPerson {
public sealed class ThirdPersonTarget:MonoBehaviour, IThirdPersonDamageable {
    public float maximum=100;
    public float points {get;private set;}
    public uint LastAttackerId {get;private set;}
    Vector3 origin;
    Quaternion initial;
    Rigidbody rb;
    void Awake(){rb=GetComponent<Rigidbody>();origin=transform.position;initial=transform.rotation;points=maximum;}
    public void ApplyDamage(float amount, uint attackerId, Vector3 hitPoint, Vector3 hitDirection){
        LastAttackerId=attackerId;
        Apply(amount);
        if(rb && !rb.isKinematic) rb.AddForceAtPosition(hitDirection,hitPoint,ForceMode.Impulse);
    }
    public void Apply(float amount){
        points=Mathf.Max(0,points-amount);
        if(points<=0 && !IsInvoking(nameof(ResetTarget))){
            if(rb)rb.isKinematic=false;
            Invoke(nameof(ResetTarget),2);
        }
    }
    void ResetTarget(){
        if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.isKinematic=true;}
        transform.SetPositionAndRotation(origin,initial);points=maximum;LastAttackerId=0;
    }
}
}
