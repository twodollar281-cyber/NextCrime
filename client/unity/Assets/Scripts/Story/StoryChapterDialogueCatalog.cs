using UnityEngine;

namespace NextCrime.Story
{
    /// <summary>Original opening conversations for all thirty main chapters.</summary>
    public static class StoryChapterDialogueCatalog
    {
        public static DialogueLine[] Get(int index)
        {
            switch(index)
            {
                case 0:return new[]{
                    new DialogueLine{speaker="KAMRAN",text="The city looks different when you know somebody is watching."},
                    new DialogueLine{speaker="RAFI",text="Then stop looking over your shoulder and tell me why we're meeting a stranger at midnight.",isPlayerLine=true},
                    new DialogueLine{speaker="KAMRAN",text="Because the stranger knows who put our names in a ledger. And because we need answers before sunrise."},
                    new DialogueLine{speaker="RAFI",text="Fine. But if this turns bad, we leave together."}
                };
                case 1:return new[]{
                    new DialogueLine{speaker="RAFI",text="You always have a plan. Ever try trusting your instincts?"},
                    new DialogueLine{speaker="KAMRAN",text="Instincts got us into this. A plan might get us out."},
                    new DialogueLine{speaker="RAFI",text="Then let's see whose way keeps us alive."}
                };
                case 2:return new[]{
                    new DialogueLine{speaker="LEYLA",text="I kept the garage open because I owe you both. Don't make me regret it."},
                    new DialogueLine{speaker="RAFI",text="We need one clean car and a favour." ,isPlayerLine=true},
                    new DialogueLine{speaker="LEYLA",text="You'll get the car. The favour costs more. Somebody has been asking about you."}
                };
                case 3:return new[]{
                    new DialogueLine{speaker="KAMRAN",text="The package is heavier than the manifest says."},
                    new DialogueLine{speaker="RAFI",text="And the address is a dead end. This was never a delivery." ,isPlayerLine=true},
                    new DialogueLine{speaker="KAMRAN",text="No. It was a test. Someone wanted to see whether we'd follow instructions."}
                };
                case 4:return new[]{
                    new DialogueLine{speaker="WITNESS",text="I didn't see their faces. I heard one name. Farid."},
                    new DialogueLine{speaker="RAFI",text="Stay close. Nobody is leaving you here." ,isPlayerLine=true},
                    new DialogueLine{speaker="KAMRAN",text="We'll get you somewhere safe. Then you tell us everything you remember."}
                };
                case 5:return new[]{
                    new DialogueLine{speaker="LEYLA",text="Rafi, take the north route. The eastern road is being watched."},
                    new DialogueLine{speaker="RAFI",text="You know I hate being told where to drive." ,isPlayerLine=true},
                    new DialogueLine{speaker="LEYLA",text="Then think of it as advice from the person keeping your engine alive."}
                };
                case 6:return new[]{
                    new DialogueLine{speaker="MURAD",text="People here don't need heroes. They need somebody who shows up."},
                    new DialogueLine{speaker="KAMRAN",text="Then tell us who needs help first." ,isPlayerLine=true},
                    new DialogueLine{speaker="MURAD",text="A shopkeeper went missing after refusing to pay. Start there."}
                };
                case 7:return new[]{
                    new DialogueLine{speaker="RAFI",text="That car has been behind us since the bridge."},
                    new DialogueLine{speaker="KAMRAN",text="Don't take the main road. Lose them in the old quarter."},
                    new DialogueLine{speaker="RAFI",text="Hold on. This is going to get tight." ,isPlayerLine=true}
                };
                case 8:return new[]{
                    new DialogueLine{speaker="NIGAR",text="Your phones are compromised. Every call leaves a trail."},
                    new DialogueLine{speaker="KAMRAN",text="Can you prove who is listening?"},
                    new DialogueLine{speaker="NIGAR",text="Give me one night and access to the relay station."}
                };
                case 9:return new[]{
                    new DialogueLine{speaker="TURAL",text="The harbour is full of people who pretend not to see anything."},
                    new DialogueLine{speaker="RAFI",text="And you? What do you pretend not to see?"},
                    new DialogueLine{speaker="TURAL",text="The same thing you do. That this is bigger than a debt."}
                };
                case 10:return new[]{
                    new DialogueLine{speaker="KAMRAN",text="Three companies. One address. The ledger is not bookkeeping; it's a map."},
                    new DialogueLine{speaker="RAFI",text="A map to what?"},
                    new DialogueLine{speaker="KAMRAN",text="To every person who has been paid to look away."}
                };
                case 11:return new[]{
                    new DialogueLine{speaker="RAFI",text="You made the call without telling me."},
                    new DialogueLine{speaker="KAMRAN",text="I made the call because you would have said no."},
                    new DialogueLine{speaker="RAFI",text="Maybe I had a reason. We're supposed to be partners."}
                };
                case 12:return new[]{
                    new DialogueLine{speaker="NIGAR",text="I can publish the first part tonight. But I need a source who will stand by it."},
                    new DialogueLine{speaker="KAMRAN",text="You'll have one. We are done hiding from names." ,isPlayerLine=true},
                    new DialogueLine{speaker="NIGAR",text="Then bring me the original records. Copies won't survive a legal challenge."}
                };
                case 13:return new[]{
                    new DialogueLine{speaker="FARID",text="Trust is expensive. You two have been spending it like you are rich."},
                    new DialogueLine{speaker="RAFI",text="We're not here to buy your friendship." ,isPlayerLine=true},
                    new DialogueLine{speaker="FARID",text="Good. Friendship is the one thing I never sell."}
                };
                case 14:return new[]{
                    new DialogueLine{speaker="MURAD",text="They blocked both exits. There's a service road below the overpass."},
                    new DialogueLine{speaker="KAMRAN",text="Get everyone moving. Rafi, take the lower road."},
                    new DialogueLine{speaker="RAFI",text="Nobody gets left behind." ,isPlayerLine=true}
                };
                case 15:return new[]{
                    new DialogueLine{speaker="MURAD",text="This neighbourhood is split down the middle. One bad move and it becomes a war."},
                    new DialogueLine{speaker="RAFI",text="Then we make sure the people who live here don't pay for it." ,isPlayerLine=true},
                    new DialogueLine{speaker="KAMRAN",text="We need allies, not another street full of enemies."}
                };
                case 16:return new[]{
                    new DialogueLine{speaker="TURAL",text="The name in that file belongs to someone from your past."},
                    new DialogueLine{speaker="RAFI",text="Say it. Don't dress it up."},
                    new DialogueLine{speaker="TURAL",text="Your family knew the Broker long before either of you did."}
                };
                case 17:return new[]{
                    new DialogueLine{speaker="KAMRAN",text="Every contact we helped left us a piece of the truth."},
                    new DialogueLine{speaker="RAFI",text="Then let's see who remembers us when we need help." ,isPlayerLine=true},
                    new DialogueLine{speaker="KAMRAN",text="That is exactly what this next job will test."}
                };
                case 18:return new[]{
                    new DialogueLine{speaker="NIGAR",text="The tower stores the original contracts. The public files are clean, the private archive isn't."},
                    new DialogueLine{speaker="KAMRAN",text="We get the archive, we get the names." ,isPlayerLine=true},
                    new DialogueLine{speaker="NIGAR",text="And if the archive is moved before you reach it, the trail goes cold."}
                };
                case 19:return new[]{
                    new DialogueLine{speaker="LEYLA",text="The safehouse is burned. I saved what I could, but we need to move now."},
                    new DialogueLine{speaker="RAFI",text="Get in. We'll find somewhere they don't know." ,isPlayerLine=true},
                    new DialogueLine{speaker="KAMRAN",text="No more familiar places. From now on, we choose the ground."}
                };
                case 20:return new[]{
                    new DialogueLine{speaker="KAMRAN",text="They planted the evidence before the first meeting. This was planned from day one."},
                    new DialogueLine{speaker="RAFI",text="Then we find the original. I won't let them write my story." ,isPlayerLine=true},
                    new DialogueLine{speaker="KAMRAN",text="We clear both names. Together."}
                };
                case 21:return new[]{
                    new DialogueLine{speaker="TURAL",text="Some of the old crew wants back in. Others want to disappear."},
                    new DialogueLine{speaker="RAFI",text="Nobody gets a free pass. They can earn their place." ,isPlayerLine=true},
                    new DialogueLine{speaker="TURAL",text="That is fair. It is also going to make this harder."}
                };
                case 22:return new[]{
                    new DialogueLine{speaker="FARID",text="You could have walked away. Instead, you made this personal."},
                    new DialogueLine{speaker="KAMRAN",text="You made it personal when you started collecting from families." ,isPlayerLine=true},
                    new DialogueLine{speaker="FARID",text="Then let's find out what your principles are worth."}
                };
                case 23:return new[]{
                    new DialogueLine{speaker="NIGAR",text="The blackout is deliberate. Emergency systems are being used to erase the archive."},
                    new DialogueLine{speaker="RAFI",text="Tell us where to go." ,isPlayerLine=true},
                    new DialogueLine{speaker="NIGAR",text="The old exchange. You have one chance before the backup is gone."}
                };
                case 24:return new[]{
                    new DialogueLine{speaker="KAMRAN",text="If we continue, there may be no way to repair what this does to us."},
                    new DialogueLine{speaker="RAFI",text="We decide what comes after. But first, how do we make the final move?",choices=new[]{"Trust the crew and bring everyone in","Keep the operation small and quiet"},choiceNextLineIndices=new[]{2,3},choiceFlag="FINAL_OPERATION_APPROACH"},
                    new DialogueLine{speaker="KAMRAN",text="Then we trust the people who stood beside us. No one gets left behind."},
                    new DialogueLine{speaker="KAMRAN",text="Then it stays between us. Fewer people means fewer chances for a leak."},
                    new DialogueLine{speaker="RAFI",text="Whatever happens, we see this through together.",isPlayerLine=true}
                };
                case 25:return new[]{
                    new DialogueLine{speaker="NIGAR",text="The archive is complete. Names, payments, recordings. Everything."},
                    new DialogueLine{speaker="KAMRAN",text="Make three copies. One for the press, one for the authorities, one for us." ,isPlayerLine=true},
                    new DialogueLine{speaker="NIGAR",text="Once this is out, the city will never look the same."}
                };
                case 26:return new[]{
                    new DialogueLine{speaker="RAFI",text="We kept saying this was about the city. We never talked about what it did to our families."},
                    new DialogueLine{speaker="KAMRAN",text="We can still choose what we become after this."},
                    new DialogueLine{speaker="RAFI",text="Then let's make a choice we can live with." ,isPlayerLine=true}
                };
                case 27:return new[]{
                    new DialogueLine{speaker="LEYLA",text="The car is ready. I replaced what was broken and kept the old plate."},
                    new DialogueLine{speaker="RAFI",text="One last run. After this, no more running." ,isPlayerLine=true},
                    new DialogueLine{speaker="LEYLA",text="Bring it back in one piece. That's all I'm asking."}
                };
                case 28:
                    if(PlayerPrefs.GetInt("NextCrime.Story.Choice.FINAL_OPERATION_APPROACH",0)==0)
                        return new[]{
                            new DialogueLine{speaker="MURAD",text="The whole neighbourhood answered. Leyla brought the cars, Nigar brought the evidence, and Tural brought the people."},
                            new DialogueLine{speaker="KAMRAN",text="We trusted them. They trusted us back." ,isPlayerLine=true},
                            new DialogueLine{speaker="RAFI",text="Then we finish this together. Nobody gets left behind."}
                        };
                    return new[]{
                        new DialogueLine{speaker="NIGAR",text="The archive is ready. No crowd, no convoy, no extra risk. Just the two of you and the evidence."},
                        new DialogueLine{speaker="KAMRAN",text="Small team. Clean route. We keep the city out of the crossfire." ,isPlayerLine=true},
                        new DialogueLine{speaker="RAFI",text="Then let's make every move count."}
                    };
                default:return new[]{
                    new DialogueLine{speaker="THE BROKER",text="You thought this city belonged to the people who lived in it."},
                    new DialogueLine{speaker="KAMRAN",text="It does. You just convinced them to forget." ,isPlayerLine=true},
                    new DialogueLine{speaker="RAFI",text="This ends here. The city gets to tell its own story."},
                    new DialogueLine{speaker="THE BROKER",text="Then let them hear it."}
                };
            }
        }
    }
}