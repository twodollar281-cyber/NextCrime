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


        private static readonly string[] StepOne =
        {
            "Reach the midnight meeting point","Drive to Leyla's garage","Reach the mechanic's workshop",
            "Find the sealed package","Locate the frightened witness","Take the north-side driving route",
            "Search the first marked block","Recover the crew's stolen vehicle","Reach the relay station",
            "Drive to the harbour entrance","Reach the records office","Meet Kamran at the safehouse",
            "Find Nigar's source","Reach Farid's negotiation room","Drive beneath the overpass",
            "Reach the divided neighbourhood","Find Tural's family lead","Search the old crew's meeting place",
            "Reach the glass tower","Drive the crew to the new safehouse","Find the planted evidence cache",
            "Meet the returning crew members","Reach the debt collector's location","Reach the district power station",
            "Meet the crew at the final briefing","Reach the archive entrance","Meet the family at the safehouse",
            "Take the final high-speed route","Reach the city operation staging point","Drive to the final destination"
        };
        private static readonly string[] StepTwo =
        {
            "Speak with the unknown contact","Speak with Leyla and request the garage key","Defeat the warehouse lookout",
            "Inspect the package contents","Speak with the witness and earn their trust","Collect the night-shift route data",
            "Question the shopkeeper","Escape the tailing car","Restore the relay connection",
            "Collect the harbour evidence","Collect the hidden ledger","Defend the safehouse entrance",
            "Speak with the reluctant informant","Negotiate with Farid","Defeat the roadblock crew",
            "Defend the neighbourhood meeting point","Speak with the family contact","Collect the missing crew records",
            "Recover the private archive drive","Defend the new safehouse","Defeat the planted-evidence guards",
            "Speak with the returning crew","Confront the debt collector","Restore power to the district",
            "Choose the final operation approach","Collect the archive master key","Speak with the family",
            "Escape the pursuing vehicles","Defend the operation staging area","Collect the final evidence"
        };
        private static readonly string[] StepThree =
        {
            "Escape the meeting district","Drive the clean vehicle back safely","Return to Leyla with the recovered favour",
            "Escape the delivery ambush","Escort the witness to the safehouse","Escape the night route and return",
            "Find the missing contact at the final marker","Drive the recovered car to the safehouse","Collect the relay logs",
            "Escape the harbour with the evidence","Return the ledger to Kamran","Drive both leads to the next contact",
            "Deliver the original records to Nigar","Leave the negotiation district safely","Escort the trapped contact to safety",
            "Drive the civilians out of the conflict zone","Return to the crew with the family clue","Regroup at the safehouse",
            "Escape the tower before security arrives","Drive the crew to the fallback location","Deliver the original evidence to Nigar",
            "Drive the reunited crew to the safehouse","Escape the collector's district","Defend the power station until backup arrives",
            "Drive to the operation start point","Escape the archive before the lockdown","Return to the family table",
            "Reach the final run finish line","Escape the citywide operation perimeter","Reach the campaign ending location"
        };
        private static readonly string[] StepOneKinds =
        {
            "REACH","DRIVE","REACH","COLLECT","REACH","DRIVE","REACH","DRIVE","REACH","DRIVE",
            "REACH","REACH","REACH","REACH","DRIVE","REACH","REACH","REACH","REACH","DRIVE",
            "REACH","REACH","REACH","REACH","REACH","REACH","REACH","DRIVE","REACH","DRIVE"
        };
        private static readonly string[] StepTwoKinds =
        {
            "INTERACT","INTERACT","ELIMINATE","INTERACT","INTERACT","COLLECT","INTERACT","ESCAPE","INTERACT","COLLECT",
            "COLLECT","DEFEND","INTERACT","INTERACT","ELIMINATE","DEFEND","INTERACT","COLLECT","COLLECT","DEFEND",
            "ELIMINATE","INTERACT","ELIMINATE","INTERACT","INTERACT","COLLECT","INTERACT","ESCAPE","DEFEND","COLLECT"
        };
        private static readonly string[] StepThreeKinds =
        {
            "ESCAPE","DRIVE","INTERACT","ESCAPE","ESCAPE","ESCAPE","REACH","DRIVE","COLLECT","ESCAPE",
            "DRIVE","DRIVE","COLLECT","ESCAPE","REACH","DRIVE","INTERACT","DRIVE","ESCAPE","DRIVE",
            "COLLECT","DRIVE","ESCAPE","DEFEND","DRIVE","ESCAPE","INTERACT","ESCAPE","ESCAPE","REACH"
        };


        private static readonly string[] StepFour =
        {
            "Search the alley for the second contact","Collect the tools from the locked cabinet","Search the warehouse office",
            "Find the courier's route sheet","Collect the witness's phone","Reach the second route checkpoint",
            "Collect the hidden receipt","Find the stolen car's tracker","Defend the relay while it reboots",
            "Find the container number","Search the archive for the missing page","Collect the safehouse access card",
            "Recover the informant's recording","Collect the negotiation documents","Reach the second roadblock",
            "Collect supplies for the families","Find the second family address","Search the old garage for the key",
            "Collect the tower access badge","Find the alternate exit","Search the evidence cache for the original seal",
            "Collect the crew's emergency supplies","Find the collector's account book","Collect the backup generator parts",
            "Collect the final operation equipment","Find the archive's second access code","Collect the family photographs",
            "Reach the second escape route","Collect the operation radio","Find the final route marker"
        };
        private static readonly string[] StepFive =
        {
            "Escape the alley before the patrol arrives","Return the tools to Leyla","Escape the warehouse after the alarm",
            "Escape the courier's lookout","Drive the witness phone to Nigar","Escape the route checkpoint",
            "Deliver the receipt to Kamran","Drive the tracked car to the safehouse","Collect the rebooted signal data",
            "Escape the container yard","Escape the records office","Escape the safehouse perimeter",
            "Escape the informant's block","Deliver the documents to the crew","Defeat the second roadblock guards",
            "Drive the supplies to the family shelter","Escape the family block unnoticed","Return the key to the old crew",
            "Escape the tower security sweep","Drive the crew through the alternate exit","Escape the evidence cache",
            "Return the emergency supplies to the crew","Escape the collector's backup team","Defend the generator parts",
            "Return the operation equipment to the staging area","Escape the archive security team","Drive the photographs to the family",
            "Escape the second route checkpoint","Return the radio to the operation leader","Escape the final route under pressure"
        };
        private static readonly string[] StepSix =
        {
            "Meet the contact for the next chapter","Speak with Leyla to close the garage job","Return to the crew with the warehouse report",
            "Deliver the recovered package to the safehouse","Confirm the witness is safe","Finish the delivery at the crew garage",
            "Meet Nigar with the completed investigation","Return the stolen car to its owner","Meet Kamran with the relay data",
            "Deliver the harbour evidence to the crew","Meet the crew to plan the next move","Drive the safehouse team to the next district",
            "Meet the crew for the next lead","Return the negotiation result to the safehouse","Meet the contact beyond the overpass",
            "Meet the family after the evacuation","Deliver the family lead to Tural","Meet the crew at the restored garage",
            "Deliver the tower access badge to the crew","Meet the crew at the fallback location","Deliver the sealed evidence to Nigar",
            "Meet the crew for the reunion","Deliver the collector's book to the crew","Meet the district team after the repair",
            "Confirm the final plan with both protagonists","Meet the crew outside the archive","Return the photographs to the family",
            "Meet the crew after the final run","Return the radio and regroup","Complete the final chapter briefing"
        };
        private static readonly string[] StepFourKinds =
        {
            "COLLECT","COLLECT","REACH","COLLECT","COLLECT","REACH","COLLECT","COLLECT","DEFEND","INTERACT",
            "COLLECT","COLLECT","COLLECT","COLLECT","REACH","COLLECT","REACH","COLLECT","COLLECT","REACH",
            "COLLECT","COLLECT","COLLECT","COLLECT","COLLECT","INTERACT","COLLECT","REACH","COLLECT","REACH"
        };
        private static readonly string[] StepFiveKinds =
        {
            "ESCAPE","INTERACT","ESCAPE","ESCAPE","DRIVE","ESCAPE","INTERACT","DRIVE","COLLECT","ESCAPE",
            "ESCAPE","ESCAPE","ESCAPE","DRIVE","ELIMINATE","DRIVE","ESCAPE","DRIVE","ESCAPE","DRIVE",
            "ESCAPE","DRIVE","ELIMINATE","DEFEND","DRIVE","ESCAPE","DRIVE","ESCAPE","DRIVE","ESCAPE"
        };
        private static readonly string[] StepSixKinds =
        {
            "INTERACT","INTERACT","DRIVE","DRIVE","INTERACT","DRIVE","INTERACT","DRIVE","INTERACT","DRIVE",
            "INTERACT","DRIVE","INTERACT","DRIVE","INTERACT","DRIVE","INTERACT","DRIVE","INTERACT","DRIVE",
            "INTERACT","DRIVE","INTERACT","DRIVE","INTERACT","DRIVE","INTERACT","DRIVE","INTERACT","INTERACT"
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
                    requiredObjectives=6,
                    objectiveSteps=new[]{StepOne[i],StepTwo[i],StepThree[i],StepFour[i],StepFive[i],StepSix[i]},
                    objectiveKinds=new[]{StepOneKinds[i],StepTwoKinds[i],StepThreeKinds[i],StepFourKinds[i],StepFiveKinds[i],StepSixKinds[i]},
                    estimatedMinutes=20,
                    protagonistId=(i%4==0||i%4==3)?"RAFI":"KAMRAN",
                    act="ACT "+(i/10+1)
                };
            }
            return missions;
        }
    }
}