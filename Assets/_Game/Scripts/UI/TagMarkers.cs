using System.Collections.Generic;
using SniperGame.NPC;
using UnityEngine;

namespace SniperGame.UI
{
    /// <summary>
    /// Draws a small marker over everyone tagged with the binoculars. Markers are plain UI,
    /// so they show through walls. Needs a Screen Space - Overlay canvas and an inactive
    /// child marker to copy (the template).
    /// </summary>
    public class TagMarkers : MonoBehaviour
    {
        [SerializeField] Camera viewCamera;
        [SerializeField] RectTransform markerTemplate;

        readonly List<RectTransform> pool = new List<RectTransform>();

        void Awake()
        {
            if (viewCamera == null) viewCamera = Camera.main;
            if (markerTemplate != null) markerTemplate.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            var tagged = Taggable.AllTagged;
            while (pool.Count < tagged.Count)
                pool.Add(Instantiate(markerTemplate, transform));

            for (int i = 0; i < pool.Count; i++)
            {
                bool show = false;
                if (i < tagged.Count)
                {
                    Vector3 screen = viewCamera.WorldToScreenPoint(tagged[i].MarkerPosition);
                    show = screen.z > 0f; // in front of the camera
                    if (show) pool[i].position = new Vector3(screen.x, screen.y, 0f);
                }
                if (pool[i].gameObject.activeSelf != show) pool[i].gameObject.SetActive(show);
            }
        }
    }
}
