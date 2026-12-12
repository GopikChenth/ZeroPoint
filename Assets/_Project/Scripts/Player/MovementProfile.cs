using UnityEngine;

namespace ZeroPoint.Player
{
    [CreateAssetMenu(menuName = "Zero Point/Movement Profile")]
    public sealed class MovementProfile : ScriptableObject
    {
        public PlayerMovementSettings settings = new PlayerMovementSettings();
    }
}
