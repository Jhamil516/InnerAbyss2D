using UnityEngine;
using UnityEngine.SceneManagement;

namespace InnerAbyss2D.Core
{
    public sealed class BootToMenu : MonoBehaviour
    {
        [SerializeField] private string menuScene = "SC_MainMenu";
        [SerializeField] private bool loadOnStart = true;
        private void Start() { if (loadOnStart) SceneManager.LoadScene(menuScene); }
        public void SetAutoLoad(bool enabled) => loadOnStart = enabled;
        public void LoadMainMenu() => SceneManager.LoadScene("SC_MainMenu");
    }
}
