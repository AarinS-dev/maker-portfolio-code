from collections import Counter
from loader import loadCondition, configError

data = "Assets/StreamingAssets/WaveConfig"

skewBudget = 16 # number of errors oracle makes per session 

EarlyWaves = {0, 1, 2, 3}
LateWaves = {6, 7, 8, 9}

EVEN_MIN, EVEN_MAX = 1, 2    # even skew value range (1-2)
 

POOL = None # TODO(Saf): fill in the real exorcist pool per wave, then delete the None.
ADDITION_MAX = 3 # pool can exceed wave total by at most 3 
# saf needs to make sure the pool only exceeds the total amount of zombies per wave by addition max

def loadAll():
    configs = {}
    for condition in ("early", "late", "even"):
        configs[condition] = loadCondition(f"{data}/{condition}.json")
    return configs

# practice check
def practiceCheck(configs):
    if not (configs["early"]["practiceWave"]
            == configs["late"]["practiceWave"]
            == configs["even"]["practiceWave"]):
        raise configError("practiceWave differs between condition files")
# for the practice the waves are going to be the exact same since its just a practice

# verifies everything is identifical except the skews across the 3 conds 

# makes into comparible format (leaves out skews)
def configSimplifier(config):
    newConfig = []
    for wave in config["waves"]:
        # collect this wave zone data skipping the skew field 
        zones = []
        for z in wave["zones"]:
            zoneData = (z["zoneId"], z["trueJiangshiCount"], z["humansInZone"])
            zones.append(zoneData)

        # send to new config for comparisons
        waveEntry = (wave["waveIndex"], wave["duration"], zones)
        newConfig.append(waveEntry)
    return newConfig

# makes comparisons between diff conditions
def checkWaves(configs):
    ref = configSimplifier(configs["early"])
    for cond in ("late", "even"):
        rest = configSimplifier(configs[cond])
        for refWave, otherWave in zip(ref, rest): # splits each ref value and other wave val
            if refWave != otherWave:
                raise configError(f"{cond}: waves are not the same at {refWave[0]} something is wrong with true counts, humans, durations, or zone order)") # refWave[0] because thats the wave we are on
        

# checks if skew budget matches up with the actual skews
def countSkews(config):
    n = 0
    for wave in config["waves"]:
        for zone in wave["zones"]:
            if zone["skew"] != 0: # check to see if there is a skew
                n+=1
    return n
 
def budgetChecker(configs):
    for cond, config in configs.items():
        n = countSkews(config)
        if n != skewBudget:
            raise configError(f"{cond}: {n} wrong skew budget, we needed {skewBudget}")

# checks same type of errors

# gets all skews
def skewMix(config):
    allSkews = []
    for w in config["waves"]:
        for z in w["zones"]:
            if z["skew"] != 0:
                allSkews.append(z["skew"])
    return Counter(allSkews) # takes list and counts how many distinct values there are of each number

# checks if each cond as the same type of errors present
def checkMix(configs):
    ref = skewMix(configs["early"])
    for cond in ("late", "even"):
        mix = skewMix(configs[cond])
        if mix != ref:
            raise configError(f"skew mix differs: early={dict(ref)} vs {cond}={dict(mix)}")
    positives = 0
    negatives = 0
    for skew, n in ref.items(): # formatted in type of skew, how many occurences 
        if skew > 0:
            positives = positives + n
        if skew < 0:
            negatives = negatives + n
    # (we want the same number of pos and neg errors to keep errors uniform so only thing that differs in distribution )
    if positives != negatives:
        raise configError(
            f"unbalanced skews: {positives} positive vs {negatives} negative")

# verifies placement is scattered
def checkPlacement(configs):
    for cond, allowed in (("early", EarlyWaves), ("late", LateWaves)):
        for wave in configs[cond]["waves"]:
            if any(z["skew"] != 0 for z in wave["zones"]): # if find any skews in the zone
                if wave["waveIndex"] not in allowed:
                    raise configError(
                        f"{cond}: skew found in wave {wave['waveIndex']}, outside allowed waves {sorted(allowed)}")
    for wave in configs["even"]["waves"]:
        n = 0
        for z in wave["zones"]: # checks across each zone in the wave
            if z["skew"] != 0: 
                n = n + 1
        if not (EVEN_MIN <= n <= EVEN_MAX): # each wave must have only 1-2 skews for even
            raise configError(
                f"even: wave {wave['waveIndex']} has {n} errors we need {EVEN_MIN}-{EVEN_MAX}")



 
 
CHECKS = [
    practiceCheck,
    checkWaves,
    budgetChecker,
    checkMix,
    checkPlacement,
]
 
if __name__ == "__main__": # only runs if not borrowed from
    import sys
    configs = loadAll()   # loader crashes here if any file is messed up
    failed = 0
    for check in CHECKS:
        try:
            check(configs)
            print(f"PASS {check.__name__}")
        except configError as e:
            failed += 1
            print(f"FAIL {check.__name__}: {e}")
    if failed:
        sys.exit(f"{failed} check(s) failed don't run")
    print("yay it passed")