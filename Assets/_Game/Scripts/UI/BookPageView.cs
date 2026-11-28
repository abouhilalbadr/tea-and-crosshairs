using System.Collections.Generic;
using SniperGame.Mission;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SniperGame.UI
{
    /// <summary>One side of the open journal book: shows a BookPage, or stays blank.</summary>
    public class BookPageView : MonoBehaviour
    {
        [SerializeField] TMP_Text date;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text body;
        [Tooltip("Stamp badges are copied from this (hidden) template into its parent row.")]
        [SerializeField] Graphic stampTemplate;
        [SerializeField] Color stampColor = new Color(0.89f, 0.63f, 0.31f);
        [SerializeField] Color messyColor = new Color(0.75f, 0.42f, 0.35f);

        readonly List<GameObject> badges = new List<GameObject>();

        public string Title => title.text;
        public string BodyText => body.text;

        void Awake() => stampTemplate.gameObject.SetActive(false);

        /// <summary>Show a page; null leaves this side of the book blank.</summary>
        public void Show(BookPage page)
        {
            date.text = page?.date ?? "";
            title.text = page?.title ?? "";
            body.text = page?.body ?? "";

            foreach (var badge in badges) Destroy(badge);
            badges.Clear();
            if (page == null) return;
            foreach (var stamp in page.stamps)
            {
                var badge = Instantiate(stampTemplate, stampTemplate.transform.parent);
                badge.gameObject.SetActive(true);
                badge.color = stamp == Stamp.Messy ? messyColor : stampColor;
                badge.GetComponentInChildren<TMP_Text>().text = StampRules.Title(stamp);
                badges.Add(badge.gameObject);
            }
        }
    }
}
