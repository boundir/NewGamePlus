using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public class Dialog_EnterName : Window
    {
        private const string FieldName = "NGP_NameField";

        private readonly string title;
        private readonly int maxLength;
        private readonly Func<string, string> problemKey;
        private readonly Action<string> onAccept;

        private string name;
        private bool focused;

        public override Vector2 InitialSize => new Vector2(360f, 190f);

        /// <param name="problemKey">Returns the translation key of what is wrong with a name, or null when it can be used.</param>
        public Dialog_EnterName(string title, string initialName, int maxLength, Func<string, string> problemKey, Action<string> onAccept)
        {
            this.title = title;
            this.maxLength = maxLength;
            this.problemKey = problemKey;
            this.onAccept = onAccept;
            name = initialName;

            doCloseX = true;
            forcePause = true;
            closeOnAccept = false;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            bool accepted = false;
            if (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter))
            {
                accepted = true;
                Event.current.Use();
            }

            Text.Font = GameFont.Medium;
            Rect titleRect = new Rect(inRect.x, inRect.y, inRect.width, Text.LineHeight + 10f);
            Widgets.Label(titleRect, title);
            Text.Font = GameFont.Small;

            GUI.SetNextControlName(FieldName);
            string typed = Widgets.TextField(new Rect(inRect.x, titleRect.yMax, inRect.width, 35f), name);
            if (typed.Length <= maxLength)
            {
                name = typed;
            }

            if (!focused)
            {
                UI.FocusControl(FieldName, this);
                focused = true;
            }

            Rect okRect = new Rect(inRect.x + 15f, inRect.yMax - 45f, inRect.width - 30f, 35f);
            if (!(Widgets.ButtonText(okRect, "OK".Translate()) || accepted))
            {
                return;
            }

            string problem = problemKey(name);
            if (problem != null)
            {
                Messages.Message(problem.Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            onAccept(name);
            Find.WindowStack.TryRemove(this);
        }
    }

    public class Dialog_ProfileName : Dialog_EnterName
    {
        /// <param name="renaming">The profile being renamed, which may keep its own name; null when the name is for a new profile.</param>
        public Dialog_ProfileName(string title, string initialName, Profile renaming, Action<string> onAccept)
            : base(title, initialName, PersistentStore.MaxProfileNameLength, name => PersistentStore.NameProblem(name, renaming), onAccept)
        {
        }
    }
}
