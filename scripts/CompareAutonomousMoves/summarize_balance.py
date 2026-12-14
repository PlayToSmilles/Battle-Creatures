"""Consolidate --balance measurements using only the Python standard library."""

import argparse
import json
from collections import Counter, defaultdict
from pathlib import Path
from statistics import mean


def fraction(numerator, denominator):
    return numerator / denominator if denominator else None


def distribution(values):
    ordered = sorted(values)
    if not ordered:
        return {"n": 0}

    def quantile(percentile):
        index = (len(ordered) - 1) * percentile / 100
        low = int(index)
        return ordered[low] + (ordered[min(low + 1, len(ordered) - 1)] - ordered[low]) * (index - low)

    return {"n": len(ordered), "mean": mean(ordered), "min": ordered[0], "max": ordered[-1],
            **{f"p{p:02}": quantile(p) for p in (5, 10, 25, 50, 75, 90, 95, 99)}}


def move_summary(counters):
    return dict(counters, usesPerEquipped=fraction(counters["uses"], counters["equipped"]),
                contactRate=fraction(counters["hits"], counters["hits"] + counters["misses"]),
                damagePerContact=fraction(counters["damage"], counters["hits"]),
                damagePerUse=fraction(counters["damage"], counters["uses"]))


def entrant_summary(counters):
    return dict(counters, winRate=fraction(counters["wins"], counters["battles"]),
                ticksMoving=fraction(counters["moving"], counters["advanced"]),
                ticksRetreating=fraction(counters["retreating"], counters["advanced"]),
                ticksExposed=fraction(counters["exposed"], counters["advanced"]),
                statusShare=fraction(counters["statusUses"], counters["uses"]),
                contactRate=fraction(counters["offensiveHits"], counters["offensiveHits"] + counters["offensiveMisses"]))


def batch_summary(result):
    a, b = result["combatants"]
    battles = result["battles"]
    paired_wins = defaultdict(int)
    left_wins = 0
    first_left_wins = 0
    first_right_wins = 0
    winner_hp = []
    for row in battles:
        first_on_left = row["firstOnLeft"]
        win_first = row["winner"] == "First"
        if row["winner"] != "Draw":
            left_wins += first_on_left == win_first
            first_left_wins += win_first and first_on_left
            first_right_wins += win_first and not first_on_left
            winner_hp.append(row["firstHP"] if win_first else row["secondHP"])
        paired_wins[row["seed"]] += win_first
    return dict(firstWins=a["wins"], secondWins=b["wins"], draws=result["draws"], leftWins=left_wins,
                firstLeftWins=first_left_wins, firstRightWins=first_right_wins,
                seedPairsFirstWins=dict(Counter(paired_wins.values())), winnerHp=distribution(winner_hp),
                duration=distribution(row["seconds"] for row in battles))


def dash_summary(group, side, updates_per_second):
    opponent = "second" if side == "first" else "first"
    records = [duel["dash"] for duel in group["duels"]]
    summary = {}
    for move_id in ("scratch", "peck"):
        by_duel = [[start for start in trace[side]["starts"] if start["moveId"] == move_id] for trace in records]
        starts = [start for duel in by_duel for start in duel]
        summary[move_id] = dict(
            starts=len(starts), duelsWithStart=sum(bool(duel) for duel in by_duel),
            firstStartSeconds=distribution(duel[0]["tick"] / updates_per_second for duel in by_duel if duel),
            secondsSinceSelection=distribution(start["ticksAfterSelection"] / updates_per_second for start in starts
                                              if start["ticksAfterSelection"] is not None),
            startsWithinOneSecondOfDodge=sum(start["ticksAfterDodge"] is not None and
                                              start["ticksAfterDodge"] <= updates_per_second for start in starts))
    summary["opposingLaunches"] = sum(trace[opponent]["launches"] for trace in records)
    return summary


def summarize(study):
    if study["studyVersion"] != 1:
        raise ValueError("Unsupported study version")
    campaigns = defaultdict(Counter)
    entrants = defaultdict(Counter)
    comparison = defaultdict(Counter)
    moves = defaultdict(Counter)
    conditions = defaultdict(Counter)
    times = defaultdict(list)
    winners = defaultdict(list)
    gaps = defaultdict(list)
    duel_gaps = defaultdict(list)
    pairings = {}
    dash_trials = {}
    long_bouts = []
    for group in study["groups"]:
        campaign, result = group["campaign"], group["result"]
        settings, rows = result["settings"], result["battles"]
        if result["cancelled"] or len(rows) != settings["battles"] or len(rows) != len(group["duels"]):
            raise ValueError("Incomplete batch")
        first, second = (result[key]["species"]["name"] for key in ("first", "second"))
        profiles = (settings["firstProfile"], settings["secondProfile"])
        key = f"{first}|{second}" if campaign == "species" else f"{first}|{profiles[0]}|{profiles[1]}"
        if key in pairings:
            raise ValueError(f"Duplicate batch {key}")
        pairings[key] = batch_summary(result)
        if group["duels"] and "dash" in group["duels"][0]:
            dash_trials[key] = {side: dash_summary(group, side, result["updatesPerSecond"]) for side in ("first", "second")}
        kind = "mirror" if first == second else "cross"
        subgroup = f"{campaign}/{kind}"
        for index, (row, trace) in enumerate(zip(rows, group["duels"])):
            if row["firstOnLeft"] != (index % 2 == 0) or row["seed"] != settings["initialSeed"] + index // 2:
                raise ValueError(f"Unexpected seed or side in {key}")
            seconds = row["seconds"]
            for label in (campaign, subgroup):
                campaigns[label].update({"battles": 1, "limits": int(row["reachedTimeLimit"]),
                                         "short10": int(seconds < 10), "over40": int(seconds > 40), "over60": int(seconds > 60)})
                times[label].append(seconds)
                if row["winner"] != "Draw":
                    winners[label].append(row["firstHP"] if row["winner"] == "First" else row["secondHP"])
            tick = row["ticks"]
            both_starts = sorted(trace["first"]["offensiveStarts"] + trace["second"]["offensiveStarts"])
            longest = max(y - x for x, y in zip([0, *both_starts], [*both_starts, tick])) / result["updatesPerSecond"]
            duel_gaps[campaign].append(longest)
            duel_gaps[subgroup].append(longest)
            if seconds > 40:
                long_bouts.append(dict(batch=key, **row, longestOffensiveGap=longest))

        move_data = {move["id"]: move for move in result["moves"]}
        for index, (side, name, opposing) in enumerate((("first", first, second), ("second", second, first))):
            by_move = {m["moveId"]: m for m in result["combatants"][index]["moves"]}
            stats = result["combatants"][index]
            c = entrants[f"{campaign}|{name}|{profiles[index]}"]
            summary = Counter({k: stats[k] for k in ("battles", "wins", "losses", "draws", "damageDealt", "damageTaken", "dodges", "navigationRecoveries")})
            opposite_profile = profiles[1 - index]
            versus = comparison[f"{name}|{profiles[index]}|{opposite_profile}"] if campaign == "profiles" else comparison[f"{name}|{opposing}"]
            for duel in group["duels"]:
                trace = duel[side]
                summary.update({"advanced": trace["advancedTicks"], "moving": trace["movingTicks"],
                                "retreating": trace["retreatingTicks"], "idle": trace["idleTicks"], "exposed": trace["exposedTicks"],
                                "emptySlots": trace["finalEmptySlots"], "withEmptySlot": int(trace["finalEmptySlots"] > 0),
                                "offenseExhausted": int(trace["offensivePpExhausted"]),
                                **{k: trace[k] for k in ("defenseOpenings", "defenseOpeningsUsed", "attackReductions", "attackReductionsTested")}})
                starts = trace["offensiveStarts"]
                intervals = [(b - a) / result["updatesPerSecond"] for a, b in zip(starts, starts[1:])]
                gaps[campaign].extend(intervals)
                gaps[subgroup].extend(intervals)
            slots = group[side + "Decisions"]
            for observed in slots:
                move_id = observed["moveId"]
                measures = by_move.get(move_id, {})
                tally = Counter({k: measures.get(k, 0) for k in ("uses", "hits", "misses", "effectsApplied", "damage", "immuneContacts")})
                tally.update({"equipped": len(rows), "selections": observed["selections"], "effectValue": observed["beneficialEffects"],
                              "effectiveHits": observed["effectiveHits"], "resistedHits": observed["resistedHits"],
                              "renewedEffects": observed["renewedEffects"], **observed["reasons"]})
                offensive = move_data[move_id]["power"] > 0
                summary.update({"uses": tally["uses"], "effects": tally["effectsApplied"], "renewedEffects": tally["renewedEffects"],
                                "offensiveHits": tally["hits"] if offensive else 0,
                                "offensiveMisses": tally["misses"] if offensive else 0,
                                "statusUses": tally["uses"] if not offensive else 0})
                moves[f"{campaign}|{move_id}"].update(tally)
                conditions[f"{campaign}|{name}|{profiles[index]}|{opposing}|{opposite_profile}|{move_id}"].update(tally)
            c.update(summary)
            versus.update(summary)
            campaigns[campaign].update({k: v for k, v in summary.items() if k != "battles"})
    return dict(
        campaigns={k: dict(v, duration=distribution(times[k]), winnerHp=distribution(winners[k]),
                           offensiveGap=distribution(gaps[k]), longestDuelGap=distribution(duel_gaps[k]))
                   for k, v in campaigns.items()},
        pairings=pairings, entrants={k: entrant_summary(v) for k, v in entrants.items()},
        comparisons={k: entrant_summary(v) for k, v in comparison.items()},
        moves={k: move_summary(v) for k, v in moves.items()}, conditions={k: move_summary(v) for k, v in conditions.items()},
        potential=study["potential"], longBouts=long_bouts, **({"dashTrials": dash_trials} if dash_trials else {}))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", type=Path, help="JSON produced by CompareAutonomousMoves --balance")
    parser.add_argument("output", type=Path, help="New file for consolidated measurements")
    args = parser.parse_args()
    result = summarize(json.loads(args.input.read_text(encoding="utf-8")))
    with args.output.open("x", encoding="utf-8") as output:
        json.dump(result, output, indent=2, sort_keys=True, ensure_ascii=False)
        output.write("\n")


if __name__ == "__main__":
    main()
