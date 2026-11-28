using System;
using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>What's on someone's head.</summary>
    public enum HatStyle
    {
        None,
        Cap,
        HardHat
    }

    /// <summary>A whole outfit: colours plus the extras the dossiers talk about.</summary>
    [Serializable]
    public struct Outfit
    {
        public Color jacket;
        public Color trousers;
        public HatStyle hat;
        public Color hatColor;
        public bool backpack;
        public Color backpackColor;
        [Tooltip("A high-vis vest over the jacket.")]
        public bool vest;
        public Color vestColor;
        public bool glasses;
        [Tooltip("A tie down the front of the jacket.")]
        public bool tie;
        public Color tieColor;
        [Tooltip("An open umbrella held above the head (rain).")]
        public bool umbrella;
        public Color umbrellaColor;
    }

    /// <summary>
    /// Dresses a placeholder person: jacket, trousers, and optional extras (a cap or hard hat, a
    /// backpack, a high-vis vest, glasses, a tie, an umbrella). Civilians pick soft pastel outfits at random, sometimes
    /// with a backpack or glasses; a crowd can be given a set outfit instead (dock workers in hard
    /// hats); the target's TargetData sets the dossier's outfit. Uses per-object colour overrides,
    /// so the shared materials are never changed.
    /// </summary>
    public class NpcAppearance : MonoBehaviour
    {
        [SerializeField] Renderer[] jacket;
        [SerializeField] Renderer[] trousers;
        [SerializeField] GameObject hat;
        [SerializeField] Renderer[] hatRenderers;
        [SerializeField] GameObject hardHat;
        [SerializeField] Renderer[] hardHatRenderers;
        [SerializeField] GameObject backpack;
        [SerializeField] Renderer[] backpackRenderers;
        [SerializeField] GameObject vest;
        [SerializeField] Renderer[] vestRenderers;
        [SerializeField] GameObject glasses;
        [SerializeField] GameObject tie;
        [SerializeField] Renderer[] tieRenderers;
        [SerializeField] GameObject umbrella;
        [SerializeField] Renderer[] umbrellaRenderers;
        [Tooltip("Pick a random calm outfit on start (civilians).")]
        [SerializeField] bool randomOutfit = true;
        [Tooltip("Wear this outfit instead (set by a level builder, e.g. dock workers).")]
        [SerializeField] bool usePreset;
        [SerializeField] Outfit preset;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        // Muted colours, so the target's strong dossier colours stand out. None close to the skin's own tone
        // (0.81, 0.68, 0.53): a beige or peach top made its wearer look bare-chested through the scope
        static readonly Color[] CalmJackets =
        {
            new Color(0.62f, 0.72f, 0.78f), new Color(0.92f, 0.90f, 0.84f), new Color(0.70f, 0.66f, 0.76f),
            new Color(0.58f, 0.68f, 0.58f), new Color(0.74f, 0.52f, 0.56f), new Color(0.74f, 0.74f, 0.70f)
        };
        static readonly Color[] CalmTrousers =
        {
            new Color(0.34f, 0.36f, 0.42f), new Color(0.46f, 0.40f, 0.34f), new Color(0.30f, 0.32f, 0.30f),
            new Color(0.52f, 0.50f, 0.46f)
        };
        static readonly Color[] CalmBags =
        {
            new Color(0.45f, 0.42f, 0.38f), new Color(0.55f, 0.50f, 0.44f), new Color(0.40f, 0.44f, 0.48f)
        };

        /// <summary>The outfit being worn now (for tests and the dev readout).</summary>
        public Outfit Current { get; private set; }

        /// <summary>Raised after an outfit is put on (a character model repaints its own clothes).</summary>
        public event Action<Outfit> Changed;

        void Start()
        {
            if (usePreset) Apply(preset);
            else if (randomOutfit) Apply(RandomCalmOutfit());
        }

        /// <summary>A soft everyday outfit, now and then with a backpack or glasses.</summary>
        public static Outfit RandomCalmOutfit() => new Outfit
        {
            jacket = CalmJackets[UnityEngine.Random.Range(0, CalmJackets.Length)],
            trousers = CalmTrousers[UnityEngine.Random.Range(0, CalmTrousers.Length)],
            hat = HatStyle.None,
            backpack = UnityEngine.Random.value < 0.25f,
            backpackColor = CalmBags[UnityEngine.Random.Range(0, CalmBags.Length)],
            glasses = UnityEngine.Random.value < 0.2f
        };

        /// <summary>Set the outfit (jacket, trousers and a cap or none). Pass null for no hat.</summary>
        public void Apply(Color jacketColor, Color trousersColor, Color? hatColor) => Apply(new Outfit
        {
            jacket = jacketColor,
            trousers = trousersColor,
            hat = hatColor.HasValue ? HatStyle.Cap : HatStyle.None,
            hatColor = hatColor ?? Color.black
        });

        /// <summary>Put on a whole outfit, extras included.</summary>
        public void Apply(Outfit outfit)
        {
            randomOutfit = false;
            usePreset = false;
            Current = outfit;
            Paint(jacket, outfit.jacket);
            Paint(trousers, outfit.trousers);
            Show(hat, hatRenderers, outfit.hat == HatStyle.Cap, outfit.hatColor);
            Show(hardHat, hardHatRenderers, outfit.hat == HatStyle.HardHat, outfit.hatColor);
            Show(backpack, backpackRenderers, outfit.backpack, outfit.backpackColor);
            Show(vest, vestRenderers, outfit.vest, outfit.vestColor);
            if (glasses != null) glasses.SetActive(outfit.glasses);
            Show(tie, tieRenderers, outfit.tie, outfit.tieColor);
            Show(umbrella, umbrellaRenderers, outfit.umbrella, outfit.umbrellaColor);
            Changed?.Invoke(outfit);
        }

        static void Show(GameObject part, Renderer[] renderers, bool on, Color color)
        {
            if (part == null) return;
            part.SetActive(on);
            if (on) Paint(renderers, color);
        }

        static void Paint(Renderer[] renderers, Color color)
        {
            if (renderers == null) return;
            var block = new MaterialPropertyBlock();
            foreach (var r in renderers)
            {
                r.GetPropertyBlock(block);
                block.SetColor(BaseColor, color);
                r.SetPropertyBlock(block);
            }
        }
    }
}
