using UnityEngine;

namespace ZeroPoint.Player
{
    // FirstPersonPresentation drives the Manny arms from the gameplay Animator.
    public class FirstPersonArms : MonoBehaviour
    {
        public Camera viewCamera;
        [Range(30f, 90f)] public float fieldOfView = 60f;
    }
}
