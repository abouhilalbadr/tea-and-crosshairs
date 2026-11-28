using SniperGame.Core;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SniperGame.UI
{
    /// <summary>
    /// A row of buttons for choosing the difficulty (Calm, Normal, Focus) with a one-line description
    /// of the chosen one. The choice is saved. Used on the dossier (and later the safehouse map).
    /// </summary>
    public class DifficultyPicker : MonoBehaviour
    {
        [Tooltip("One button per difficulty, in the catalog's order.")]
        [SerializeField] Button[] buttons = new Button[0];
        [SerializeField] TMP_Text description;
        [SerializeField] Color chosenColor = new Color(0.89f, 0.63f, 0.31f);
        [SerializeField] Color otherColor = new Color(0.90f, 0.85f, 0.75f);

        void Awake()
        {
            var catalog = Difficulty.Catalog;
            for (int i = 0; i < buttons.Length; i++)
            {
                var profile = catalog != null && i < catalog.profiles.Length ? catalog.profiles[i] : null;
                var label = buttons[i].GetComponentInChildren<TMP_Text>();
                if (label != null && profile != null) label.text = profile.displayName;
                buttons[i].onClick.AddListener(() => Choose(profile));
            }
        }

        void OnEnable()
        {
            Difficulty.Changed += OnChanged;
            Refresh();
        }

        void OnDisable() => Difficulty.Changed -= OnChanged;

        void OnChanged(DifficultyProfile _) => Refresh();

        public void Choose(DifficultyProfile profile)
        {
            Difficulty.Set(profile);
            Refresh();
        }

        void Refresh()
        {
            var catalog = Difficulty.Catalog;
            var current = Difficulty.Current;
            for (int i = 0; i < buttons.Length; i++)
            {
                bool chosen = catalog != null && i < catalog.profiles.Length && catalog.profiles[i] == current;
                if (buttons[i].targetGraphic != null) buttons[i].targetGraphic.color = chosen ? chosenColor : otherColor;
            }
            if (description != null) description.text = current != null ? current.description : "";
        }
    }
}
