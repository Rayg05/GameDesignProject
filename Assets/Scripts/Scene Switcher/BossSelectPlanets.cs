using TMPro;
using UnityEngine;

[DefaultExecutionOrder(10000)]
public class BossSelectPlanets : MonoBehaviour
{
    [System.Serializable]
    public class PlanetEntry
    {
        public string displayName;
        public Transform planet;
        public string sceneName;
        public float viewDistance = 30f;   // how far the camera sits from this planet
    }

    [SerializeField] PlanetEntry[] planets;
    [SerializeField] Camera cam;
    [SerializeField] Transform sun;
    [SerializeField] TextMeshProUGUI nameLabel;
    [SerializeField] float glideSpeed = 4f;   // how fast the camera moves to a newly picked planet

    int index;
    float inputUnlockTime;
    bool gliding;

    void Start()
    {
        ShowName();
        inputUnlockTime = Time.time + 0.3f;   // ignore the E press that opened this scene

        GameObject hint = KeyHintBar.Create("Boss Select Controls", ("A / D", "Choose Planet"), ("E", "Start"), ("ESC", "Exit"));
        hint.SetActive(true);

        nameLabel.rectTransform.anchoredPosition += new Vector2(0f, -50f);
    }

    void Update()
    {
        if (SceneFader.IsTransitioning || Time.time < inputUnlockTime) return;

        if (Input.GetKeyDown(KeyCode.Escape)) SceneFader.LoadScene("HubWorld");

        if (Input.GetKeyDown(KeyCode.A)) ChangePlanet(-1);
        if (Input.GetKeyDown(KeyCode.D)) ChangePlanet(1);

        if (Input.GetKeyDown(KeyCode.E)) SelectPlanet();
    }

    void ChangePlanet(int step)
    {
        index = (index + step + planets.Length) % planets.Length;
        nameLabel.text = planets[index].displayName;
        gliding = true;
    }

    void LateUpdate()
    {
        Transform planet = planets[index].planet;

        Vector3 towardSun = (sun.position - planet.position).normalized;
        Vector3 goal = planet.position + towardSun * planets[index].viewDistance;

        if (gliding)
        {
            // move part of the way each frame
            cam.transform.position = Vector3.MoveTowards(cam.transform.position, goal, glideSpeed * Time.deltaTime * 100f);
            if (Vector3.Distance(cam.transform.position, goal) < 0.5f) gliding = false;
        }
        else
        {
            // arrived: stay glued to the planet as it orbits
            cam.transform.position = goal;
        }

        cam.transform.LookAt(planet);
    }

    void ShowName()
    {
        nameLabel.text = planets[index].displayName;
    }

    void SelectPlanet()
    {
        PlanetEntry entry = planets[index];
        if (!Loadout.HasAnyEquipped()) return;

        if (Application.CanStreamedLevelBeLoaded(entry.sceneName))
            SceneFader.LoadScene(entry.sceneName);
    }
}