using UnityEngine;

namespace InnerAbyss2D.UI
{
    /// <summary>Base for full-screen themed overlays managed by <see cref="AbyssUiRoot"/>.</summary>
    public abstract class AbyssScreen : MonoBehaviour
    {
        protected AbyssUiRoot Root { get; private set; }
        protected CanvasGroup Group { get; private set; }
        public bool IsOpen { get; private set; }
        /// <summary>Whether gameplay time stops while this screen is open.</summary>
        public virtual bool PausesTime => true;
        /// <summary>Whether Esc / Pause closes this screen.</summary>
        public virtual bool ClosableByBack => true;

        public void Initialize(AbyssUiRoot root)
        {
            Root = root;
            Group = gameObject.GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            Group.alpha = 0f;
            Group.interactable = Group.blocksRaycasts = false;
            Build();
            gameObject.SetActive(false);
        }

        protected abstract void Build();
        protected virtual void OnOpened() { }
        protected virtual void OnClosed() { }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            AbyssTheme.FadeIn(Group);
            Root.NotifyOpened(this);
            OnOpened();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            AbyssTheme.FadeOut(Group);
            OnClosed();
            Root.NotifyClosed(this);
        }
    }
}
