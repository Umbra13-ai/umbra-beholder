# Changelog

## 0.3.0
- Fix: guests could see through the fog of war around a beholder. Guests' games treat the beholder's eye as a scout, so a beholder placed in an unexplored room showed guests that room and the monsters in it. Beholders now appear only when the party sees their spot, like any other monster coming into view.

## 0.2.0
- Each floor now gets a random 1 to 3 beholders (`MinPerFloor`, `MaxPerFloor`), placed near the top of the floor's monster deck so they actually appear. Before, one was shuffled anywhere into a deck of about 70 cards, and most floors never drew it. Replaces `DeckCount`.

## 0.1.1
- The Beholder now joins the monster deck from the first dungeon floor (`FromFloor` default 1, was 2).

## 0.1.0
- First release: the Beholder joins the monster deck from the second floor, with six eye rays (Death Beam, Draining Kiss, Shockwave, Frostball, Flashbang, Lightning Bolt), its own cooldowns, and a healing-aura flash while it fires.
