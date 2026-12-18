using System;
using UnityEngine;

namespace NextCrime.Story
{
    [Serializable]
    public sealed class StoryProtagonist
    {
        public string id;
        public string fullName;
        public string archetype;
        [TextArea] public string biography;
    }

    /// <summary>Original two-lead campaign outline. Thirty chapters target a 10+ hour first playthrough.</summary>
    public static class StoryCampaignContent
    {
        public static readonly StoryProtagonist[] Protagonists =
        {
            new StoryProtagonist { id="RAFI", fullName="Rafi Karim", archetype="The wheelman", biography="A gifted driver with a guarded past. Rafi knows every back street in the city and believes loyalty is the only thing money cannot buy." },
            new StoryProtagonist { id="KAMRAN", fullName="Kamran Aliyev", archetype="The strategist", biography="Calm, observant and ambitious. Kamran can talk his way through a room, but the choices he makes threaten the friendship that keeps him grounded." }
        };

        private static readonly string[] Titles =
        {
            "Cold Streets","Two Sides of the Same Coin","A Favour Owed","The Wrong Package","No Witnesses",
            "Night Shift","A Friend in Need","The Long Way Home","Broken Signals","Smoke Over the Harbour",
            "A Name on the Ledger","Crossed Lines","The Quiet Informant","The Price of Trust","Under the Overpass",
            "A City Divided","The Other Brother","Loose Ends","The Glass Tower","The Last Safehouse",
            "False Flags","The Old Crew","A Debt Collected","The Blackout","The Point of No Return",
            "Ashes and Evidence","The Family Table","One Last Run","All Roads Lead Here","The City Remembers"
        };

        private static readonly string[] Briefings =
        {
            "Rafi and Kamran take a low-risk meeting that turns into the first warning that somebody is tracking their every move.",
            "The two leads disagree about the next move. A small job exposes how differently they read the city.",
            "An old mechanic calls in a favour. The crew meets the first of several people who will shape the story.",
            "A routine delivery is not what it seems. Follow the trail before the wrong people find it.",
            "A witness is frightened and the clock is running. Keep them safe and learn who is pulling the strings.",
            "Rafi takes a night driving job while Kamran works the contacts. Their separate routes collide.",
            "A trusted side character disappears. Search the district, question locals and recover the clue they left.",
            "A quiet drive across the city becomes a tense escape when an old enemy recognizes the car.",
            "The crew's communications are compromised. Find the source and decide who can still be trusted.",
            "A harbour contact offers proof, but the meeting draws attention from every side.",
            "Kamran discovers a name hidden in a ledger. Rafi recognizes it from a past he tried to bury.",
            "A disagreement becomes personal. Play both perspectives and repair the partnership before the next job.",
            "A reluctant informant knows the route to the people behind the pressure. Earn their confidence.",
            "A deal could clear the crew's debt, but its cost is higher than the money on the table.",
            "A contact is trapped near the overpass. Reach them before the district is locked down.",
            "Neighbourhood crews begin choosing sides. Protect civilians and keep the conflict from spreading.",
            "A new lead reveals a family connection neither protagonist expected.",
            "Tie up the loose ends from the first act. Every optional contact can change who helps later.",
            "Infiltrate a corporate tower to uncover the records behind the city's hidden network.",
            "The safehouse is no longer safe. Move the crew and preserve the evidence.",
            "Evidence has been planted to frame one protagonist. Find the original source and expose the setup.",
            "The old crew reunites, but not everyone came back for the same reason.",
            "A debt collector makes an example of someone close to the leads. Choose how to respond.",
            "A citywide blackout creates an opportunity and a dangerous blind spot.",
            "The partnership reaches its breaking point. The next choice determines who stands beside you.",
            "Recover the evidence that can dismantle the network before it disappears.",
            "A personal confrontation forces both leads to face what their choices have cost.",
            "One final high-risk drive brings the crew to the edge of the city and the truth.",
            "Every ally and enemy converges. Complete the final operation with consequences shaped by earlier choices.",
            "The city wakes up to a different future. The ending reflects the alliances and decisions made along the way."
        };

        private static readonly string[] Objectives =
        {
            "Meet the contact at the marked location","Reach the garage and speak with the mechanic","Collect the favour and return safely",
            "Find the package and inspect its contents","Locate the witness and escort them to safety","Complete the night driving route",
            "Search the district and find the missing contact","Get the car back to the safehouse","Restore the communications link",
            "Reach the harbour and secure the evidence","Find the ledger and identify the name","Resolve the argument and regroup",
            "Gain the informant's trust","Negotiate the debt arrangement","Reach the trapped contact","Protect the neighbourhood",
            "Follow the family lead","Resolve the outstanding contacts","Find the records in the tower","Move the crew to a new safehouse",
            "Recover the original evidence","Bring the old crew together","Confront the debt collector","Restore power to the district",
            "Make the decisive partnership choice","Secure the evidence archive","Meet the family and face the truth",
            "Complete the final driving run","Finish the citywide operation","Reach the final story destination"
        };

        public static StoryMission[] CreateCampaign()
        {
            var missions=new StoryMission[Titles.Length];
            for(int i=0;i<Titles.Length;i++)
            {
                missions[i]=new StoryMission
                {
                    id="NC-"+(i+1).ToString("00"),
                    title=Titles[i],
                    briefing=Briefings[i],
                    objective=Objectives[i],
                    requiredObjectives=(i%5==0)?2:1,
                    estimatedMinutes=20,
                    protagonistId=(i%4==0||i%4==3)?"KAMRAN":"RAFI",
                    act="ACT "+(i/10+1)
                };
            }
            return missions;
        }
    }
}