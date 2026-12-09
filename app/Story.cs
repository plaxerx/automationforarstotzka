using System;
using System.Collections.Generic;

namespace Inspector
{
    /// <summary>A scripted entrant: who it is, what is going on, and what your choices lead to.</summary>
    internal sealed class StoryNote
    {
        /// <summary>A short label for the day's list.</summary>
        public string Label;
        private readonly string what, advice;
        /// <summary>The same two lines as the ministry would write them (Voice).</summary>
        public string MinistryWhat, MinistryAdvice;
        public string What { get { return Voice.Pick(what, MinistryWhat); } }
        public string Advice { get { return Voice.Pick(advice, MinistryAdvice); } }
        /// <summary>True when a wrong move here ends the game or closes off an ending.</summary>
        public bool Critical;

        public StoryNote(string label, string what, string advice, bool critical)
        {
            Label = label;
            this.what = what;
            this.advice = advice;
            Critical = critical;
        }
    }

    /// <summary>
    /// The story mode's script, keyed by the identifier the game gives each scripted entrant.
    ///
    /// The game itself says who is coming: the day holds its entrants as a list of these
    /// identifiers, and each person in the booth carries theirs. So nothing here guesses at
    /// timing; it only says what an identifier means. Entrants the script treats as ordinary
    /// (GENERIC and the tutorial fillers) have no note and are simply checked like anyone else.
    /// </summary>
    internal static class Story
    {
        private static readonly Dictionary<string, StoryNote> Notes = Build();

        public static StoryNote For(string specId)
        {
            StoryNote note;
            return specId != null && Notes.TryGetValue(specId.Trim(), out note) ? note : null;
        }

        private static void Add(Dictionary<string, StoryNote> map, string ids, string label, string what, string advice, bool critical = false)
        {
            foreach (string id in ids.Split(' '))
                map[id] = new StoryNote(label, what, advice, critical);
        }

        private static void Say(Dictionary<string, StoryNote> map, string ids, string what, string advice)
        {
            foreach (string id in ids.Split(' '))
            {
                map[id].MinistryWhat = what;
                map[id].MinistryAdvice = advice;
            }
        }

        /// <summary>The same notes as the ministry of a watchful state would write them (Voice).</summary>
        private static void Ministry(Dictionary<string, StoryNote> m)
        {
            Say(m, "JORJI0",
                "Jorji Costava. No documents of any kind.",
                "Deny. He will return; such men always do. Approval on any visit brings citation, and Obristan token.");
            Say(m, "JORJI1",
                "Jorji, with passport drawn by hand. From Cobrastan. Cobrastan does not exist.",
                "Deny. He will return with better forgery.");
            Say(m, "JORJI2",
                "Jorji, with real Obristan passport this time. Nothing else.",
                "Deny for missing entry permit. Or accept citation for Obristan token. Ministry will note it.");
            Say(m, "JORJI3",
                "Jorji, with entry ticket. Tickets are no longer accepted. Ignorance of law is no excuse.",
                "Deny for missing entry permit. Or accept citation for Obristan token. Ministry will note it.");
            Say(m, "JORJI4",
                "Jorji has every paper at last. They were not cheap.",
                "Inspect as for any entrant. If papers are clean, approval costs nothing and he gives Obristan token.");
            Say(m, "JORJI_SMUGGLE0 JORJI_SMUGGLE1",
                "Jorji carries drugs. His weight will not match his papers. Scale does not lie.",
                "Interrogate weight. Search. Then choose: detain him (lawful; he will be released anyway), or take his 10 credits and citation. Ministry sees both.");
            Say(m, "JORJI_CRIMINAL",
                "Jorji is on today's wanted list. Friendship is not above law.",
                "Match face to bulletin photo. Detain. He is released again. Approval brings citation.");
            Say(m, "JORJI_PASSPORTS",
                "Jorji gives you flyer for passport forger in Obristan. Keep it out of sight.",
                "Escape ending needs real Obristan passport for each family member. Confiscate Obristan passports from today on; his is one. Keep flyer.");
            Say(m, "JORJI_GOODBYE",
                "Jorji comes only to thank you. He leaves 40 credits.",
                "Take money. Nothing to stamp. Gratitude is rare. Do not grow used to it.");
            Say(m, "EZIC_INTRO",
                "Hooded man leaves card with star and walks out. No papers. Loyal inspector remembers his face.",
                "Keep card on desk. Corman Drex asks for it later today.");
            Say(m, "EZIC_CORMAN",
                "Corman Drex, citizen. Papers are clean. He has come for star card.",
                "Give him card to join EZIC: he passes note to read and return, then cipher sheet. Process him normally to remain loyal.");
            Say(m, "EZIC_HANDLER_PRE0",
                "Hooded man leaves second half of cipher. EZIC agents arrive from tomorrow.",
                "Nothing to stamp. Five EZIC tasks follow in coming days. Four done opens EZIC ending. Ministry would not approve.");
            Say(m, "EZIC_AGENT0",
                "Mikhail Saratov, EZIC agent. One document is missing.",
                "Approval is citation and counts for EZIC. Denial is lawful and counts against them. Tonight EZIC leaves money: keep it and Ministry of Information comes. Savings are seized two nights later.");
            Say(m, "EZIC_HANDLER_POST0",
                "Hooded man, with note about agent you turned away. They are displeased.",
                "Read it. Return it.");
            Say(m, "EZIC_HANDLER_PRE1",
                "Hooded man, about money you kept. Ministry of Information is watching you now. Today's agent is meant to end that.",
                "Read it. Return it. Then let today's agent through.");
            Say(m, "EZIC_AGENT1",
                "Stepheni Graire, EZIC agent. Fault in her papers is obvious.",
                "Approval is citation and counts for EZIC. If you kept EZIC's money, denial or detention means arrest tomorrow.");
            Say(m, "EZIC_HANDLER_POST1",
                "Hooded man wants both cipher sheets back.",
                "Return grid and sheet with holes. Both. Leave nothing.");
            Say(m, "EZIC_HANDLER_EXT",
                "Hooded man: border attacks are not EZIC's doing. Agent comes today to find who is behind them.",
                "Read note. Return it.");
            Say(m, "EZIC_AGENT_EXT",
                "Marie Escalli, EZIC agent. Citizen with no ID card.",
                "Approval is citation, counts for EZIC, and EZIC pays you tonight.");
            Say(m, "EZIC_POISON_MESSENGER",
                "Hooded man leaves packet of poison and name: Khaled Istom, from Antegria, today.",
                "Keep packet within reach if you intend to do it.");
            Say(m, "EZIC_POISON_TARGET",
                "Khaled Istom. EZIC wants him dead.",
                "For EZIC: powder on passport before it is returned. Otherwise, process him on papers. Law is simpler.");
            Say(m, "EZIC_HANDLER_SNIPE",
                "Hooded man leaves key to rifle. Man in red is to be shot during today's attack.",
                "Rifle kills. Other key tranquilizes. Shooting man in red is EZIC task.");
            Say(m, "EZIC_HANDLER_POSTSNIPE",
                "Hooded man, with EZIC's judgement on yesterday.",
                "Read note. Return it.");
            Say(m, "EZIC_HANDLER_DIPLO",
                "Hooded man: confiscate passport of diplomat Kordon Kallo. Give it to agent who follows him.",
                "Read note. Return it.");
            Say(m, "EZIC_DIPLO",
                "Kordon Kallo, Kolechian negotiator.",
                "For EZIC: passport into confiscation drawer, then stamp slip. Otherwise, process him on papers.");
            Say(m, "EZIC_DIPLO_FOLLOW",
                "EZIC agent who will pass as Kordon Kallo.",
                "If Kallo's passport was confiscated, take it from drawer. Give it to him.");
            Say(m, "EZIC_FINAL",
                "Hooded man: wall comes down today. You are to stay out of it.",
                "For EZIC ending, do not fire on attackers. Shooting them keeps checkpoint standing.");
            Say(m, "SECRET_POLICE_INTRO",
                "Investigator M. Vonel, Ministry of Information. He shows badge and EZIC star and asks if you have seen it. He already knows the answer.",
                "Return only what he gave you. Giving him EZIC cipher is arrest, and end of game.");
            Say(m, "SECRET_POLICE_FINAL",
                "Vonel again. Your audit is announced.",
                "Nothing to stamp. Audit is last day. Everything will be examined.");
            Say(m, "SECRET_POLICE_CAUGHT",
                "Vonel has come for you. EZIC's money was found.",
                "This is arrest. Ministry does not forget.");
            Say(m, "BROTHEL0",
                "Man hands you flyer for club.",
                "Ordinary entrant otherwise.");
            Say(m, "BROTHEL1",
                "Woman coming to work, with another flyer.",
                "Ordinary entrant otherwise.");
            Say(m, "BROTHEL2",
                "Woman passes note: Dari Ludum, in line today, will force her and her sister into brothel.",
                "Keep note on desk until he arrives.");
            Say(m, "BROTHEL3",
                "Dari Ludum, man from note. Papers are in order. Papers are not everything.",
                "Inspect his name against note. Interrogate: detain lights. Approve or deny, and women are in tomorrow's newspaper.");
            Say(m, "VISIT_SON",
                "Woman who has not seen her son in six years. Entry permit has expired. Sentiment is not document.",
                "Lawful decision is deny. Interrogate first, then approve: citation, and she gives Impor token.");
            Say(m, "KILLERATHLETE",
                "Vince Lestrade, athlete in this morning's newspaper. Wanted for murder in Republia. Papers are in order.",
                "Inspect name or face against news item. Interrogate: detain lights. No citation either way.");
            Say(m, "HUSBAND_WIFE0",
                "Man immigrating ahead of wife. She is next in line.",
                "Inspect as normal. What you do here decides what she arrives with.");
            Say(m, "HUSBAND_WIFE1",
                "Wife. She has no entry permit. She says return is death sentence.",
                "Denial is lawful. Approval is citation and Antegria token.");
            Say(m, "SEARCH_BRIBE_INTRO",
                "Kolechian with drugs strapped to body. When detain lights, he offers 10 credits.",
                "Detention is lawful. Bribe is crime. Approval takes 10 credits and citation.");
            Say(m, "PRISON_GUARD0",
                "Guard Calensk offers payment for every person you detain.",
                "He pays on next visit: two or more detentions for bonus. Detention serves State.");
            Say(m, "PRISON_GUARD1 PRISON_GUARD2 PRISON_GUARD3",
                "Calensk settles accounts for persons you detained.",
                "Nothing to stamp.");
            Say(m, "BUSTED_SPY",
                "Hurried agent leaves two sets of documents, real and false. Imposter follows, he says.",
                "Keep both. Someone asks for them later today.");
            Say(m, "BUSTED_SPY_FOLLOWER",
                "Man claims to be Ministry of Information. He wants documents and pays 10 credits.",
                "Set you hand over decides tomorrow's headline. Nothing else.");
            Say(m, "BOSS0",
                "Supervisor Dimitri, with plaque. It is graded on your citations.",
                "Nothing to stamp. Plaque on wall is safe.");
            Say(m, "BOSS1",
                "Dimitri inspects booth. Anything on wall but plaque: fine tonight, and warning.",
                "Remove personal items from wall before he is called in. Booth is not home.");
            Say(m, "BOSS2",
                "Dimitri's last inspection. Warned once, personal items on wall again: arrest.",
                "Remove everything but plaques before he is called in. Booth is not home.");
            Say(m, "BOSS_ANGRY",
                "Dimitri, about his friend you detained yesterday.",
                "This is arrest. Law was followed. That is not always enough.");
            Say(m, "RESISTER",
                "Foreigner. No passport, no permit. Refuses to leave.",
                "Deny. Guards remove him. Detain if it lights.");
            Say(m, "HIRING_ENGINEERS_START",
                "Messof Anegovych leaves business cards. He pays for every engineer you send him.",
                "In coming days, give card to anyone whose work pass says ENGINEERING, before papers are returned. All four hired earns Arstotzka token. Arstotzka needs engineers.");
            Say(m, "HIRING_ENGINEERS",
                "Engineer coming to work. One of Anegovych's.",
                "Inspect papers as normal. Slip business card in when they are returned.");
            Say(m, "HIRING_ENGINEERS_END",
                "Anegovych returns to pay for engineers who took card.",
                "Nothing to stamp.");
            Say(m, "ARSKICKER0",
                "Football supporter with no ID card. He offers Arskickers pennant.",
                "Denial is lawful. Approval: citation and pennant. If it is on wall when he returns, he pays 10 credits. Remove it for Dimitri's inspections.");
            Say(m, "ARSKICKER1",
                "Football supporter again, looking for pennant on your wall.",
                "If it hangs, he pays 10 credits.");
            Say(m, "CRIMINAL_FIRST CRIMINAL",
                "Entrant is one of three faces in today's bulletin. State knows its enemies.",
                "Inspect face against wanted photo. Interrogate. Detain.");
            Say(m, "TWO_PASSPORTS",
                "Citizen hands over two passports by mistake. He wants both back.",
                "Detain button is already lit. Detain. Carelessness is also crime.");
            Say(m, "TIME_BOMBER",
                "Man slams bomb on counter and runs.",
                "Call next person. Calensk explains. Remain calm. Panic helps enemy.");
            Say(m, "PRISON_GUARD_BOMB",
                "Calensk is not impressed by bomb on your counter.",
                "Remove four screws. Lift cover. Cut wires one at a time, in order. Give him bomb afterwards.");
            Say(m, "NEED_SURGERY",
                "Kolechian with no valid papers. Needs operation in Arstotzka. Offers 10 credits.",
                "Denial is lawful. Approval: citation and money.");
            Say(m, "FRIENDLY_GUARD0 FRIENDLY_GUARD1 FRIENDLY_GUARD2",
                "Guard Sergiu Volda, posted outside booth, stops to talk.",
                "Nothing to stamp. He can die in attacks. Keeping him alive matters later.");
            Say(m, "FRIENDLY_GUARD3",
                "Sergiu asks you to watch for Elisa, woman he left in Kolechia. He gives you her locket.",
                "Keep locket. She arrives tomorrow.");
            Say(m, "ELISA",
                "Elisa, Sergiu's Elisa. Her papers will not pass.",
                "Give her locket. Approval is citation; Sergiu repays you. If Sergiu is dead, nothing can be done for her.");
            Say(m, "FRIENDLY_GUARD4",
                "Sergiu, to tell what became of Elisa.",
                "If you let her in, he pays you tonight.");
            Say(m, "JOURNALIST_FIRST JOURNALIST",
                "Reporter with press pass. None of required documents.",
                "Denial is lawful. Either way, it is in newspaper. Press is also watched.");
            Say(m, "WHISTLEBLOWER",
                "Antegrian from newspaper, seeking asylum.",
                "Inspect papers as normal. Your decision is tomorrow's headline.");
            Say(m, "RED_STAMP",
                "Worker who wants to be denied so he can break his contract. He pays 10 credits.",
                "His papers are good. Denial is citation, along with money. Contract is not broken lightly.");
            Say(m, "WATCH_GIVER0",
                "Danic Lorun, without papers he needs. He offers watch as promise to return with them.",
                "Denial is lawful. Approve for citation and watch. Do not sell it if you want Republia token.");
            Say(m, "WATCH_BUYER0 WATCH_BUYER1",
                "Entrant notices watch. Offers credits for it.",
                "Selling it loses Danic Lorun's token.");
            Say(m, "WATCH_GIVER1",
                "Danic Lorun returns for his watch.",
                "Return watch for Republia token. Promise was kept.");
            Say(m, "LOVE_SONG",
                "Man with no usable papers. He has written song for you.",
                "Denial is lawful. Inspector does not need songs.");
            Say(m, "LOVE_SONG_LONELY",
                "Kolechian in transit. Asks about song.",
                "Approve, with clean papers, for Kolechia token.");
            Say(m, "BOSS_BUDDY",
                "Kolechian diplomat, friend of Dimitri. Her authorization does not cover Arstotzka.",
                "Deny, or approve and take citation. Do not detain her: Dimitri has you arrested next morning.");
            Say(m, "GYM_INSTRUCTOR",
                "Citizen handing out flyer for gym. Strong body serves State.",
                "Ordinary entrant otherwise.");
            Say(m, "KID_KILLER0",
                "Man whose daughter was murdered. He leaves photo of killer, Simon Wens, and asks for help.",
                "Keep photo. Wens arrives tomorrow.");
            Say(m, "KID_KILLER1",
                "Simon Wens, man in photo. He is also in bulletin.",
                "Detain him for lawful outcome. Or confiscate passport and let him through: father comes for passport later today.");
            Say(m, "KID_KILLER2",
                "Father again.",
                "If Wens's passport was confiscated, give it to him. He gives United Federation token.");
            Say(m, "DESPERATE_BEFORECLOSE",
                "Obristani immigrant. Access permit will not arrive before checkpoint closes.",
                "Denial is lawful. Obristan passport, if you collect them for escape.");
            Say(m, "GENERIC_OBRISTAN",
                "Ordinary entrant from Obristan.",
                "If collecting passports for escape ending, this is one. Confiscate it.");
            Say(m, "SUICIDE_BOMBER SUICIDE_BOMBER2",
                "From here on, someone in line carries bomb. No instrument can find it.",
                "Whoever is approved, day ends in blast. Sacrifice is remembered.");
        }

        private static Dictionary<string, StoryNote> Build()
        {
            Dictionary<string, StoryNote> m = new Dictionary<string, StoryNote>(StringComparer.Ordinal);

            // ---- Jorji Costava ----
            Add(m, "JORJI0", "Jorji: no papers",
                "Jorji Costava, with no documents at all.",
                "Deny. He takes it well and comes back. Approving him on any visit costs a citation but earns the Obristan token.");
            Add(m, "JORJI1", "Jorji: Cobrastan",
                "Jorji with a hand-drawn passport from Cobrastan, which is not a country.",
                "Deny. He comes back with a better one.");
            Add(m, "JORJI2", "Jorji: no permit",
                "Jorji with a real Obristan passport this time, and nothing else.",
                "Deny for the missing entry permit, or take the citation for the Obristan token.");
            Add(m, "JORJI3", "Jorji: old ticket",
                "Jorji with an entry ticket, which stopped being accepted days ago.",
                "Deny for the missing entry permit, or take the citation for the Obristan token.");
            Add(m, "JORJI4", "Jorji: papers in order",
                "Jorji finally has everything, bought at some expense.",
                "Check them as normal. If they are clean, approving is free and he gives you the Obristan token.");
            Add(m, "JORJI_SMUGGLE0 JORJI_SMUGGLE1", "Jorji: smuggling",
                "Jorji is carrying drugs. His weight will not match his papers.",
                "Interrogate the weight, search, then choose: detain him (lawful, and he is back anyway), or take his 10 credits and a citation.");
            Add(m, "JORJI_CRIMINAL", "Jorji: wanted",
                "Jorji is on today's wanted list.",
                "Match his face to the bulletin photo to detain him. He is released again; approving costs a citation.");
            Add(m, "JORJI_PASSPORTS", "Jorji: the forger",
                "Jorji gives you a flyer for a passport forger in Obristan.",
                "For the escape ending you need a real Obristan passport for each family member: confiscate Obristan passports from today on (his is one). Keep the flyer.", true);
            Add(m, "JORJI_GOODBYE", "Jorji: goodbye",
                "Jorji stops by only to thank you, and leaves 40 credits.",
                "Take the money. Nothing to stamp.");

            // ---- EZIC ----
            Add(m, "EZIC_INTRO", "EZIC messenger",
                "A hooded man leaves a card with a star on it and walks out. No papers.",
                "Keep the card on the desk: Corman Drex asks for it later today.");
            Add(m, "EZIC_CORMAN", "Corman Drex",
                "Corman Drex, a citizen with clean papers. He is here for the star card.",
                "Give him the card to join the EZIC thread: he passes you a note to read and hand back, then a cipher sheet. Process him normally to stay out of it.");
            Add(m, "EZIC_HANDLER_PRE0", "EZIC messenger",
                "The hooded man leaves the second half of the cipher. EZIC agents start arriving tomorrow.",
                "Nothing to stamp. Five EZIC tasks follow over the coming days; four of them done opens the EZIC ending.");
            Add(m, "EZIC_AGENT0", "EZIC agent 1",
                "Mikhail Saratov, an EZIC agent. His papers are short a document.",
                "Approving is a citation and counts for EZIC. Denying is the lawful call and counts against them. Tonight EZIC leaves money: keeping it brings the Ministry of Information, and your savings are seized two nights on.");
            Add(m, "EZIC_HANDLER_POST0", "EZIC messenger",
                "The hooded man, with a note about the agent you turned away.",
                "Read it and hand it back.");
            Add(m, "EZIC_HANDLER_PRE1", "EZIC messenger",
                "The hooded man, about the money you kept: the Ministry of Information is now looking at you, and today's agent is meant to end that.",
                "Read it and hand it back. Then let today's agent through.", true);
            Add(m, "EZIC_AGENT1", "EZIC agent 2",
                "Stepheni Graire, an EZIC agent, with an obvious fault in her papers.",
                "Approving is a citation and counts for EZIC. If you kept EZIC's money, denying or detaining her gets you arrested tomorrow.", true);
            Add(m, "EZIC_HANDLER_POST1", "EZIC messenger",
                "The hooded man wants both cipher sheets back.",
                "Hand him the grid and the sheet with holes. Both.");
            Add(m, "EZIC_HANDLER_EXT", "EZIC messenger",
                "The hooded man: the border attacks are not EZIC's doing, and an agent comes today to find who is behind them.",
                "Read the note and hand it back.");
            Add(m, "EZIC_AGENT_EXT", "EZIC agent 3",
                "Marie Escalli, an EZIC agent. A citizen with no ID card.",
                "Approving is a citation, counts for EZIC, and EZIC pays you tonight.");
            Add(m, "EZIC_POISON_MESSENGER", "EZIC messenger",
                "The hooded man leaves a packet of poison and a name: Khaled Istom, coming from Antegria today.",
                "Keep the packet within reach if you mean to do it.");
            Add(m, "EZIC_POISON_TARGET", "Khaled Istom",
                "Khaled Istom, the man EZIC wants dead.",
                "To do EZIC's task, put the powder on his passport before handing it back. Otherwise process him on his papers.");
            Add(m, "EZIC_HANDLER_SNIPE", "EZIC messenger",
                "The hooded man leaves the key to the rifle and asks you to shoot the man in red during today's attack.",
                "The rifle kills; the other key tranquilizes. Shooting the man in red is an EZIC task.");
            Add(m, "EZIC_HANDLER_POSTSNIPE", "EZIC messenger",
                "The hooded man, with EZIC's verdict on yesterday.",
                "Read the note and hand it back.");
            Add(m, "EZIC_HANDLER_DIPLO", "EZIC messenger",
                "The hooded man: confiscate the passport of the diplomat Kordon Kallo and give it to the agent who comes after him.",
                "Read the note and hand it back.");
            Add(m, "EZIC_DIPLO", "Kordon Kallo",
                "Kordon Kallo, the Kolechian negotiator.",
                "For EZIC: drop his passport in the confiscation drawer, then stamp the slip. Otherwise process him on his papers.");
            Add(m, "EZIC_DIPLO_FOLLOW", "EZIC agent",
                "An EZIC agent who will pass as Kordon Kallo.",
                "If you confiscated Kallo's passport, take it out of the drawer and give it to him.");
            Add(m, "EZIC_FINAL", "EZIC messenger",
                "The hooded man: the wall comes down today, and you are to stay out of it.",
                "For the EZIC ending, do not fire on the attackers. Shooting them keeps the checkpoint standing.", true);

            // ---- Ministry of Information ----
            Add(m, "SECRET_POLICE_INTRO", "M. Vonel",
                "Investigator M. Vonel of the Ministry of Information. He shows a badge and the EZIC star, and asks whether you have seen it.",
                "Hand back only what he gave you. Giving him the EZIC cipher is an arrest and the end of the game.", true);
            Add(m, "SECRET_POLICE_FINAL", "M. Vonel",
                "Vonel again, announcing your audit.",
                "Nothing to stamp. The audit is the last day.");
            Add(m, "SECRET_POLICE_CAUGHT", "M. Vonel",
                "Vonel, come for you over EZIC's money.",
                "This is the arrest.", true);

            // ---- the brothel thread ----
            Add(m, "BROTHEL0", "Pink Vice flyer", "A man hands you a flyer for a club.", "Ordinary entrant otherwise.");
            Add(m, "BROTHEL1", "Pink Vice flyer", "A woman coming to work, with another flyer.", "Ordinary entrant otherwise.");
            Add(m, "BROTHEL2", "A note for help",
                "A woman passes you a note: a man named Dari Ludum, in line today, means to force her and her sister into a brothel.",
                "Keep the note on the desk for when he arrives.");
            Add(m, "BROTHEL3", "Dari Ludum",
                "Dari Ludum, the man from the note. His papers are in order.",
                "Inspect his name against the note and interrogate: the detain button lights. Approve or deny and the women are in tomorrow's paper.");

            // ---- one-day stories ----
            Add(m, "VISIT_SON", "Mother from Impor",
                "A woman who has not seen her son in six years. Her entry permit has expired.",
                "Lawful call is deny. Interrogate first and then approve: a citation, and she gives you the Impor token.");
            Add(m, "KILLERATHLETE", "Vince Lestrade",
                "Vince Lestrade, the athlete in this morning's paper, wanted for murder in Republia. His papers are in order.",
                "Inspect his name or face against the news item and interrogate: the detain button lights. No citation whichever way you go.");
            Add(m, "HUSBAND_WIFE0", "Pyotr Vostok",
                "A man immigrating ahead of his wife, who is next in line.",
                "Check him as normal. What you do here decides what she arrives with.");
            Add(m, "HUSBAND_WIFE1", "Katya Vostok",
                "The wife. She could not get an entry permit and says going back is a death sentence.",
                "Deny is lawful. Approve is a citation and the Antegria token.");
            Add(m, "SEARCH_BRIBE_INTRO", "Shaddy Safadi",
                "A Kolechian with drugs strapped on. Once detain lights he offers 10 credits.",
                "Detain is lawful. Approving takes the 10 credits and a citation.");
            Add(m, "PRISON_GUARD0", "Calensk",
                "The guard Calensk offers a cut for every person you detain.",
                "He pays out when he next visits: two or more detentions for a bonus.");
            Add(m, "PRISON_GUARD1 PRISON_GUARD2 PRISON_GUARD3", "Calensk",
                "Calensk, settling up for the people you detained.",
                "Nothing to stamp.");
            Add(m, "BUSTED_SPY", "The courier",
                "A hurried agent leaves two sets of documents, real and fake, and warns that an imposter is following.",
                "Keep both. Someone asks for them later today.");
            Add(m, "BUSTED_SPY_FOLLOWER", "\"Ministry of Information\"",
                "A man claiming to be from the Ministry of Information wants the documents, and pays 10 credits.",
                "The set you hand over decides tomorrow's headline, nothing else.");
            Add(m, "BOSS0", "Dimitri",
                "Your supervisor Dimitri, with a plaque graded on your citations so far.",
                "Nothing to stamp. Hanging the plaque is safe.");
            Add(m, "BOSS1", "Dimitri",
                "Dimitri inspects the booth. Anything on the wall other than a plaque earns a fine tonight and a warning.",
                "Take personal items off the wall before you call him in.", true);
            Add(m, "BOSS2", "Dimitri",
                "Dimitri's last inspection. If he warned you before and finds personal items on the wall again, you are arrested.",
                "Take everything but the plaques off the wall before you call him in.", true);
            Add(m, "BOSS_ANGRY", "Dimitri",
                "Dimitri, about his friend you detained yesterday.",
                "This is the arrest.", true);
            Add(m, "RESISTER", "No papers, will not leave",
                "A foreigner with neither passport nor permit, who refuses to go.",
                "Deny; the guards remove him. Detain if it lights.");
            Add(m, "HIRING_ENGINEERS_START", "Messof Anegovych",
                "Messof Anegovych leaves business cards: he pays for every engineer you send him.",
                "Over the next days, give a card to anyone whose work pass says ENGINEERING before you return their papers. All four hired earns the Arstotzka token.");
            Add(m, "HIRING_ENGINEERS", "An engineer",
                "An engineer coming to work: one of Anegovych's.",
                "Check the papers as normal, and slip in a business card when you hand them back.");
            Add(m, "HIRING_ENGINEERS_END", "Messof Anegovych",
                "Anegovych is back to pay for the engineers who took his card.",
                "Nothing to stamp.");
            Add(m, "ARSKICKER0", "Filipe Hasse",
                "A football fan with no ID card, offering an Arskickers pennant.",
                "Deny is lawful. Approve for a citation and the pennant; if it is on the wall when he returns he pays 10 credits. Take it down for Dimitri's inspections.");
            Add(m, "ARSKICKER1", "Filipe Hasse",
                "The football fan again, looking for his pennant on your wall.",
                "If it is hanging, he pays 10 credits.");
            Add(m, "CRIMINAL_FIRST CRIMINAL", "Wanted criminal",
                "This entrant is one of the three faces in today's bulletin.",
                "Inspect the face against the wanted photo and interrogate: detain.");
            Add(m, "TWO_PASSPORTS", "Nathan Cykelek",
                "A citizen who hands over two passports by mistake and wants them all back.",
                "The detain button is already lit. Detain.");
            Add(m, "TIME_BOMBER", "The bomber",
                "A man slams a bomb on the counter and runs.",
                "Call the next person: Calensk talks you through it.", true);
            Add(m, "PRISON_GUARD_BOMB", "Calensk and the bomb",
                "Calensk is unimpressed by the bomb on your counter.",
                "Remove the four screws, lift the cover, then cut the wires one at a time in order. Give him the bomb afterwards.", true);
            Add(m, "NEED_SURGERY", "Needs surgery",
                "A Kolechian with no valid papers who needs an operation in Arstotzka, and offers 10 credits.",
                "Deny is lawful. Approve for a citation and the money.");
            Add(m, "FRIENDLY_GUARD0 FRIENDLY_GUARD1 FRIENDLY_GUARD2", "Sergiu",
                "The guard Sergiu Volda, posted outside your booth, stopping in to talk.",
                "Nothing to stamp. He can be killed in the attacks; keeping him alive matters later.");
            Add(m, "FRIENDLY_GUARD3", "Sergiu",
                "Sergiu asks you to watch for Elisa, the woman he left in Kolechia, and gives you her locket.",
                "Keep the locket. She arrives tomorrow.");
            Add(m, "ELISA", "Elisa Katsenja",
                "Elisa, Sergiu's Elisa. Her papers will not pass.",
                "Give her the locket. Approving is a citation, and Sergiu repays you. If Sergiu is dead there is nothing to be done for her.");
            Add(m, "FRIENDLY_GUARD4", "Sergiu",
                "Sergiu, come to say what became of Elisa.",
                "If you let her in, he pays you tonight.");
            Add(m, "JOURNALIST_FIRST JOURNALIST", "A journalist",
                "A reporter with a press pass and none of the required documents.",
                "Deny is lawful. Either way it makes the paper.");
            Add(m, "WHISTLEBLOWER", "The whistleblower",
                "The Antegrian from the news, seeking asylum.",
                "Check her papers as normal. Your decision is tomorrow's headline.");
            Add(m, "RED_STAMP", "Wants the red stamp",
                "A worker who wants to be denied so he can break his contract, and pays 10 credits for it.",
                "His papers are good, so denying him is a citation along with the money.");
            Add(m, "WATCH_GIVER0", "Danic Lorun",
                "Danic Lorun, without the papers he needs, offering his watch as a promise to come back with them.",
                "Deny is lawful. Approve for a citation and the watch. Do not sell it if you want the Republia token.");
            Add(m, "WATCH_BUYER0 WATCH_BUYER1", "Wants the watch",
                "An entrant who notices the watch and offers credits for it.",
                "Selling it loses Danic Lorun's token.");
            Add(m, "WATCH_GIVER1", "Danic Lorun",
                "Danic Lorun, back for his watch.",
                "Return the watch for the Republia token.");
            Add(m, "LOVE_SONG", "The suitor",
                "A man with no usable papers who has written you a song.",
                "Deny is lawful.");
            Add(m, "LOVE_SONG_LONELY", "Lonely transit",
                "A Kolechian passing through who asks after the song.",
                "Approving them, with clean papers, earns the Kolechia token.");
            Add(m, "BOSS_BUDDY", "Shae Piersovska",
                "A Kolechian diplomat and a friend of Dimitri's. Her authorization does not cover Arstotzka.",
                "Deny, or approve and take the citation. Do not detain her: Dimitri has you arrested the next morning.", true);
            Add(m, "GYM_INSTRUCTOR", "Gym flyer", "A citizen handing out a flyer for a gym.", "Ordinary entrant otherwise.");
            Add(m, "KID_KILLER0", "A father",
                "A man whose daughter was murdered. He leaves a photo of the killer, Simon Wens, and asks for your help.",
                "Keep the photo. Wens arrives tomorrow.");
            Add(m, "KID_KILLER1", "Simon Wens",
                "Simon Wens, the man in the photo. He is also in the bulletin.",
                "Detain him for the lawful outcome. Or confiscate his passport and let him through: the father comes for the passport later today.");
            Add(m, "KID_KILLER2", "The father",
                "The father again.",
                "If you confiscated Wens's passport, give it to him: he gives you the United Federation token.");
            Add(m, "DESPERATE_BEFORECLOSE", "Before the border closes",
                "An Obristani immigrant whose access permit will not arrive before the checkpoint shuts.",
                "Deny is lawful. An Obristan passport, if you are collecting them for the escape.");
            Add(m, "GENERIC_OBRISTAN", "Obristan passport",
                "An ordinary entrant from Obristan.",
                "If you are collecting passports for the escape ending, this is one: confiscate it.");
            Add(m, "SUICIDE_BOMBER SUICIDE_BOMBER2", "Late in the line",
                "From here on, someone in the line is carrying a bomb you have no way to detect.",
                "Whoever you approve, the day ends in the blast.");
            Ministry(m);
            return m;
        }

        /// <summary>What to expect from the day itself, apart from who walks in.</summary>
        public static List<string> DayNotes(Snapshot s)
        {
            List<string> notes = new List<string>();
            if (!s.HasDay || s.Endless) return notes;
            switch (s.DayId)
            {
                case 6: case 12: notes.Add(Voice.Pick(
                        "After the 8th entrant someone in the line is carrying a bomb. The day ends when it goes off.",
                        "After 8th entrant, someone in line carries bomb. Day ends when it explodes. Sacrifice is remembered.")); break;
                case 11: notes.Add(Voice.Pick(
                        "Seals can now be forged. Tonight EZIC leaves a gift: keeping it costs you your savings two nights on.",
                        "Seals can now be forged. Trust no seal. Tonight EZIC leaves gift: keeping it costs your savings two nights later.")); break;
                case 15: notes.Add(Voice.Pick(
                        "The second entrant leaves a bomb on your counter. Calensk comes next and talks you through disarming it.",
                        "Second entrant leaves bomb on counter. Calensk comes next and explains how to disarm it.")); break;
                case 20: notes.Add(Voice.Pick(
                        "Dimitri is first in line and inspects your wall. Take personal items down before opening.",
                        "Dimitri is first in line. He inspects your wall. Remove personal items before opening.")); break;
                case 28: notes.Add(Voice.Pick(
                        "Tonight the family's passports are taken. The escape ending needs replacements from Obristan.",
                        "Tonight family's passports are taken. Escape ending needs replacements from Obristan.")); break;
                case 29: notes.Add(Voice.Pick(
                        "Obristan passports you confiscate from today are kept for the escape: one per family member.",
                        "Obristan passports confiscated from today are kept for escape. One per family member.")); break;
                case 30: notes.Add(Voice.Pick(
                        "Dimitri is first in line. Personal items on the wall after a warning mean arrest.",
                        "Dimitri is first in line. Personal items on wall after warning: arrest.")); break;
                case 31: notes.Add(Voice.Pick(
                        "Audit day, and the last attack. What you do with the rifle decides the ending.",
                        "Audit day. Last attack. What you do with rifle decides ending. Everything is examined.")); break;
            }
            switch (s.Attack)
            {
                case "RUNNER":
                    notes.Add(s.DayId < 16
                        ? Voice.Pick(
                        "A man goes over the wall with a grenade partway through the day. You cannot stop it; the day ends there.",
                        "Man crosses wall with grenade partway through day. It cannot be stopped. Day ends there.")
                        : Voice.Pick(
                        "A wall-jumper comes partway through the day. When the alarm sounds, unlock the gun and stop him. The day ends there.",
                        "Wall-jumper comes partway through day. When alarm sounds, unlock gun. Stop him. Day ends there."));
                    break;
                case "RUNNERSHOT":
                    notes.Add(Voice.Pick(
                        "A wall-jumper comes partway through the day. When the alarm sounds, unlock the gun and stop him before he reaches the guards. The day ends there.",
                        "Wall-jumper comes partway through day. When alarm sounds, unlock gun. Stop him before he reaches guards. Day ends there."));
                    break;
                case "BIKE": case "BIKESHOT":
                    notes.Add(Voice.Pick(
                        "Attackers arrive by motorcycle partway through the day. Unlock the gun when the alarm sounds. The day ends there.",
                        "Attackers on motorcycle arrive partway through day. Unlock gun when alarm sounds. Day ends there. Enemies of Arstotzka are everywhere."));
                    break;
                case "BIKERUNNER":
                    notes.Add(Voice.Pick(
                        "A motorcycle and a wall-jumper attack together partway through the day. The day ends there.",
                        "Motorcycle and wall-jumper attack together partway through day. Day ends there."));
                    break;
                case "TRUCK":
                    notes.Add(Voice.Pick(
                        "A truck rams the checkpoint. Two men come over the wall with explosives.",
                        "Truck rams checkpoint. Two men cross wall with explosives. Enemies of Arstotzka are everywhere."));
                    break;
            }
            return notes;
        }
    }
}
