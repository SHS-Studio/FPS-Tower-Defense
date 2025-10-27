using UnityEngine;

namespace InfimaGames.LowPolyShooterPack
{
    public abstract class MovementFeature : ScriptableObject
    {
        public virtual void Initialize(Movement movement) { }
        public virtual void OnUpdate(Movement movement) { }
        public virtual void OnFixedUpdate(Movement movement) { }
        public virtual void OnRemoved(Movement movement) { }
    }
}
