# Arena ballista prototype (0.26.0)

Historical implementation notes. The user has since playtested ballistas successfully.
The 0.28.0 menu, prices and generalized purchase classes supersede the buying flow
below; see [Black forge shop](black-forge-shop.md).

Developed on feature/arena-ballistas and integrated with the 0.25.2 mage-food and bot-scaling fixes. In-game testing remains outstanding; merging source does not deploy the build.

## Player flow

At the arena black forge, normal Use still opens crafting. Alternate Use (Shift+E
with default keyboard bindings) buys the next wall ballista for 50 run coins.
Purchases are available between waves, with the player's personal gear put aside.
There are four shared mounts; one player pays and everyone benefits.

Ballistas and their foundations are unbreakable arena pieces. They have unlimited
wooden-bolt ammunition, fire only during active unpaused waves, and disappear at
the end of the run. They target current-wave enemies inside the fighting arena,
excluding players, bots, tamed/charmed monsters, summoned allies and the Golden
Fuling. Bolts pass through friendly characters, do not damage buildings/scenery,
produce no recoverable ammunition and trigger no player hit or kill perks.

Initial balance: 3 seconds between shots; 25 piercing damage in Meadows, +15 per
biome (130 in Deep North). The default price is configurable through
4 - Armory / BallistaCoins; zero disables purchasing. These are starting values,
not yet playtested. No ammunition or repair purchases are needed.

## Implementation

- BallistaPurchases / BallistaPayment contain the transaction state without Unity.
  The host reserves a free mount before asking the inventory owner to pay.
  A client debits once and retries its acknowledgement until it receives a result.
  Successful requests are terminal; repeats do not charge or spawn again.
  Rejected, expired and failed builds refund a charged client once.
- Host validation checks run, intermission, participant, proximity and the actual
  current arena's black forge. A reservation made in the break may finish after
  the wave starts, avoiding a lost payment at the countdown boundary.
- Run coins never transfer into restored personal inventories: old-run receipts
  are ignored after restoration/new-run entry. Rejoining restores personal gear
  through the existing snapshot system. Transactions are in-memory for that run.
- ArenaBallistas tags only purchased instances and their projectiles. Normal
  world ballistas are unaffected. The host owns their simulation; loaded leftover
  pieces from an ended or crashed run are swept up.
- Four platforms are created on the solid cardinal walls as purchases happen.
  Current 0.25 arenas do not need another rebuild for this feature.
- Hit type 249 marks arena bolts across damage RPCs. Host target filtering and
  projectile collision filtering provide the first protection; victim-side damage
  checks protect friendly characters even when another peer owns the victim.

## Validation

Release build passes with the existing unused LiveTrap.Hits warning.
BallistaPurchase.Tests passes 21,028 assertions, including duplicate messages,
simultaneous buyers, price changes, insufficient funds, timeouts, spawn failures,
refunds and 200 randomized multiplayer orderings.
PerkHit.Tests passes 25 checks against installed game assemblies, including the
new bolt marker surviving network serialization without triggering perks.

## In-game QA required

1. At the arena black forge: Use still crafts; alternate Use buys one ballista and
   deducts 50 coins once. Ordinary black forges do not offer purchases.
2. Two real clients buy the last mount together: exactly one gets it, and only
   that player pays. Test repeated interactions, insufficient coins and retries.
3. Verify all four foundations/mounts on default and larger arena layouts, clear
   muzzle placement, cover blocking shots, downward aim and flying targets.
4. Fire more than 40 shots without reloading; verify damage progression, no bolt
   drops, no Loki/Polymorph/chain-lightning/kill-perk activation.
5. Move players, bots, wolves, skeleton summons and Loki-charmed monsters into
   the firing line. They must never be targeted or damaged, including remotely
   owned characters and during a charm transition.
6. Pause, intermission, wipe, stop, rebuild, host quit/reload and new run: no
   firing outside the wave and no persistent purchased ballistas.
7. Confirm normal world ballista targeting, ammunition, damage and interactions
   still behave normally. All peers need matching 0.26.x versions.
