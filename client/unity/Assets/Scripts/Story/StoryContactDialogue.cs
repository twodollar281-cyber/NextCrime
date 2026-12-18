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
        public void Configure(Contact value,bool canRepeat=true){contact=value;repeatable=canRepeat;displayName=value.ToString();}
        private void Start()
        {
            if(string.IsNullOrEmpty(displayName))displayName=contact.ToString();
            var interaction=GetComponent<StoryNpcDialogue>();
            if(interaction==null)interaction=gameObject.AddComponent<StoryNpcDialogue>();
            var lines=new System.Collections.Generic.List<DialogueLine>(BuildLines(contact));
            lines.Add(new DialogueLine
            {
                speaker=displayName.ToUpperInvariant(),
                text="I may have another job for you. Are you interested?",
                choices=new[]{"I'll take the job","Not right now"},
                choiceNextLineIndices=new[]{-1,-1},
                choiceFlag="SIDEJOB_"+contact.ToString().ToUpperInvariant()
            });
            var sideMission=BuildSideMission(contact);
            if(StorySideMissionDirector.Instance!=null)StorySideMissionDirector.Instance.RestoreMission(sideMission);
            interaction.Configure(displayName,lines.ToArray(),()=>
            {
                if(PlayerPrefs.GetInt("NextCrime.Story.Choice.SIDEJOB_"+contact.ToString().ToUpperInvariant(),-1)==0 &&
                   StorySideMissionDirector.Instance!=null)
                    StorySideMissionDirector.Instance.StartMission(sideMission);
            });
        }

        private StorySideMission BuildSideMission(Contact id)
        {
            switch(id)
            {
                case Contact.Leyla:return new StorySideMission{id="SIDE-LEYLA-01",title="Parts Run",briefing="Leyla needs a rare replacement part before the garage closes.",objective="Recover the part and return to Leyla",rewardCash=450,repeatable=repeatable,contactId="LEYLA"};
                case Contact.Murad:return new StorySideMission{id="SIDE-MURAD-01",title="Neighbourhood Watch",briefing="A shopkeeper needs an escort through a tense district.",objective="Reach the shop and escort the contact",rewardCash=600,repeatable=repeatable,contactId="MURAD"};
                case Contact.Nigar:return new StorySideMission{id="SIDE-NIGAR-01",title="Proof in the Dark",briefing="Nigar needs photographs of a meeting place before the evidence disappears.",objective="Visit the marked location and collect proof",rewardCash=700,repeatable=repeatable,contactId="NIGAR"};
                case Contact.Tural:return new StorySideMission{id="SIDE-TURAL-01",title="Old Crew, New Trouble",briefing="Tural asks for help recovering a vehicle left behind by the old crew.",objective="Find the vehicle and bring it to the garage",rewardCash=800,repeatable=repeatable,contactId="TURAL"};
                default:return new StorySideMission{id="SIDE-FARID-01",title="Unpaid Debts",briefing="A former collector offers information in exchange for one last favour.",objective="Meet the contact and secure the information",rewardCash=500,repeatable=false,contactId="FARID"};
            }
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