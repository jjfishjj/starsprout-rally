using UnityEngine;

namespace StarSproutRally
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        static readonly Vector3[] Track = {
            new(-5,0,-48), new(28,0,-43), new(48,0,-18), new(44,0,20), new(20,0,45),
            new(-18,0,48), new(-47,0,25), new(-50,0,-12), new(-30,0,-40)
        };
        RaceManager race;

        void Awake()
        {
            race = gameObject.AddComponent<RaceManager>(); gameObject.AddComponent<RaceHUD>();
            BuildWorld(); BuildTrack(); BuildRacers();
        }

        void BuildWorld()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.38f, .55f, .72f);
            RenderSettings.ambientEquatorColor = new Color(.32f, .46f, .48f);
            RenderSettings.ambientGroundColor = new Color(.12f, .23f, .19f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.28f, .46f, .56f);
            RenderSettings.fogDensity = .006f;

            var world = new GameObject("Moonpetal Forest").transform;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .88f, .68f);
            sun.intensity = 1.35f;
            sun.transform.rotation = Quaternion.Euler(48, -35, 0);

            Part("Meadow", PrimitiveType.Plane, world, Vector3.zero, Vector3.one * 16f, new Color(.08f, .32f, .23f), Quaternion.identity, true);
            Part("Moon Pool", PrimitiveType.Cylinder, world, new Vector3(0, .04f, 0), new Vector3(14f, .04f, 14f), new Color(.08f, .42f, .58f), Quaternion.identity, false, true);

            for (int i = 0; i < 26; i++)
            {
                float angle = i / 26f * Mathf.PI * 2f;
                float radius = 66f + Mathf.Sin(i * 2.13f) * 4f;
                Vector3 position = new(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                var tree = new GameObject($"Moon Tree {i + 1}").transform;
                tree.SetParent(world, false);
                tree.localPosition = position;
                tree.localRotation = Quaternion.Euler(0f, i * 47f, 0f);
                Part("Trunk", PrimitiveType.Cylinder, tree, new Vector3(0, 2.2f, 0), new Vector3(.58f, 2.2f, .58f), new Color(.24f, .14f, .18f));
                Part("Canopy", PrimitiveType.Sphere, tree, new Vector3(0, 5.4f, 0), new Vector3(3.2f, 3.7f, 3.2f), new Color(.12f, .63f, .48f));
                Part("Glow Bud", PrimitiveType.Sphere, tree, new Vector3(.75f, 6.1f, .35f), Vector3.one * .72f, new Color(.36f, 1f, .72f), Quaternion.identity, false, true);
            }

            for (int i = 0; i < 14; i++)
            {
                float angle = i / 14f * Mathf.PI * 2f + .18f;
                Vector3 position = new(Mathf.Cos(angle) * 25f, .5f, Mathf.Sin(angle) * 25f);
                Part($"Starlight Flower {i + 1}", PrimitiveType.Sphere, world, position, new Vector3(.45f, .75f, .45f), i % 2 == 0 ? new Color(.3f, .92f, 1f) : new Color(1f, .42f, .78f), Quaternion.identity, false, true);
            }
        }

        static Vector3 TrackForward(int index)
        {
            Vector3 previous = Track[(index - 1 + Track.Length) % Track.Length];
            Vector3 current = Track[index];
            Vector3 next = Track[(index + 1) % Track.Length];
            Vector3 incoming = (current - previous).normalized;
            Vector3 outgoing = (next - current).normalized;
            Vector3 tangent = incoming + outgoing;
            return tangent.sqrMagnitude > .01f ? tangent.normalized : outgoing;
        }

        void BuildTrack()
        {
            var trackRoot = new GameObject("Moonpetal Circuit").transform;
            Color railA = new(.28f, .95f, .72f);
            Color railB = new(.72f, .34f, .95f);
            for (int i = 0; i < Track.Length; i++)
            {
                Vector3 a = Track[i], b = Track[(i + 1) % Track.Length];
                Vector3 direction = (b - a).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, direction);
                Vector3 mid = (a + b) * .5f;
                float length = Vector3.Distance(a, b);
                Quaternion rotation = Quaternion.LookRotation(direction);
                Part($"Road {i + 1}", PrimitiveType.Cube, trackRoot, mid + Vector3.up * .06f, new Vector3(14f, .12f, length + 3f), new Color(.12f, .15f, .22f), rotation, true);

                for (int side = -1; side <= 1; side += 2)
                {
                    Color railColor = (i + (side > 0 ? 1 : 0)) % 2 == 0 ? railA : railB;
                    Part("Glow Rail", PrimitiveType.Cube, trackRoot, mid + right * side * 7.15f + Vector3.up * .42f, new Vector3(.28f, .7f, length + 1.5f), railColor, rotation, false, true);
                }

                for (int dash = 0; dash < 4; dash++)
                {
                    float t = (dash + .5f) / 4f;
                    Part("Starlight Dash", PrimitiveType.Cube, trackRoot, Vector3.Lerp(a, b, t) + Vector3.up * .14f, new Vector3(.18f, .035f, length / 9f), new Color(.9f, .92f, .76f), rotation, false, true);
                }

                var checkpoint = new GameObject(i == RaceManager.FinishCheckpointIndex ? "Start / Finish Gate" : $"Checkpoint Gate {i}");
                checkpoint.transform.SetParent(trackRoot, false);
                checkpoint.transform.position = a;
                checkpoint.transform.rotation = Quaternion.LookRotation(TrackForward(i), Vector3.up);
                race.RegisterCheckpoint(checkpoint.transform);
                if (i % 2 == 1)
                {
                    for (int lane = -1; lane <= 1; lane++)
                    {
                        Vector3 position = a + right * lane * 3.2f + Vector3.up;
                        var box = Part("Star Crate", PrimitiveType.Cube, trackRoot, position, Vector3.one * 1.25f, new Color(1f, .72f, .12f), Quaternion.Euler(20f, lane * 18f, 20f), true, true);
                        box.GetComponent<Collider>().isTrigger = true;
                        Part("Star Core", PrimitiveType.Sphere, box.transform, Vector3.zero, Vector3.one * .72f, new Color(1f, .95f, .52f), Quaternion.identity, false, true);
                        box.AddComponent<ItemBox>();
                    }
                }
            }

            var gate = new GameObject("Starbloom Start Gate").transform;
            gate.SetParent(trackRoot, false);
            gate.localPosition = Track[0];
            gate.localRotation = Quaternion.LookRotation(TrackForward(0), Vector3.up);
            Part("Left Post", PrimitiveType.Cube, gate, new Vector3(-6.25f, 3f, 0), new Vector3(.6f, 6f, .6f), railB, Quaternion.identity, false, true);
            Part("Right Post", PrimitiveType.Cube, gate, new Vector3(6.25f, 3f, 0), new Vector3(.6f, 6f, .6f), railA, Quaternion.identity, false, true);
            Part("Starbloom Banner", PrimitiveType.Cube, gate, new Vector3(0, 5.7f, 0), new Vector3(13f, .9f, .6f), new Color(.12f, .08f, .24f), Quaternion.identity, false);
            Part("Banner Light", PrimitiveType.Cube, gate, new Vector3(0, 5.7f, -.34f), new Vector3(8.5f, .16f, .05f), new Color(1f, .78f, .22f), Quaternion.identity, false, true);
            for (int tile = 0; tile < 10; tile++)
            {
                Color tileColor = tile % 2 == 0 ? Color.white : railB;
                Part("Start Tile", PrimitiveType.Cube, gate, new Vector3(-6.3f + tile * 1.4f, .16f, 0), new Vector3(1.4f, .06f, .75f), tileColor, Quaternion.identity, false, tile % 2 != 0);
            }
        }

        void BuildRacers()
        {
            string[] names = { "小芽", "暮光", "泡泡", "銅鈴" }; Color[] colors = { new(.3f,.9f,.55f), new(.72f,.35f,1f), new(.25f,.75f,1f), new(1f,.45f,.18f) };
            Quaternion startRotation = Quaternion.LookRotation(Track[1] - Track[0]);
            Vector3 startForward = startRotation * Vector3.forward;
            Vector3 startRight = startRotation * Vector3.right;
            for (int i = 0; i < 4; i++)
            {
                Vector3 pos = Track[0] + startRight * ((i % 2) * 3f - 1.5f) - startForward * (i / 2) * 4f + Vector3.up * .8f;
                var kart = CreateKart(names[i], colors[i], pos); kart.IsPlayer = i == 0;
                if (i == 0) { kart.gameObject.AddComponent<PlayerDriver>(); race.Player = kart; }
                else kart.gameObject.AddComponent<AIDriver>().waypoint = 1;
                race.RegisterRacer(kart);
            }
            var camera = new GameObject("Race Camera").AddComponent<Camera>(); camera.tag = "MainCamera"; camera.fieldOfView = 68; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.16f, .3f, .48f); camera.gameObject.AddComponent<AudioListener>();
            camera.gameObject.AddComponent<FollowCamera>().Target = race.Player.transform;
        }

        KartController CreateKart(string racerName, Color color, Vector3 pos)
        {
            var root = new GameObject(racerName); root.transform.position = pos; root.transform.rotation = Quaternion.LookRotation(Track[1] - Track[0]);
            Part("Dark Chassis", PrimitiveType.Cube, root.transform, new Vector3(0, -.08f, 0), new Vector3(1.85f, .42f, 2.8f), new Color(.055f, .07f, .11f));
            Part("Kart Body", PrimitiveType.Cube, root.transform, new Vector3(0, .2f, .12f), new Vector3(1.62f, .48f, 2.45f), color);
            Part("Front Glow", PrimitiveType.Cube, root.transform, new Vector3(0, .29f, 1.35f), new Vector3(1.12f, .2f, .22f), Color.Lerp(color, Color.white, .42f), Quaternion.identity, false, true);
            Part("Sprout Pilot", PrimitiveType.Sphere, root.transform, new Vector3(0, 1f, -.15f), new Vector3(.85f, 1.2f, .85f), Color.Lerp(color, Color.white, .42f));
            Part("Left Eye", PrimitiveType.Sphere, root.transform, new Vector3(-.23f, 1.14f, .55f), Vector3.one * .18f, Color.white);
            Part("Right Eye", PrimitiveType.Sphere, root.transform, new Vector3(.23f, 1.14f, .55f), Vector3.one * .18f, Color.white);
            Part("Left Pupil", PrimitiveType.Sphere, root.transform, new Vector3(-.23f, 1.14f, .71f), Vector3.one * .085f, new Color(.035f, .05f, .08f));
            Part("Right Pupil", PrimitiveType.Sphere, root.transform, new Vector3(.23f, 1.14f, .71f), Vector3.one * .085f, new Color(.035f, .05f, .08f));
            Part("Sprout Stem", PrimitiveType.Cylinder, root.transform, new Vector3(0, 1.82f, -.12f), new Vector3(.07f, .28f, .07f), new Color(.2f, .72f, .3f));
            Part("Left Leaf", PrimitiveType.Sphere, root.transform, new Vector3(-.23f, 2.03f, -.1f), new Vector3(.42f, .12f, .22f), new Color(.32f, .95f, .48f), Quaternion.Euler(0, -20f, 18f), false, true);
            Part("Right Leaf", PrimitiveType.Sphere, root.transform, new Vector3(.23f, 2.03f, -.1f), new Vector3(.42f, .12f, .22f), new Color(.32f, .95f, .48f), Quaternion.Euler(0, 20f, -18f), false, true);

            var wheels = new Transform[4];
            Vector3[] wheelPositions = { new(-.98f, -.2f, .82f), new(.98f, -.2f, .82f), new(-.98f, -.2f, -.82f), new(.98f, -.2f, -.82f) };
            for (int i = 0; i < wheels.Length; i++)
                wheels[i] = Part($"Wheel {i + 1}", PrimitiveType.Cylinder, root.transform, wheelPositions[i], new Vector3(.38f, .22f, .38f), new Color(.025f, .035f, .055f), Quaternion.Euler(0, 0, 90f)).transform;

            var shield = Part("Bubble Shield", PrimitiveType.Sphere, root.transform, new Vector3(0, .72f, 0), new Vector3(2.55f, 2.3f, 3.35f), new Color(.2f, .9f, 1f, .2f), Quaternion.identity, false, true, true);
            shield.SetActive(false);
            var jets = new GameObject[2];
            jets[0] = Part("Left Boost Jet", PrimitiveType.Sphere, root.transform, new Vector3(-.5f, .05f, -1.55f), new Vector3(.22f, .22f, .7f), new Color(1f, .45f, .1f), Quaternion.identity, false, true);
            jets[1] = Part("Right Boost Jet", PrimitiveType.Sphere, root.transform, new Vector3(.5f, .05f, -1.55f), new Vector3(.22f, .22f, .7f), new Color(1f, .45f, .1f), Quaternion.identity, false, true);
            foreach (GameObject jet in jets) jet.SetActive(false);

            root.AddComponent<Rigidbody>(); var collider = root.AddComponent<BoxCollider>(); collider.size = new Vector3(1.8f, 1f, 2.8f);
            var kart = root.AddComponent<KartController>(); kart.RacerName = racerName; kart.RacerColor = color; kart.SetRespawn(pos, root.transform.rotation);
            var visuals = root.AddComponent<KartVisuals>(); visuals.Kart = kart; visuals.Wheels = wheels; visuals.ShieldBubble = shield; visuals.BoostJets = jets;
            return kart;
        }

        static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localScale, Color color, Quaternion localRotation = default, bool keepCollider = false, bool glow = false, bool transparent = false)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = localRotation == default ? Quaternion.identity : localRotation;
            part.transform.localScale = localScale;
            RuntimeArt.Apply(part.GetComponent<Renderer>(), color, glow, transparent);
            if (!keepCollider) Destroy(part.GetComponent<Collider>());
            return part;
        }
    }
}
