using UnityEngine;

namespace SniperGame.NPC
{
    /// <summary>
    /// Who the target is: name, dossier text and clothing. Shown in the briefing (step e) and
    /// applied to the target's placeholder body. One asset per target in Assets/_Game/Data/Targets.
    /// </summary>
    [CreateAssetMenu(menuName = "SniperGame/Target Profile", fileName = "Target")]
    public class TargetProfile : ScriptableObject
    {
        public string targetName = "Instructor Kessler";
        [TextArea(2, 5)]
        public string description = "Red jacket, black cap, carries a clipboard. Stops at the bus shelter for about 20 s every lap.";

        [Header("Clothing")]
        public Color jacketColor = new Color(0.78f, 0.16f, 0.14f);
        public Color trousersColor = new Color(0.22f, 0.22f, 0.26f);
        public bool wearsHat = true;
        [Tooltip("A cap or a hard hat (when Wears Hat is on).")]
        public HatStyle hatStyle = HatStyle.Cap;
        public Color hatColor = new Color(0.08f, 0.08f, 0.09f);
        public bool backpack;
        public Color backpackColor = new Color(0.50f, 0.50f, 0.52f);
        [Tooltip("A high-vis vest over the jacket.")]
        public bool vest;
        public Color vestColor = new Color(0.95f, 0.95f, 0.90f);
        public bool glasses;
        public bool tie;
        public Color tieColor = new Color(0.20f, 0.35f, 0.70f);
        public bool umbrella;
        public Color umbrellaColor = new Color(0.98f, 0.82f, 0.18f);
        [Tooltip("Something extra to look for that isn't modelled (a clipboard): dossier text only.")]
        public string accessory = "Clipboard";

        /// <summary>The whole outfit, as NpcAppearance puts it on.</summary>
        public Outfit Outfit => new Outfit
        {
            jacket = jacketColor,
            trousers = trousersColor,
            hat = wearsHat ? (hatStyle == HatStyle.None ? HatStyle.Cap : hatStyle) : HatStyle.None,
            hatColor = hatColor,
            backpack = backpack,
            backpackColor = backpackColor,
            vest = vest,
            vestColor = vestColor,
            glasses = glasses,
            tie = tie,
            tieColor = tieColor,
            umbrella = umbrella,
            umbrellaColor = umbrellaColor
        };

        [Header("Movement")]
        [Tooltip("Walks with a limp in the left leg (so you can tell him by how he moves).")]
        public bool limp;
        [Tooltip("Normal walking speed in m/s.")]
        public float walkSpeed = 1.3f;
        [Tooltip("Running speed when escaping, in m/s.")]
        public float escapeSpeed = 4.5f;
    }
}
