using SniperGame.Combat;
using SniperGame.Vehicles;
using UnityEngine;
using static SniperGame.Editor.EditorAssetUtil;
using static SniperGame.Editor.GreyboxKit;

namespace SniperGame.Editor
{
    /// <summary>
    /// Cars for the level builders: a body that stops bullets, glass windows (GlassPane), four wheels that
    /// count as tyres, three passenger seats, and door spots on both sides for getting in and out. Faces +Z.
    /// A Vehicle component ties it together; a Convoy drives it. What you see is a car from Kenney's Car Kit
    /// (KenneyCar) in the car's paint, with a seated driver; the greybox parts underneath keep their colliders
    /// (body, tyres, windows), and the model's glass rides under each window so it breaks with it.
    /// </summary>
    public static class VehicleBuilder
    {
        /// <summary>A sedan, or (<paramref name="suv"/>) a taller SUV; <paramref name="model"/> picks another Kenney car ("taxi", "police").</summary>
        public static Vehicle Car(Transform parent, string name, Color paint, bool suv, string model = null)
        {
            var car = new GameObject(name).transform;
            car.SetParent(parent);

            float roof = suv ? 2.0f : 1.6f;
            float sill = 1.15f; // top of the body, bottom of the windows
            var body = GetMaterial($"Car_{ColorUtility.ToHtmlStringRGB(paint)}", paint);
            var trim = GetMaterial("Car_Trim", new Color(0.15f, 0.15f, 0.17f));
            var glass = GetGlassMaterial("Car_Glass", new Color(0.55f, 0.68f, 0.78f, 0.35f));
            var tyre = GetMaterial("Hotel_Tyre", new Color(0.12f, 0.12f, 0.13f));

            Part(car, "Body", new Vector3(0f, 0.65f, 0f), new Vector3(2f, 1f, 4.6f), body); // low enough to hide a passenger's legs
            Part(car, "Roof", new Vector3(0f, roof, -0.2f), new Vector3(1.84f, 0.1f, 2.6f), body);
            foreach (var x in new[] { -0.9f, 0.9f })
                foreach (var z in new[] { -1.45f, 1.05f })
                    Part(car, "Pillar", new Vector3(x, (sill + roof) / 2f, z), new Vector3(0.08f, roof - sill, 0.08f), trim);

            // Windows: both sides, windscreen and rear window
            float h = roof - sill, y = (sill + roof) / 2f;
            Window(car, "Window Left", new Vector3(-0.91f, y, -0.2f), new Vector3(0.04f, h, 2.4f), glass);
            Window(car, "Window Right", new Vector3(0.91f, y, -0.2f), new Vector3(0.04f, h, 2.4f), glass);
            Window(car, "Windscreen", new Vector3(0f, y, 1.08f), new Vector3(1.76f, h, 0.04f), glass);
            Window(car, "Rear Window", new Vector3(0f, y, -1.48f), new Vector3(1.76f, h, 0.04f), glass);

            foreach (var x in new[] { -0.95f, 0.95f })
                foreach (var z in new[] { -1.45f, 1.45f })
                {
                    var wheel = Block(car, "Tyre", Vector3.zero, new Vector3(0.76f, 0.13f, 0.76f), tyre, PrimitiveType.Cylinder);
                    wheel.transform.localPosition = new Vector3(x, 0.38f, z);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    wheel.AddComponent<Tyre>();
                }

            // A driver (just a shape; never a target)
            var skin = GetMaterial("Debug_Skin", new Color(0.93f, 0.80f, 0.66f));
            Part(car, "Driver", new Vector3(-0.45f, sill + 0.2f, 0.45f), new Vector3(0.45f, 0.5f, 0.35f), GetMaterial("Car_DriverJacket", new Color(0.25f, 0.27f, 0.32f)), PrimitiveType.Capsule);
            Part(car, "Driver Head", new Vector3(-0.45f, sill + 0.6f, 0.45f), Vector3.one * 0.24f, skin, PrimitiveType.Sphere);

            // Seats: a passenger's feet go here, just below the ground, so the body hides the legs and the
            // head and shoulders show in the window (a standing figure's head is 1.62 m above its feet)
            float seatY = sill + 0.3f - 1.62f;
            var seats = new[]
            {
                Marker(car, "Seat Front Right", new Vector3(0.45f, seatY, 0.45f)),
                Marker(car, "Seat Rear Left", new Vector3(-0.45f, seatY, -0.7f)),
                Marker(car, "Seat Rear Right", new Vector3(0.45f, seatY, -0.7f))
            };
            // Where a passenger gets in and out, on either side, facing the car
            Marker(car, "Door Left", new Vector3(-1.7f, 0f, -0.7f)).localRotation = Quaternion.LookRotation(Vector3.right);
            Marker(car, "Door Right", new Vector3(1.7f, 0f, -0.7f)).localRotation = Quaternion.LookRotation(Vector3.left);

            var vehicle = car.gameObject.AddComponent<Vehicle>();
            SetRefArray(vehicle, "seats", seats);
            DressInModel(car, model ?? (suv ? "suv" : "sedan"), paint);
            return vehicle;
        }

        /// <summary>
        /// Puts the Kenney car over the greybox one: the placeholder's look goes, its colliders stay. The tyres and
        /// windows move onto the model's wheels and glass, so what you see is what you can shoot.
        /// </summary>
        static void DressInModel(Transform car, string modelName, Color paint)
        {
            float height = modelName == "suv" ? 1.9f : modelName == "taxi" ? 1.8f : 1.6f; // the taxi's includes its roof sign
            var model = KenneyCar.Dress(car, modelName, paint, 2f, height, 4.6f).transform;

            foreach (var part in new[] { "Roof", "Pillar", "Driver", "Driver Head" })
                while (car.Find(part) != null) Object.DestroyImmediate(car.Find(part).gameObject); // trim only, no colliders
            ArtKit.StripRenderers(car.Find("Body").gameObject);
            foreach (Transform child in car)
            {
                var tyre = child.GetComponent<Tyre>();
                if (tyre == null) continue;
                ArtKit.StripRenderers(child.gameObject);
                var p = child.localPosition;
                var wheel = model.Find($"wheel-{(p.z > 0f ? "front" : "back")}-{(p.x < 0f ? "left" : "right")}");
                if (wheel == null) continue;
                var centre = KenneyCar.BoundsIn(car, wheel.GetComponent<MeshFilter>()).center;
                child.localPosition = new Vector3(p.x, centre.y, centre.z); // still at the side, so a shot meets it before the body
            }

            // Each window takes the size of the model's glass, which rides under it so it shatters (and hides) with it
            foreach (var pane in KenneyCar.Windows)
            {
                var window = car.Find(pane);
                var glass = model.Find(pane);
                ArtKit.StripRenderers(window.gameObject);
                if (glass == null) continue;
                var box = KenneyCar.BoundsIn(car, glass.GetComponent<MeshFilter>());
                window.localPosition = box.center;
                window.localScale = Vector3.Max(box.size, Vector3.one * 0.04f);
                glass.SetParent(window, true);
            }
            CarGlass.AddShine(car); // so the windows read as glass, not as open holes
            CarGlass.CloseUpperBody(car); // and the metal round them stops bullets: the only way in is through glass

            // The kit cars only have glass at the front of the cabin, so everyone sits behind it (the back seats
            // at its back edge), where you can see them and a shot through the window reaches them. A little
            // higher than the greybox seats, so seated feet stay inside the kit's high-riding body.
            float middle = car.Find("Window Left").localPosition.z;
            const float seatY = -0.09f;
            foreach (Transform child in car)
            {
                if (!child.name.StartsWith("Seat ")) continue;
                child.localPosition = new Vector3(child.localPosition.x, seatY, child.name.Contains("Rear") ? middle - 0.35f : middle);
            }
            PeopleDresser.SeatedFigure(car, new Vector3(-0.45f, seatY, middle), car.name.GetHashCode());
        }

        static void Window(Transform car, string name, Vector3 local, Vector3 scale, Material glass)
        {
            var pane = Part(car, name, local, scale, glass, keepCollider: true);
            pane.layer = GlassPane.Layer;
            pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pane.AddComponent<GlassPane>();
        }

        static Transform Marker(Transform car, string name, Vector3 local)
        {
            var go = new GameObject(name).transform;
            go.SetParent(car, false);
            go.localPosition = local;
            return go;
        }

        static GameObject Part(Transform parent, string name, Vector3 local, Vector3 scale, Material mat,
            PrimitiveType shape = PrimitiveType.Cube, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = name;
            if (!keepCollider && name != "Body") Object.DestroyImmediate(go.GetComponent<Collider>()); // the body stops bullets; trim doesn't
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
