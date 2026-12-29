ECricket Manager™ — Commentary voice clips (optional drop-in)
=============================================================
The game ships with a complete text commentary engine (English +
Hinglish). To attach real voice audio to commentary events:

  1. Place clips named  <event>_<index>.mp3/.ogg/.wav  under:
     Assets/Resources/Commentary/en/   (male voice  EN lines)
     Assets/Resources/Commentary/hi/   (Hinglish lines)

     e.g.  en/six_0.ogg , en/wicketBowled_1.ogg , hi/sold_0.ogg

  2. Index must match the line order in
     Assets/Data/Resources/ECricket/commentary_en.json (and _hinglish.json).

  3. Voices: use male for 'en', and your chosen voice for 'hi';
     the Settings screen lets users toggle male/female voice preference.

  4./licensing note: only include voice audio you have the rights to use
     (self-recorded, purchased, or generated TTS you hold a licence for).
