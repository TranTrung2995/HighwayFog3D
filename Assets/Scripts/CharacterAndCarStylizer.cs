using UnityEngine;

namespace HighwayFog3D
{
    public static class CharacterAndCarStylizer
    {
        public static void UpgradeCarVisuals(CarController car)
        {
            if (car == null) return;
            Transform existing = car.transform.Find("StylizedCarRoot");
            if (existing != null) return;

            Transform oldBody = car.transform.Find("BodyRoot");
            if (oldBody != null)
            {
                // Hide old boxy primitive parts (keep BodyRoot itself so CarFortressVisuals can attach upgrades!)
                Renderer[] oldRends = oldBody.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < oldRends.Length; i++)
                {
                    if (!oldRends[i].transform.IsChildOf(oldBody)) continue;
                    string n = oldRends[i].gameObject.name;
                    if (n == "Chassis" || n == "Cabin" || n == "Windshield" || n == "HeadlightL" || n == "HeadlightR")
                    {
                        oldRends[i].enabled = false;
                    }
                }
            }

            Transform parent = oldBody != null ? oldBody : car.transform;
            GameObject root = new GameObject("StylizedCarRoot");
            root.transform.SetParent(parent, false);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Texture2D metalTex = ProceduralTextures.GetArmorMetalTexture();

            Material mainPaint = MakeMat(shader, new Color(0.24f, 0.30f, 0.38f), metalTex, 0.65f, 0.45f);
            Material darkTrim = MakeMat(shader, new Color(0.11f, 0.13f, 0.16f), metalTex, 0.55f, 0.30f);
            Material hazardStripe = MakeMat(shader, new Color(0.96f, 0.58f, 0.12f), null, 0.25f, 0.55f);
            Material glassMat = MakeMat(shader, new Color(0.08f, 0.16f, 0.22f), null, 0.90f, 0.88f);
            Material headLightMat = MakeMat(shader, new Color(1.0f, 0.96f, 0.78f), null, 0f, 0.9f, new Color(1.0f, 0.92f, 0.60f) * 2.2f);
            Material tailLightMat = MakeMat(shader, new Color(1.0f, 0.18f, 0.14f), null, 0f, 0.8f, new Color(1.0f, 0.15f, 0.10f) * 1.8f);
            Material coreCyanMat = MakeMat(shader, new Color(0.22f, 0.92f, 1.0f), null, 0.3f, 0.9f, new Color(0.18f, 0.85f, 1.0f) * 2.4f);

            // Heavy armored pickup chassis
            AddBox(root.transform, "LowerHull", new Vector3(0f, 0.52f, 0f), new Vector3(2.12f, 0.48f, 4.48f), darkTrim);
            AddBox(root.transform, "MainBody", new Vector3(0f, 0.82f, 0.12f), new Vector3(2.04f, 0.44f, 4.18f), mainPaint);

            // Sloped hood + front grille + bullbar
            AddBox(root.transform, "Hood", new Vector3(0f, 0.96f, 1.38f), new Vector3(1.88f, 0.24f, 1.56f), mainPaint);
            AddBox(root.transform, "HoodStripe", new Vector3(0f, 1.09f, 1.42f), new Vector3(0.46f, 0.04f, 1.42f), hazardStripe);
            AddBox(root.transform, "Grille", new Vector3(0f, 0.76f, 2.22f), new Vector3(1.42f, 0.38f, 0.12f), darkTrim);
            AddBox(root.transform, "FrontBumper", new Vector3(0f, 0.50f, 2.28f), new Vector3(2.22f, 0.28f, 0.24f), darkTrim);
            AddBox(root.transform, "RearBumper", new Vector3(0f, 0.50f, -2.28f), new Vector3(2.18f, 0.26f, 0.22f), darkTrim);

            // Armored cab + tinted glass
            AddBox(root.transform, "Cab", new Vector3(0f, 1.34f, 0.20f), new Vector3(1.84f, 0.68f, 1.78f), mainPaint);
            AddBox(root.transform, "CabRoof", new Vector3(0f, 1.69f, 0.18f), new Vector3(1.76f, 0.09f, 1.68f), darkTrim);
            AddBox(root.transform, "Windshield", new Vector3(0f, 1.36f, 1.10f), new Vector3(1.64f, 0.44f, 0.08f), glassMat);
            AddBox(root.transform, "RearGlass", new Vector3(0f, 1.36f, -0.70f), new Vector3(1.58f, 0.36f, 0.08f), glassMat);
            AddBox(root.transform, "SideGlassL", new Vector3(-0.93f, 1.36f, 0.20f), new Vector3(0.06f, 0.38f, 1.42f), glassMat);
            AddBox(root.transform, "SideGlassR", new Vector3(0.93f, 1.36f, 0.20f), new Vector3(0.06f, 0.38f, 1.42f), glassMat);

            // Side steps & hazard accent trim
            AddBox(root.transform, "SideStripeL", new Vector3(-1.04f, 0.80f, 0.10f), new Vector3(0.05f, 0.14f, 3.60f), hazardStripe);
            AddBox(root.transform, "SideStripeR", new Vector3(1.04f, 0.80f, 0.10f), new Vector3(0.05f, 0.14f, 3.60f), hazardStripe);
            AddBox(root.transform, "SideStepL", new Vector3(-1.10f, 0.38f, 0.20f), new Vector3(0.22f, 0.08f, 1.85f), darkTrim);
            AddBox(root.transform, "SideStepR", new Vector3(1.10f, 0.38f, 0.20f), new Vector3(0.22f, 0.08f, 1.85f), darkTrim);

            // Rear cargo bed + glowing SSS Core reactor
            AddBox(root.transform, "BedWallL", new Vector3(-0.92f, 1.08f, -1.42f), new Vector3(0.18f, 0.44f, 1.56f), mainPaint);
            AddBox(root.transform, "BedWallR", new Vector3(0.92f, 1.08f, -1.42f), new Vector3(0.18f, 0.44f, 1.56f), mainPaint);
            AddBox(root.transform, "BedGate", new Vector3(0f, 1.06f, -2.14f), new Vector3(1.88f, 0.42f, 0.16f), darkTrim);
            AddBox(root.transform, "SSSCoreBase", new Vector3(0f, 1.06f, -1.42f), new Vector3(0.76f, 0.24f, 0.76f), darkTrim);
            AddBox(root.transform, "SSSCoreGlow", new Vector3(0f, 1.24f, -1.42f), new Vector3(0.46f, 0.28f, 0.46f), coreCyanMat);

            // Headlights & Taillights
            AddBox(root.transform, "LEDHeadL", new Vector3(-0.74f, 0.80f, 2.24f), new Vector3(0.36f, 0.16f, 0.08f), headLightMat);
            AddBox(root.transform, "LEDHeadR", new Vector3(0.74f, 0.80f, 2.24f), new Vector3(0.36f, 0.16f, 0.08f), headLightMat);
            AddBox(root.transform, "TailL", new Vector3(-0.78f, 0.84f, -2.22f), new Vector3(0.34f, 0.18f, 0.08f), tailLightMat);
            AddBox(root.transform, "TailR", new Vector3(0.78f, 0.84f, -2.22f), new Vector3(0.34f, 0.18f, 0.08f), tailLightMat);

            // Antenna
            AddBox(root.transform, "Antenna", new Vector3(0.78f, 2.15f, -0.58f), new Vector3(0.05f, 0.96f, 0.05f), darkTrim);

            // First-person car interior (shown when driving, hidden when outside)
            BuildCarInterior(parent, shader);

            // Upgrade wheel rims on existing 4 wheels
            if (car.wheels != null)
            {
                Material rimMat = MakeMat(shader, new Color(0.68f, 0.72f, 0.78f), null, 0.82f, 0.55f);
                for (int i = 0; i < car.wheels.Length; i++)
                {
                    Transform w = car.wheels[i];
                    if (w == null) continue;
                    w.localScale = new Vector3(0.84f, 0.30f, 0.84f);
                    if (w.Find("AlloyRim") == null)
                    {
                        GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        rim.name = "AlloyRim";
                        rim.transform.SetParent(w, false);
                        rim.transform.localScale = new Vector3(0.56f, 1.06f, 0.56f);
                        rim.GetComponent<Renderer>().sharedMaterial = rimMat;
                        Collider col = rim.GetComponent<Collider>();
                        if (col != null) Object.Destroy(col);
                    }
                }
            }
        }

        public static void UpgradePlayerVisuals(PlayerController player)
        {
            if (player == null) return;
            if (player.transform.Find("StylizedHeroRoot") != null) return;

            // Hide old plain capsule/sphere/cube
            Renderer[] oldRends = player.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < oldRends.Length; i++)
            {
                string n = oldRends[i].gameObject.name;
                if (n == "Body" || n == "Head" || n == "Backpack")
                {
                    oldRends[i].enabled = false;
                }
            }

            GameObject root = new GameObject("StylizedHeroRoot");
            root.transform.SetParent(player.transform, false);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Material jacketMat = MakeMat(shader, new Color(0.18f, 0.22f, 0.28f), null, 0.18f, 0.38f);
            Material armorPadMat = MakeMat(shader, new Color(0.95f, 0.56f, 0.14f), null, 0.35f, 0.45f);
            Material pantsMat = MakeMat(shader, new Color(0.14f, 0.16f, 0.19f), null, 0.08f, 0.25f);
            Material bootMat = MakeMat(shader, new Color(0.26f, 0.19f, 0.13f), null, 0.10f, 0.25f);
            Material skinMat = MakeMat(shader, new Color(0.92f, 0.76f, 0.62f), null, 0f, 0.30f);
            Material helmetMat = MakeMat(shader, new Color(0.15f, 0.18f, 0.22f), null, 0.55f, 0.50f);
            Material visorCyanMat = MakeMat(shader, new Color(0.22f, 0.92f, 1.0f), null, 0.3f, 0.9f, new Color(0.18f, 0.85f, 1.0f) * 2.2f);
            Material bagMat = MakeMat(shader, new Color(0.26f, 0.33f, 0.22f), null, 0.1f, 0.25f);
            Material gunMat = MakeMat(shader, new Color(0.14f, 0.16f, 0.18f), null, 0.78f, 0.55f);

            // Legs & Boots
            AddBox(root.transform, "LegL", new Vector3(-0.18f, 0.44f, 0f), new Vector3(0.22f, 0.58f, 0.24f), pantsMat);
            AddBox(root.transform, "LegR", new Vector3(0.18f, 0.44f, 0f), new Vector3(0.22f, 0.58f, 0.24f), pantsMat);
            AddBox(root.transform, "BootL", new Vector3(-0.18f, 0.11f, 0.06f), new Vector3(0.24f, 0.22f, 0.34f), bootMat);
            AddBox(root.transform, "BootR", new Vector3(0.18f, 0.11f, 0.06f), new Vector3(0.24f, 0.22f, 0.34f), bootMat);

            // Armored tactical torso & belt
            AddBox(root.transform, "Torso", new Vector3(0f, 1.02f, 0f), new Vector3(0.62f, 0.68f, 0.38f), jacketMat);
            AddBox(root.transform, "ChestPlate", new Vector3(0f, 1.08f, 0.18f), new Vector3(0.50f, 0.42f, 0.10f), helmetMat);
            AddBox(root.transform, "Belt", new Vector3(0f, 0.72f, 0f), new Vector3(0.66f, 0.12f, 0.42f), armorPadMat);

            // Shoulder armor pads & arms
            AddBox(root.transform, "ShoulderL", new Vector3(-0.40f, 1.24f, 0f), new Vector3(0.24f, 0.22f, 0.30f), armorPadMat);
            AddBox(root.transform, "ShoulderR", new Vector3(0.40f, 1.24f, 0f), new Vector3(0.24f, 0.22f, 0.30f), armorPadMat);
            AddBox(root.transform, "ArmL", new Vector3(-0.40f, 0.96f, 0.08f), new Vector3(0.18f, 0.44f, 0.18f), jacketMat);
            AddBox(root.transform, "ArmR", new Vector3(0.38f, 0.98f, 0.22f), new Vector3(0.18f, 0.18f, 0.46f), jacketMat);

            // Hero head + tactical helmet + glowing cyan visor
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "HeroHead";
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.56f, 0f);
            head.transform.localScale = new Vector3(0.44f, 0.44f, 0.44f);
            head.GetComponent<Renderer>().sharedMaterial = skinMat;
            Object.Destroy(head.GetComponent<Collider>());

            AddBox(root.transform, "Helmet", new Vector3(0f, 1.66f, -0.02f), new Vector3(0.48f, 0.26f, 0.48f), helmetMat);
            AddBox(root.transform, "VisorGoggles", new Vector3(0f, 1.58f, 0.21f), new Vector3(0.36f, 0.11f, 0.08f), visorCyanMat);

            // Survival backpack with SSS energy cell
            AddBox(root.transform, "PackBody", new Vector3(0f, 1.06f, -0.30f), new Vector3(0.48f, 0.56f, 0.26f), bagMat);
            AddBox(root.transform, "PackRoll", new Vector3(0f, 1.38f, -0.30f), new Vector3(0.50f, 0.14f, 0.18f), armorPadMat);
            AddBox(root.transform, "PackCore", new Vector3(0f, 1.06f, -0.44f), new Vector3(0.14f, 0.30f, 0.06f), visorCyanMat);

            // Weapon held forward in right hand
            AddBox(root.transform, "GunBody", new Vector3(0.38f, 1.00f, 0.54f), new Vector3(0.12f, 0.16f, 0.46f), gunMat);
            AddBox(root.transform, "GunBarrel", new Vector3(0.38f, 1.02f, 0.84f), new Vector3(0.06f, 0.07f, 0.34f), helmetMat);
        }

        private static void BuildCarInterior(Transform parent, Shader shader)
        {
            if (parent.Find("CarInteriorRoot") != null) return;

            GameObject interior = new GameObject("CarInteriorRoot");
            interior.transform.SetParent(parent, false);
            // Spacious wider & taller cabin interior for comfortable first-person movement
            interior.transform.localScale = new Vector3(1.42f, 1.15f, 1.18f);

            Material dashMat = MakeMat(shader, new Color(0.11f, 0.11f, 0.10f), null, 0.22f, 0.24f);
            Material armorBarMat = MakeMat(shader, new Color(0.20f, 0.16f, 0.13f), null, 0.65f, 0.30f);
            Material cageMat = MakeMat(shader, new Color(0.13f, 0.11f, 0.09f), null, 0.70f, 0.28f);
            Material rustFrameMat = MakeMat(shader, new Color(0.28f, 0.19f, 0.13f), null, 0.50f, 0.22f);
            Material seatMat = MakeMat(shader, new Color(0.24f, 0.18f, 0.14f), null, 0.06f, 0.22f);
            Material seatTrimMat = MakeMat(shader, new Color(0.14f, 0.11f, 0.09f), null, 0.18f, 0.25f);
            Material floorMat = MakeMat(shader, new Color(0.18f, 0.15f, 0.12f), null, 0.45f, 0.22f);
            Material wheelMat = MakeMat(shader, new Color(0.08f, 0.08f, 0.08f), null, 0.25f, 0.40f);
            Material ventMat = MakeMat(shader, new Color(0.06f, 0.06f, 0.06f), null, 0.30f, 0.20f);
            Material gaugeAmber = MakeMat(shader, new Color(0.95f, 0.62f, 0.18f), null, 0.15f, 0.6f, new Color(0.95f, 0.54f, 0.12f) * 1.1f);
            Material gaugeCyan = MakeMat(shader, new Color(0.32f, 0.88f, 0.92f), null, 0.15f, 0.6f, new Color(0.25f, 0.80f, 0.86f) * 1.0f);
            Material mirrorMat = MakeMat(shader, new Color(0.50f, 0.54f, 0.58f), null, 0.92f, 0.88f);

            // Corrugated metal cabin floor with center walkway
            AddBox(interior.transform, "InteriorFloor", new Vector3(0f, 0.82f, 0.18f), new Vector3(1.74f, 0.06f, 1.66f), floorMat);
            for (int r = -2; r <= 2; r++)
            {
                AddBox(interior.transform, $"FloorRib_{r}", new Vector3(r * 0.09f, 0.855f, 0.12f), new Vector3(0.025f, 0.015f, 1.25f), armorBarMat);
            }

            // Heavy lower armored door panels
            AddBox(interior.transform, "DoorInnerL", new Vector3(-0.87f, 1.02f, 0.18f), new Vector3(0.08f, 0.40f, 1.60f), rustFrameMat);
            AddBox(interior.transform, "DoorInnerR", new Vector3(0.87f, 1.02f, 0.18f), new Vector3(0.08f, 0.40f, 1.60f), rustFrameMat);

            // Thick bolted A-pillars, B-pillars & windshield frame
            AddBox(interior.transform, "APillarL", new Vector3(-0.84f, 1.40f, 0.98f), new Vector3(0.11f, 0.66f, 0.11f), armorBarMat);
            AddBox(interior.transform, "APillarR", new Vector3(0.84f, 1.40f, 0.98f), new Vector3(0.11f, 0.66f, 0.11f), armorBarMat);
            AddBox(interior.transform, "BPillarL", new Vector3(-0.86f, 1.40f, -0.34f), new Vector3(0.09f, 0.66f, 0.12f), armorBarMat);
            AddBox(interior.transform, "BPillarR", new Vector3(0.86f, 1.40f, -0.34f), new Vector3(0.09f, 0.66f, 0.12f), armorBarMat);
            AddBox(interior.transform, "TopWindshieldBar", new Vector3(0f, 1.66f, 0.98f), new Vector3(1.78f, 0.08f, 0.13f), armorBarMat);
            AddBox(interior.transform, "BotWindshieldBar", new Vector3(0f, 1.21f, 0.99f), new Vector3(1.76f, 0.06f, 0.11f), armorBarMat);

            // Horizontal armored louver bars across front windshield (spaced for clear road view)
            AddBox(interior.transform, "FrontArmorBarTop", new Vector3(0f, 1.56f, 1.00f), new Vector3(1.66f, 0.028f, 0.04f), armorBarMat);
            AddBox(interior.transform, "FrontArmorBarMid", new Vector3(0f, 1.32f, 1.00f), new Vector3(1.66f, 0.024f, 0.04f), armorBarMat);
            // Vertical welded center brace on windshield
            AddBox(interior.transform, "FrontCenterBrace", new Vector3(0.04f, 1.44f, 1.00f), new Vector3(0.04f, 0.44f, 0.045f), rustFrameMat);

            // Armored wire-mesh cages on left & right side windows
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * 0.87f;
                string tag = side < 0 ? "L" : "R";
                // Horizontal cage bars
                for (int h = 0; h < 3; h++)
                {
                    AddBox(interior.transform, $"SideCageH_{tag}_{h}", new Vector3(sx, 1.30f + h * 0.12f, 0.32f), new Vector3(0.02f, 0.018f, 1.24f), cageMat);
                }
                // Vertical cage bars
                for (int v = 0; v < 5; v++)
                {
                    AddBox(interior.transform, $"SideCageV_{tag}_{v}", new Vector3(sx, 1.43f, -0.18f + v * 0.25f), new Vector3(0.02f, 0.42f, 0.018f), cageMat);
                }
            }

            // Rear-view mirror hanging from top windshield frame
            AddBox(interior.transform, "MirrorStem", new Vector3(0f, 1.60f, 0.91f), new Vector3(0.03f, 0.10f, 0.03f), armorBarMat);
            AddBox(interior.transform, "RearViewMirror", new Vector3(0f, 1.54f, 0.88f), new Vector3(0.28f, 0.085f, 0.03f), mirrorMat);

            // Boxy industrial dashboard with recessed AC vents & grab handle
            AddBox(interior.transform, "DashMain", new Vector3(0f, 1.08f, 0.84f), new Vector3(1.72f, 0.30f, 0.48f), dashMat);
            AddBox(interior.transform, "DashTopShelf", new Vector3(0f, 1.23f, 0.86f), new Vector3(1.68f, 0.03f, 0.38f), seatTrimMat);
            AddBox(interior.transform, "VentL", new Vector3(-0.72f, 1.15f, 0.60f), new Vector3(0.14f, 0.14f, 0.03f), ventMat);
            AddBox(interior.transform, "VentMidL", new Vector3(-0.08f, 1.15f, 0.60f), new Vector3(0.12f, 0.13f, 0.03f), ventMat);
            AddBox(interior.transform, "VentMidR", new Vector3(0.16f, 1.15f, 0.60f), new Vector3(0.12f, 0.13f, 0.03f), ventMat);
            AddBox(interior.transform, "VentR", new Vector3(0.72f, 1.15f, 0.60f), new Vector3(0.14f, 0.14f, 0.03f), ventMat);
            // Passenger grab bar
            AddBox(interior.transform, "GrabBar", new Vector3(0.45f, 1.16f, 0.56f), new Vector3(0.38f, 0.035f, 0.04f), armorBarMat);

            // Driver squared-off instrument hood & glowing gauges
            AddBox(interior.transform, "DashHood", new Vector3(-0.40f, 1.26f, 0.79f), new Vector3(0.50f, 0.12f, 0.30f), dashMat);
            AddBox(interior.transform, "GaugeBack", new Vector3(-0.40f, 1.19f, 0.635f), new Vector3(0.44f, 0.13f, 0.03f), ventMat);
            AddBox(interior.transform, "GaugeSpeed", new Vector3(-0.51f, 1.19f, 0.62f), new Vector3(0.11f, 0.085f, 0.02f), gaugeCyan);
            AddBox(interior.transform, "GaugeRpm", new Vector3(-0.39f, 1.19f, 0.62f), new Vector3(0.08f, 0.065f, 0.02f), gaugeAmber);
            AddBox(interior.transform, "GaugeFuel", new Vector3(-0.28f, 1.19f, 0.62f), new Vector3(0.09f, 0.075f, 0.02f), gaugeAmber);

            // Low floor shifter (leaving open center walkway like the armored truck)
            AddBox(interior.transform, "ShifterBase", new Vector3(0.04f, 0.90f, 0.58f), new Vector3(0.22f, 0.12f, 0.24f), dashMat);
            AddBox(interior.transform, "GearStick", new Vector3(0.04f, 1.07f, 0.56f), new Vector3(0.03f, 0.24f, 0.03f), armorBarMat);
            AddBox(interior.transform, "GearKnob", new Vector3(0.04f, 1.19f, 0.56f), new Vector3(0.065f, 0.065f, 0.065f), rustFrameMat);

            // Steering column & rugged 3-spoke steering wheel on left side (static, no animation)
            AddBox(interior.transform, "SteeringColumn", new Vector3(-0.40f, 1.14f, 0.66f), new Vector3(0.10f, 0.10f, 0.26f), dashMat);
            GameObject wheel = new GameObject("SteeringWheel");
            wheel.transform.SetParent(interior.transform, false);
            wheel.transform.localPosition = new Vector3(-0.40f, 1.18f, 0.52f);
            wheel.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);

            AddBox(wheel.transform, "WheelHub", Vector3.zero, new Vector3(0.14f, 0.11f, 0.065f), dashMat);
            AddBox(wheel.transform, "SpokeL", new Vector3(-0.11f, 0f, 0f), new Vector3(0.15f, 0.04f, 0.04f), armorBarMat);
            AddBox(wheel.transform, "SpokeR", new Vector3(0.11f, 0f, 0f), new Vector3(0.15f, 0.04f, 0.04f), armorBarMat);
            AddBox(wheel.transform, "SpokeD", new Vector3(0f, -0.10f, 0f), new Vector3(0.04f, 0.15f, 0.04f), armorBarMat);
            // Outer rim (octagonal chunky feel)
            AddBox(wheel.transform, "RimTop", new Vector3(0f, 0.18f, 0f), new Vector3(0.24f, 0.042f, 0.042f), wheelMat);
            AddBox(wheel.transform, "RimBot", new Vector3(0f, -0.18f, 0f), new Vector3(0.24f, 0.042f, 0.042f), wheelMat);
            AddBox(wheel.transform, "RimL", new Vector3(-0.18f, 0f, 0f), new Vector3(0.042f, 0.24f, 0.042f), wheelMat);
            AddBox(wheel.transform, "RimR", new Vector3(0.18f, 0f, 0f), new Vector3(0.042f, 0.24f, 0.042f), wheelMat);
            AddBox(wheel.transform, "RimTopMarker", new Vector3(0f, 0.18f, -0.01f), new Vector3(0.05f, 0.046f, 0.046f), gaugeAmber);

            // Bulky weathered brown leather driver & passenger seats (with open walkway between them)
            AddBox(interior.transform, "SeatBaseL", new Vector3(-0.44f, 0.96f, 0.02f), new Vector3(0.56f, 0.20f, 0.54f), seatMat);
            AddBox(interior.transform, "SeatBackL", new Vector3(-0.44f, 1.28f, -0.22f), new Vector3(0.54f, 0.60f, 0.14f), seatMat);
            AddBox(interior.transform, "SeatStrapL", new Vector3(-0.44f, 1.26f, -0.29f), new Vector3(0.46f, 0.06f, 0.04f), seatTrimMat);
            AddBox(interior.transform, "HeadrestL", new Vector3(-0.44f, 1.60f, -0.24f), new Vector3(0.28f, 0.16f, 0.11f), seatTrimMat);

            AddBox(interior.transform, "SeatBaseR", new Vector3(0.46f, 0.96f, 0.02f), new Vector3(0.56f, 0.20f, 0.54f), seatMat);
            AddBox(interior.transform, "SeatBackR", new Vector3(0.46f, 1.28f, -0.22f), new Vector3(0.54f, 0.60f, 0.14f), seatMat);
            AddBox(interior.transform, "SeatStrapR", new Vector3(0.46f, 1.26f, -0.29f), new Vector3(0.46f, 0.06f, 0.04f), seatTrimMat);
            AddBox(interior.transform, "HeadrestR", new Vector3(0.46f, 1.60f, -0.24f), new Vector3(0.28f, 0.16f, 0.11f), seatTrimMat);

            // Overhead sun visors & interior roof trim
            AddBox(interior.transform, "SunVisorL", new Vector3(-0.42f, 1.62f, 0.88f), new Vector3(0.42f, 0.03f, 0.14f), seatTrimMat);
            AddBox(interior.transform, "SunVisorR", new Vector3(0.42f, 1.62f, 0.88f), new Vector3(0.42f, 0.03f, 0.14f), seatTrimMat);

            // Dashboard switches, glovebox, armrests, speakers & handbrake
            AddBox(interior.transform, "Glovebox", new Vector3(0.45f, 1.01f, 0.60f), new Vector3(0.44f, 0.15f, 0.03f), seatTrimMat);
            AddBox(interior.transform, "ArmrestL", new Vector3(-0.82f, 1.12f, 0.20f), new Vector3(0.08f, 0.06f, 0.42f), seatMat);
            AddBox(interior.transform, "ArmrestR", new Vector3(0.82f, 1.12f, 0.20f), new Vector3(0.08f, 0.06f, 0.42f), seatMat);
            AddBox(interior.transform, "SpeakerL", new Vector3(-0.82f, 0.96f, 0.48f), new Vector3(0.04f, 0.18f, 0.18f), ventMat);
            AddBox(interior.transform, "SpeakerR", new Vector3(0.82f, 0.96f, 0.48f), new Vector3(0.04f, 0.18f, 0.18f), ventMat);
            AddBox(interior.transform, "Handbrake", new Vector3(-0.08f, 0.96f, 0.26f), new Vector3(0.035f, 0.05f, 0.24f), armorBarMat);
            for (int b = 0; b < 4; b++)
            {
                AddBox(interior.transform, $"DashSwitch_{b}", new Vector3(-0.18f + b * 0.065f, 1.04f, 0.595f), new Vector3(0.035f, 0.045f, 0.025f), b % 2 == 0 ? gaugeAmber : armorBarMat);
            }

            // Rear armored bulkhead wall with small barred rear window
            AddBox(interior.transform, "RearWallLower", new Vector3(0f, 1.08f, -0.66f), new Vector3(1.74f, 0.48f, 0.08f), rustFrameMat);
            AddBox(interior.transform, "RearWallTop", new Vector3(0f, 1.62f, -0.66f), new Vector3(1.74f, 0.14f, 0.08f), armorBarMat);
            AddBox(interior.transform, "RearBarH", new Vector3(0f, 1.41f, -0.66f), new Vector3(1.56f, 0.03f, 0.04f), cageMat);
            for (int rv = -2; rv <= 2; rv++)
            {
                AddBox(interior.transform, $"RearBarV_{rv}", new Vector3(rv * 0.30f, 1.41f, -0.66f), new Vector3(0.03f, 0.32f, 0.04f), cageMat);
            }

            // Crystal Socket Board on center dashboard (place Lv1..Lv5 crystals to upgrade car!)
            GameObject socketBoard = new GameObject("CrystalSocketBoard");
            socketBoard.transform.SetParent(interior.transform, false);
            socketBoard.transform.localPosition = new Vector3(0.04f, 1.24f, 0.62f);
            socketBoard.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            AddBox(socketBoard.transform, "BoardFrame", Vector3.zero, new Vector3(0.32f, 0.19f, 0.06f), armorBarMat);
            AddBox(socketBoard.transform, "SocketRecess", new Vector3(0f, 0.0f, -0.028f), new Vector3(0.24f, 0.13f, 0.02f), ventMat);
            AddBox(socketBoard.transform, "SocketTrimTop", new Vector3(0f, 0.08f, -0.032f), new Vector3(0.26f, 0.018f, 0.015f), gaugeCyan);
            AddBox(socketBoard.transform, "SocketTrimBot", new Vector3(0f, -0.08f, -0.032f), new Vector3(0.26f, 0.018f, 0.015f), gaugeAmber);

            // 3D Crystal Gem inside the socket (colored & scaled dynamically by carLevel!)
            GameObject gem = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gem.name = "SocketCrystalGem";
            gem.transform.SetParent(socketBoard.transform, false);
            gem.transform.localPosition = new Vector3(0f, 0f, -0.045f);
            gem.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            gem.transform.localScale = new Vector3(0.06f, 0.06f, 0.06f);
            gem.GetComponent<Renderer>().sharedMaterial = MakeMat(shader, new Color(0.18f, 0.20f, 0.22f), null, 0.4f, 0.8f);
            Collider gc = gem.GetComponent<Collider>();
            if (gc != null) Object.Destroy(gc);

            // Start hidden until camera enters driving mode
            interior.SetActive(false);
        }

        private static Material MakeMat(Shader shader, Color color, Texture2D tex, float metallic, float smoothness, Color? emission = null)
        {
            Material mat = new Material(shader) { color = color };
            if (tex != null) mat.mainTexture = tex;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            return mat;
        }

        private static GameObject AddBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            return go;
        }
    }
}
