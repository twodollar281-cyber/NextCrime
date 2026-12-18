using UnityEngine;

namespace NextCrime.Story
{
    /// <summary>Original sample dialogue for the opening chapter and recurring contacts.</summary>
    public sealed class StoryContactDialogue : MonoBehaviour
    {
        public enum Contact { Leyla, Murad, Nigar, Tural, Farid }
        [SerializeField] private Contact contact;
        [SerializeField] private string displayName;
        [SerializeField] private bool repeatable=true;

        private bool active;
        private void Start()
        {
            if(string.IsNullOrEmpty(displayName))displayName=contact.ToString();
            var interaction=GetComponent<StoryNpcDialogue>();
            if(interaction==null)interaction=gameObject.AddComponent<StoryNpcDialogue>();
            interaction.Configure(displayName,BuildLines(contact));
        }

        private DialogueLine[] BuildLines(Contact id)
        {
            switch(id)
            {
                case Contact.Leyla:
                    return new[]
                    {
                        new DialogueLine{speaker="LEYLA",text="You two are late. Again. I kept the garage lights on, but I can't keep doing that for free."},
                        new DialogueLine{speaker="RAFI",text="Good to see you too, Leyla. We need the car checked. Something felt wrong on the way here.",isPlayerLine=true},
                        new DialogueLine{speaker="LEYLA",text="The car is fine. The tail behind you isn't. Somebody has been asking which nights you come by."},
                        new DialogueLine{speaker="KAMRAN",text="Did they leave a name?"},
                        new DialogueLine{speaker="LEYLA",text="No. Just cash, and a warning. Don't take the eastern road tonight."}
                    };
                case Contact.Murad:
                    return new[]
                    {
                        new DialogueLine{speaker="MURAD",text="This block has looked after its own for years. Lately, people are afraid to walk home."},
                        new DialogueLine{speaker="KAMRAN",text="Tell us what changed. Start with the first person who came asking for money." ,isPlayerLine=true},
                        new DialogueLine{speaker="MURAD",text="A collector called Farid. He says the debt belongs to everyone here. I know that's a lie."}
                    };
                case Contact.Nigar:
                    return new[]
                    {
                        new DialogueLine{speaker="NIGAR",text="I have records linking shell companies to the same three addresses. Someone is buying influence one street at a time."},
                        new DialogueLine{speaker="KAMRAN",text="Why bring this to us?",isPlayerLine=true},
                        new DialogueLine{speaker="NIGAR",text="Because your names are already in the ledger. I thought you deserved to know before the story goes public."},
                        new DialogueLine{speaker="RAFI",text="Then show us the page. No more half-truths.",isPlayerLine=true}
                    };
                case Contact.Tural:
                    return new[]
                    {
                        new DialogueLine{speaker="TURAL",text="I didn't think you'd come. Last time we spoke, you said there was nothing left to say."},
                        new DialogueLine{speaker="RAFI",text="There wasn't. Then somebody started using our names.",isPlayerLine=true},
                        new DialogueLine{speaker="TURAL",text="I can help, but if I do, there's no going back to the life I built."}
                    };
                default:
                    return new[]
                    {
                        new DialogueLine{speaker="FARID",text="Everybody owes somebody. The only question is whether you pay quietly or make a scene."},
                        new DialogueLine{speaker="KAMRAN",text="You mistake fear for respect. That's going to cost you.",isPlayerLine=true}
                    };
            }
        }
    }
}