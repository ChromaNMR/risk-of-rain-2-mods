// Lets a controller step between a section's title and the arrow inside it. The game finds the next button by looking outwards from
// the edge of the one it is on, so it never finds one that lies within.
using RoR2.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QuickLobby
{
    class Beside : MonoBehaviour, ISelectHandler
    {
        MPButton own, title, other;
        Navigation usual;

        // The arrow is at the right of the title.
        public static void Link(MPButton title, MPButton arrow)
        {
            Add(title, title, arrow);
            Add(arrow, title, title);
        }

        static void Add(MPButton own, MPButton title, MPButton other)
        {
            var b = own.gameObject.AddComponent<Beside>();
            b.own = own;
            b.title = title;
            b.other = other;
            b.usual = own.navigation;
        }

        // Worked out as it is reached, since what is above and below moves. The arrow goes up and down from the title's edges too.
        public void OnSelect(BaseEventData eventData)
        {
            var from = title.GetComponent<Beside>();
            title.navigation = from.usual;
            var way = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = title.FindSelectableOnUp(),
                selectOnDown = title.FindSelectableOnDown(),
                selectOnLeft = own == title ? title.FindSelectableOnLeft() : title,
                selectOnRight = own == title ? other : title.FindSelectableOnRight()
            };
            own.navigation = way;
        }

        void OnDestroy() { if (own) own.navigation = usual; }
    }
}
