using UnityEngine;

namespace VRBoxing.Khoa
{
    public sealed class DemoBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            if (Camera.main == null)
            {
                GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                cameraObject.transform.position = new Vector3(0f, 1.65f, -4.2f);
                Camera camera = cameraObject.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.025f, .04f, .075f);
                camera.nearClipPlane = .05f;
                camera.fieldOfView = 65f;
            }
            GameObject lightObject = new GameObject("Arena light", typeof(Light));
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightObject.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            RenderSettings.ambientLight = new Color(.4f, .45f, .55f);
            BuildRing();

            GameObject systems = new GameObject("Khoa Match Systems");
            GameManager gameManager = systems.AddComponent<GameManager>();
            // Short demo rounds; the normal MatchSettings default is 60s + 15s rest.
            gameManager.settings.RoundSeconds = 30f;
            gameManager.settings.RestSeconds = 5f;
            DemoCombatDriver demo = systems.AddComponent<DemoCombatDriver>();
            demo.gameManager = gameManager;
            MatchAudio audio = systems.AddComponent<MatchAudio>();
            audio.gameManager = gameManager;
            UIManager ui = systems.AddComponent<UIManager>();
            ui.gameManager = gameManager;
            ui.viewCamera = Camera.main;
        }

        private void BuildRing()
        {
            Primitive("Ring platform", PrimitiveType.Cube, new Vector3(0, -.2f, 0),
                new Vector3(7f, .35f, 7f), new Color(.12f, .17f, .25f));
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Primitive("Corner", PrimitiveType.Cylinder, new Vector3(x * 3f, .75f, z * 3f),
                    new Vector3(.12f, .8f, .12f), x == z ? Color.red : Color.blue);
            for (int i = 0; i < 3; i++)
            {
                float y = .45f + i * .4f;
                Color color = i == 1 ? Color.white : new Color(.85f, .2f, .18f);
                Primitive("Rope", PrimitiveType.Cube, new Vector3(0, y, 3f), new Vector3(6, .035f, .035f), color);
                Primitive("Rope", PrimitiveType.Cube, new Vector3(-3f, y, 0), new Vector3(.035f, .035f, 6), color);
                Primitive("Rope", PrimitiveType.Cube, new Vector3(3f, y, 0), new Vector3(.035f, .035f, 6), color);
            }
            Primitive("Dummy body", PrimitiveType.Capsule, new Vector3(0, 1.05f, .6f),
                new Vector3(.65f, .8f, .5f), new Color(.22f, .32f, .48f));
            Primitive("Dummy head", PrimitiveType.Sphere, new Vector3(0, 2.02f, .6f),
                Vector3.one * .43f, new Color(.83f, .63f, .45f));
            Primitive("Left glove", PrimitiveType.Sphere, new Vector3(-.5f, 1.5f, .22f),
                Vector3.one * .3f, new Color(.9f, .18f, .12f));
            Primitive("Right glove", PrimitiveType.Sphere, new Vector3(.5f, 1.5f, .22f),
                Vector3.one * .3f, new Color(.9f, .18f, .12f));
        }

        private void Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            Shader shader = Resources.Load<Shader>("KhoaDemoColor");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null)
            {
                Debug.LogWarning("Could not load the demo color shader.", this);
                return;
            }
            Material material = new Material(shader);
            material.color = color;
            go.GetComponent<Renderer>().sharedMaterial = material;
            materials.Add(material);
        }

        private readonly System.Collections.Generic.List<Material> materials =
            new System.Collections.Generic.List<Material>();

        private void OnDestroy()
        {
            foreach (Material material in materials) if (material != null) Destroy(material);
        }
    }
}
