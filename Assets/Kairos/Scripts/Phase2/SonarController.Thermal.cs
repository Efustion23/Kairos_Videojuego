using UnityEngine;

namespace Kairos
{
    public partial class SonarController
    {
        void BuildThermal()
        {
            thermalRoot = new GameObject("VistaTermica");
            thermalRoot.transform.SetParent(ship, false); // hijo del barco: acompaña el cabeceo del mar
            thermalRoot.SetActive(false);
            var hull = ship.Find("Hull");
            if (hull != null)
            {
                var ghost = new GameObject("CascoFantasma", typeof(MeshFilter), typeof(MeshRenderer));
                ghost.transform.SetParent(thermalRoot.transform, false);
                ghost.transform.localPosition = hull.localPosition;
                ghost.transform.localRotation = hull.localRotation;
                ghost.transform.localScale = hull.localScale;
                ghost.GetComponent<MeshFilter>().sharedMesh = hull.GetComponent<MeshFilter>().sharedMesh;
                ghost.GetComponent<MeshRenderer>().material = Mats.Glow(new Color(.08f, .18f, .32f, .14f));
                ghost.layer = ThermalLayer;
            }
            foreach (var k in CaseData.Compartments)
            {
                MapCompartment(k, out var mc, out var ms);
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(b.GetComponent<Collider>());
                b.layer = ThermalLayer;
                b.transform.SetParent(thermalRoot.transform, false);
                b.transform.localPosition = mc;
                b.transform.localScale = ms;
                Color c = k.kind == 0 ? new Color(.10f, .48f, 1f, .38f)
                        : k.kind == 2 ? new Color(1f, .36f, .08f, .48f)
                        : new Color(1f, .72f, .14f, .34f);
                var cm = Mats.Glow(c, true, true); // overlay=true: Rayos X térmico a través del acero del casco
                cm.renderQueue = 3050;
                b.GetComponent<MeshRenderer>().material = cm;
            }
            // Siluetas humanas térmicas (36-37 °C) bien visibles desde el dron en K4 (3 sobrevivientes)
            personFoci.Clear();
            MapCompartment(CaseData.Compartments[3], out var k4Center, out var k4Size);
            var rnd = new System.Random(4);
            var hotMat = Mats.Glow(new Color(1f, .96f, .45f, 1f), true, true);
            hotMat.renderQueue = 3220;
            var haloMat = Mats.Glow(new Color(1f, .32f, .04f, .62f), true, true);
            haloMat.renderQueue = 3180;
            for (int i = 0; i < 3; i++)
            {
                var rawFocus = k4Center + new Vector3(
                    ((float)rnd.NextDouble() - .5f) * Mathf.Min(2.4f, k4Size.x * .55f),
                    1.2f,
                    ((float)rnd.NextDouble() - .5f) * Mathf.Min(9.5f, k4Size.z * .72f));
                var f = ClampLocalPoint(rawFocus, 0.95f);
                personFoci.Add(f);
                var personGo = new GameObject($"SiluetaTermica_{i + 1}");
                personGo.transform.SetParent(thermalRoot.transform, false);
                personGo.transform.localPosition = f;
                personGo.transform.localRotation = Quaternion.Euler(0f, i * 110f + 25f, 0f);
                personGo.transform.localScale = Vector3.one * 2.8f; // muy legible a 20-45 m de altura desde el dron

                void BodyPart(PrimitiveType pt, Vector3 lp, Vector3 sc, Vector3 rot, Material mat = null)
                {
                    var part = GameObject.CreatePrimitive(pt);
                    Destroy(part.GetComponent<Collider>());
                    part.layer = ThermalLayer;
                    part.transform.SetParent(personGo.transform, false);
                    part.transform.localPosition = lp;
                    part.transform.localRotation = Quaternion.Euler(rot);
                    part.transform.localScale = sc;
                    part.GetComponent<MeshRenderer>().sharedMaterial = mat ?? hotMat;
                }

                BodyPart(PrimitiveType.Sphere, new Vector3(0f, .2f, 0f), new Vector3(1.1f, 1.1f, 1.1f), Vector3.zero, haloMat); // halo térmico visible desde el aire
                BodyPart(PrimitiveType.Sphere, new Vector3(0f, .62f, .02f), new Vector3(.28f, .30f, .28f), Vector3.zero);         // cabeza
                BodyPart(PrimitiveType.Capsule, new Vector3(0f, .18f, 0f), new Vector3(.42f, .36f, .26f), new Vector3(8f, 0, 0));   // torso
                BodyPart(PrimitiveType.Capsule, new Vector3(-.22f, .14f, .12f), new Vector3(.13f, .24f, .13f), new Vector3(52f, 0, 14f));
                BodyPart(PrimitiveType.Capsule, new Vector3(.22f, .14f, .12f), new Vector3(.13f, .24f, .13f), new Vector3(52f, 0, -14f));
                BodyPart(PrimitiveType.Capsule, new Vector3(-.13f, -.26f, .24f), new Vector3(.16f, .30f, .16f), new Vector3(68f, 0, 0));
                BodyPart(PrimitiveType.Capsule, new Vector3(.13f, -.26f, .24f), new Vector3(.16f, .30f, .16f), new Vector3(68f, 0, 0));
            }
            // Tubería de agua dulce hasta K4, solo visible en térmica.
            var pipe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(pipe.GetComponent<Collider>());
            pipe.layer = ThermalLayer;
            pipe.transform.SetParent(thermalRoot.transform, false);
            pipe.transform.localPosition = new Vector3(-1.2f, 5f, -10f);
            pipe.transform.localScale = new Vector3(.25f, .25f, 26f);
            pipe.GetComponent<MeshRenderer>().material = Mats.Glow(Pal.ThermHot, true, true);

            drone = new GameObject("Dron").transform;
            droneRotors.Clear();
            var dronePrefab = Resources.Load<GameObject>("Drone_3D");
            if (dronePrefab != null)
            {
                var dInst = Instantiate(dronePrefab, drone);
                foreach (var t in dInst.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = 0;
                    if (t.name == "Cylinder.004_11" || t.name == "Cylinder.005_12" || t.name == "Cylinder.006_13" || t.name == "Cylinder.007_14")
                        droneRotors.Add(t);
                }
                // Pequeño LED de posición cian en el dron para distinguirlo en la noche sin quemar sus materiales reales
                var led = new GameObject("DroneLED").AddComponent<Light>();
                led.transform.SetParent(drone, false);
                led.transform.localPosition = new Vector3(0f, .25f, 0f);
                led.type = LightType.Point; led.color = Pal.Sonar; led.range = 4.5f; led.intensity = 2.4f; led.shadows = LightShadows.None;
            }
            else
            {
                void DronePart(PrimitiveType pt, Vector3 pos, Vector3 scale, Color col, int layer)
                {
                    var gp = GameObject.CreatePrimitive(pt);
                    Destroy(gp.GetComponent<Collider>());
                    gp.layer = layer;
                    gp.transform.SetParent(drone, false);
                    gp.transform.localPosition = pos;
                    gp.transform.localScale = scale;
                    gp.GetComponent<MeshRenderer>().material = Mats.Glow(col, true, true);
                }
                DronePart(PrimitiveType.Cube, Vector3.zero, new Vector3(.6f, .18f, .9f), Pal.Sonar, 0);
                DronePart(PrimitiveType.Cube, Vector3.zero, new Vector3(1.8f, .06f, .12f), Pal.DeckLight, 0);
                DronePart(PrimitiveType.Cube, Vector3.zero, new Vector3(.12f, .06f, 1.8f), Pal.DeckLight, 0);
                DronePart(PrimitiveType.Sphere, new Vector3(0, .14f, .35f), Vector3.one * .18f, Pal.Sealed, 0);
            }
            drone.gameObject.SetActive(false);
        }

        GameObject thermalVisorOverlay;
        bool droneThermalOn;
        readonly System.Collections.Generic.List<Transform> droneRotors = new System.Collections.Generic.List<Transform>();

        void ToggleDrone()
        {
            if (droneActive) { EndDrone(false); return; }
            if (Ocean.Douglas >= 6 && !Game.Has(1, 3)) { toast.Show("El dron no vuela con Douglas 6 o más (requiere Estabilizadores activos).", Pal.DeckLight); return; }
            if (Game.S.droneParts <= 0) { toast.Show("Sin repuestos de dron: solo sonar e hidrófono desde la lancha.", Pal.DeckLight); return; }
            droneActive = true;
            droneBattery = 45f;
            droneAlt = 26f;
            droneYaw = yaw;
            drone.gameObject.SetActive(true);
            drone.position = boat.position + Vector3.up * droneAlt;
            drone.rotation = Quaternion.Euler(0, droneYaw, 0);
            savedBg = cam.backgroundColor; savedClear = cam.clearFlags; savedMask = cam.cullingMask;
            SetDroneThermal(false); // Arranca en cámara real nocturna; el jugador activa FLIR con F
            toast.Show("Dron desplegado: vuela sobre el barco y pulsa F para activar la cámara térmica FLIR.", Pal.Sonar, 4.5f);
        }

        void SetDroneThermal(bool on)
        {
            droneThermalOn = on;
            thermalRoot.SetActive(on);
            if (on)
            {
                // Apaga el post-proceso azul de lancha si estaba activo para no matar el color ámbar/rojo de las personas
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (mb.GetType().Name == "ThermalVisorBoatController")
                        mb.SendMessage("SetThermalActive", false, SendMessageOptions.DontRequireReceiver);
                // Mantiene visible el barco, el mar y el dron, superponiendo la radiografía térmica FLIR encima
                cam.clearFlags = savedClear;
                cam.backgroundColor = savedBg;
                cam.cullingMask = savedMask | (1 << ThermalLayer);
                BuildThermalVisor();
            }
            else
            {
                cam.clearFlags = savedClear;
                cam.backgroundColor = savedBg;
                cam.cullingMask = savedMask;
                if (thermalVisorOverlay != null) Destroy(thermalVisorOverlay);
                if (compassPanelObj != null) compassPanelObj.SetActive(true);
            }
        }

        void BuildThermalVisor()
        {
            if (thermalVisorOverlay != null) Destroy(thermalVisorOverlay);
            if (canvasRoot == null) return;
            if (compassPanelObj != null) compassPanelObj.SetActive(false);

            thermalVisorOverlay = new GameObject("ThermalVisorOverlay");
            thermalVisorOverlay.transform.SetParent(canvasRoot, false);
            var rootRect = thermalVisorOverlay.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero; rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero; rootRect.offsetMax = Vector2.zero;

            // Tinte sutil de óptica FLIR (deja ver el barco real y resalta las firmas térmicas)
            var tint = UI.Fullscreen(thermalVisorOverlay.transform, new Color(.02f, .09f, .18f, .20f));
            tint.raycastTarget = false;

            // Retícula táctica central limpia
            var cross = UI.Rect(thermalVisorOverlay.transform, "ReticleFLIR", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-110, -70), new Vector2(110, 70));
            var cImg = cross.gameObject.AddComponent<UnityEngine.UI.Image>();
            cImg.color = new Color(0, 0, 0, 0); cImg.raycastTarget = false;
            UI.AddFrameBorder(cross, new Color(Pal.ThermHot.r, Pal.ThermHot.g, Pal.ThermHot.b, .45f));

            var topPanel = UI.Panel(thermalVisorOverlay.transform, new Vector2(.280f, .924f), new Vector2(rightCollapsed ? .674f : .642f, .988f), default, default, new Color(.01f, .04f, .10f, .90f));
            var topText = UI.Text(topPanel.transform, "CÁMARA TÉRMICA FLIR  ·  AZUL (-18°C)  |  ÁMBAR (37°C)", 15, Pal.ThermHot, TMPro.TextAlignmentOptions.Center, true);
            topText.margin = new Vector4(8, 2, 8, 2);
            topText.enableAutoSizing = true; topText.fontSizeMin = 11; topText.fontSizeMax = 15;

            var scalePanel = UI.Panel(thermalVisorOverlay.transform, new Vector2(.012f, .555f), new Vector2(.270f, .635f), default, default, new Color(.01f, .04f, .10f, .90f));
            var scaleText = UI.Text(scalePanel.transform, "<color=#38A0FF>[FRÍO -18°C]</color>  |  <color=#FFD27A>[VITAL 37°C · 3 firmas]</color>\nBodegas congeladas vs. Personas retenidas", 13.5f, Pal.Text, TMPro.TextAlignmentOptions.Center);
            scaleText.margin = new Vector4(8, 4, 8, 4);
            scaleText.enableAutoSizing = true; scaleText.fontSizeMin = 11; scaleText.fontSizeMax = 14;
        }

        void EndDrone(bool lost)
        {
            droneActive = false;
            droneThermalOn = false;
            if (drone != null) drone.gameObject.SetActive(false);
            thermalRoot.SetActive(false);
            if (thermalVisorOverlay != null) Destroy(thermalVisorOverlay);
            if (compassPanelObj != null) compassPanelObj.SetActive(true);
            cam.clearFlags = savedClear; cam.backgroundColor = savedBg; cam.cullingMask = savedMask;
            float away = Vector3.Distance(drone.position, boat.position);
            if (lost || away > 220f)
            {
                bool recovered = Random.value < .5f;
                if (!recovered) Game.S.droneParts--;
                toast.Show(recovered ? "Batería agotada lejos de la lancha, pero recuperas el dron en el mar." : "Dron perdido en el mar: -1 repuesto.", Pal.DeckLight);
            }
        }
    }
}
