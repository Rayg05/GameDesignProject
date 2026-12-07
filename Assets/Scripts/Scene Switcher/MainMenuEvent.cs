using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

public class MainMenuEvent : MonoBehaviour
{
    private UIDocument _document;

    private Button _button;

    [SerializeField] private string sceneName;

    [Header("Fade In")]
    [SerializeField] private float fadeInDelay = 0.3f;   // seconds of full black before the fade starts
    [SerializeField] private float fadeInDuration = 1.5f;

    private VisualElement _blackout;

    private void Awake()
    {
        _document = GetComponent<UIDocument>();

        _button = _document.rootVisualElement.Q("Start") as Button;
        _button.RegisterCallback<ClickEvent>(onPlayGameClick);

        // Full-screen black layer on top of the menu, faded out in Start.
        _blackout = new VisualElement { name = "Blackout", pickingMode = PickingMode.Ignore };
        _blackout.style.position = Position.Absolute;
        _blackout.style.left = 0;
        _blackout.style.top = 0;
        _blackout.style.right = 0;
        _blackout.style.bottom = 0;
        _blackout.style.backgroundColor = Color.black;
        _document.rootVisualElement.Add(_blackout); // added last, so it draws over everything
    }

    private IEnumerator Start()
    {
        // Unscaled time, in case the game was left paused (e.g. coming back from the win screen).
        yield return new WaitForSecondsRealtime(fadeInDelay);
        for (float t = 0f; t < fadeInDuration; t += Time.unscaledDeltaTime)
        {
            _blackout.style.opacity = 1f - t / fadeInDuration;
            yield return null;
        }
        _blackout.RemoveFromHierarchy();
    }

    private void OnDisable()
    {
        _button.UnregisterCallback<ClickEvent>(onPlayGameClick);
    }
    private void onPlayGameClick(ClickEvent evt)
    {
        UnityEngine.Debug.Log("pressed");
        SceneManager.LoadScene(sceneName);
    }
}
