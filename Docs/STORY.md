# The Moon of Bu Saeed — story design

**Premise.** Bu Saeed was a *ghais* (pearl diver) in the last great pearling seasons. On his final season he found the finest pearl of his life, which his crew named **Al-Qamar, "the Moon"**. On the voyage home a *shamal* storm sank his dhow. The pearl went down in its chest, and his daughter Mariam waited on the shore for a *qafal* (homecoming) that never came. His spirit asks the player to follow his crew's clues, learn their way of life, dive to the wreck and bring the Moon home.

Bu Saeed, the captain Bu Rashid, Mariam and the pearl Al-Qamar are fictional. Every practice, tool and term in the story is real, and each one is explained in the heritage gallery.

## Why this story

- **Intuitive:** each chapter has one goal, a riddle that points to it, and a guide who explains what the player just found.
- **Captivating:** a personal stake (a lost pearl, a daughter waiting on the shore) and a clear arc from loss to homecoming. Chapter title cards give a book-like rhythm, and the voice is spatial so the guide speaks from where he stands.
- **Educational:** the story teaches the facts as it goes. Lines unlock gallery entries the moment they are heard, and the run ends with a quiz on what the player actually met.

## Structure

| Act | Game state | Beat | What the player learns (gallery fact unlocked) |
|---|---|---|---|
| **Prologue: The Moon of Bu Saeed** | Riddle | Bu Saeed introduces himself and tells of the storm and the lost pearl | ghais (diver), shamal (storm wind) |
| **1. The Captain's Map** (Kharitat al-Nakhuda) | Hunt | Riddle leads to the map piece; Bu Rashid read the stars and the colour of the water | nakhuda (captain), fattam (nose clip, when stored) |
| **2. House of the Pearl** (Bayt al-Lulu) | Hunt | Unfolding the map reveals the shell riddle; most oysters were empty | mahar / oysters, dayeen (basket, when stored) |
| **3. The Merchant's Key** (Miftah al-Tawwash) | Hunt | The key; merchants' advances that only pearls could repay | tawawish (merchants), salaf (advances and debt), hajar (stone weight, when stored) |
| *(join shell + map)* | Hunt | The Pearl Map shows where the dhow rests | the dhow and the great season |
| **4. The Great Season** (Al-Ghaws al-Kabir) | Puzzle | Order the season: prepare the dhow, dive, open the oysters, trade the pearls | seib (the puller) |
| **5. The Departure** (Al-Dasha) | Shore and sambuk | Through the door to the jetty; board the sambuk, sail to the pearl bank and put on the fattam, khabat and dayeen | dasha (the fleet's departure), noura (the white hull), nakhuda, seib, nahham |
| **6. Beneath the Waves** (Taht al-Mawj) | Underwater | Teleport to the wreck; the nahham's songs; point at the tools on the seabed | nahham (singer), fattam / hajar / dayeen / ghais (tool props) |
| **7. The Homecoming** (Al-Qafal) | Chest, then Results | The Moon shines again; the town ran to the shore; cultured pearls ended the trade | marawah (8,000-year-old pearl), qafal (homecoming), decline |
| **The Pearl Quiz** | Results | 3 questions drawn from facts met this run; rank from New Deckhand to Heritage Scholar | Answers are added to the gallery |

The gallery holds 24 facts in total. A full run unlocks 10 or more. The rest come from the seabed tools and the quiz, which gives a reason to replay.

## Hands-on heritage moments (underwater)

Each moment sits within arm's reach of a teleport anchor and glows gold until done. The wrist display counts them (Moments x/4), and the results screen shows the total.

| Moment | Where | What you do | What happens | Fact |
|---|---|---|---|---|
| **Signal the seib** | Arrival anchor | Grab the rope hanging from the surface and tug down twice | The rope jerks, bubbles rush up, and Bu Saeed explains how the seib hauled divers up ("Yalla!") | seib |
| **Wear the fattam** | Wreck anchor | Pick up the turtle-shell nose clip and bring it to your nose | Sound goes muffled, a heartbeat pulses in the controllers and a breath counter runs (a ghais held 60 to 90 s) | fattam |
| **Open the oysters** | Treasure anchor | Hold an oyster and pull the trigger to prise it open | The first ones are empty, as most were on a real boat; one holds a pearl | oyster |
| **Play the nahma** | Wreck anchor | Strike the nahham's frame drum three times | A work-song rhythm (drum, claps, drone) plays and the crew's refrain "ya mal" answers | yamal (Songs of the Sea) |

## Emirati Arabic voice

Bu Saeed code-switches the way Emirati elders do. Twelve short Gulf Arabic phrases are spoken in Arabic, by the same voice as his English, just before the matching English line, and the subtitle shows the transliteration and meaning:

| Phrase | Arabic | Meaning | Before |
|---|---|---|---|
| Marhaba al-sa', ya al-ghawwas! | مرحبا الساع، يا الغواص | A warm welcome, diver | prologue |
| Shoof! Shoof! | شوف! شوف! | Look! Look! | finding the map |
| Zain, zain! | زين، زين | Good, good | finding the key |
| Yizak Allah khair | يزاك الله خير | God reward you (Emirati thanks) | puzzle solved |
| Tawakkalna 'ala Allah | توكلنا على الله | We put our trust in God (said as boats set out) | the dive |
| Yalla! | يلّا | Come on! | rope haul |
| Masha'Allah! | ما شاء الله | What wonder God has willed | chest opens |
| Al-hamdulillah 'ala al-salama | الحمد لله على السلامة | Thank God you are home safe | the homecoming |
| Ya mal, ya mal | يا مال، يا مال | Sea-song refrain | drum song, and as a distant echo underwater |
| Tafaddal! | تفضّل | Please, help yourself | offering gahwa |
| Subhan Allah! | سبحان الله | Glory be to God (said in wonder) | sea life |
| Bil-hana wa al-shifa! | بالهنا والشفا | To your health and wellbeing | drinking gahwa |

One multilingual voice speaks both languages, so Bu Saeed sounds like the same man in English and Arabic. Pearling words in English lines (fattam, dallah, nahham and others) are sent to the voice in vowelled Arabic script, so they are pronounced natively too.

## Underwater sound

- An Underwater reverb zone and a gentle low-pass on the listener. The low-pass deepens while you wear the fattam.
- Real recordings from the Sonniss GDC 2023/2024 bundles: an underwater water bed, bubbles, a creaking hull, the plunge through the portal, a rising water whoosh, teleport swishes, the chest latch, coins and a shell snap. A harbour shoreline plays outside the majlis window.
- A distant crew's "ya mal" echoes through the water every 30 to 45 seconds.

To re-curate the clips, run `python Tools/curate_sonniss.py`. It trims, mixes to mono, cross-fades the loops and normalises.

## Voice

All 82 lines are voiced with one multilingual neural voice (Microsoft Edge TTS, `en-US-AndrewMultilingualNeural`), so the English and Arabic sound like the same man. They are stored in `Assets/PearlHunters/Resources/PearlHunters/Voice/<line id>.ogg`. They play spatially from the guide. Subtitles stay available and are forced on for any line without audio.

If the script changes, regenerate with:

```
python Tools/make_voices_mixed.py
```

Add `--only id1,id2` to redo specific lines. Old takes are moved to `Tools/voice_backup`. No API key is needed.

## Where it lives in code

- `Core/StoryLines.cs`: every line, the prologue and 7 chapters, and which line unlocks which fact.
- `Core/HeritageDatabase.cs`: the 24 facts.
- `Core/HeritageQuiz.cs`: the quiz questions, round picking and ranks.
- `Gameplay/ClueDirector.cs`: the riddle chain. Each discovery is explained, then the next chapter and riddle follow.
- `UI/UIManager.cs`: the chapter title cards and the Pearl Quiz panel.
