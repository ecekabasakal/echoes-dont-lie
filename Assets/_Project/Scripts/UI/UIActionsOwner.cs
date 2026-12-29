using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoes.UI
{
    // Owns the UI input actions of one event system (UIFactory.EnsureEventSystem) and frees them with it: the
    // Input System UI module only disposes the package's shared default actions, never a copy it was given.
    public sealed class UIActionsOwner : MonoBehaviour
    {
        DefaultInputActions actions;

        public DefaultInputActions Actions => actions ?? (actions = new DefaultInputActions());

        void OnDestroy()
        {
            if (actions == null) return;
            if (Application.isPlaying) Destroy(actions.asset); // what DefaultInputActions.Dispose does
            else DestroyImmediate(actions.asset);
            actions = null;
        }
    }
}
