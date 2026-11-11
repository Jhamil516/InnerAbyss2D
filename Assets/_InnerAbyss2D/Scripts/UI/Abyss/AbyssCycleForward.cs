using UnityEngine;
using UnityEngine.EventSystems;

namespace InnerAbyss2D.UI
{
    /// <summary>Forwards left/right navigation from the selected box to its selector.</summary>
    public sealed class AbyssCycleForward : MonoBehaviour, IMoveHandler, ISubmitHandler
    {
        public AbyssCycleSelector Target;

        public void OnMove(AxisEventData eventData)
        {
            if (Target == null) return;
            if (eventData.moveDir == MoveDirection.Left || eventData.moveDir == MoveDirection.Right) Target.OnMove(eventData);
        }

        public void OnSubmit(BaseEventData eventData) => Target?.Step(1);
    }
}
