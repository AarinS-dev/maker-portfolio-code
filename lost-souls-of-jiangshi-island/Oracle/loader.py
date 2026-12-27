import json


# error handling
VALID_ZONES = {"Farmland", "Shrine", "Housing", "Ghettos"}
VALID_SKEWS = {-2, -1, 0, 1, 2}
class configError(Exception):
    pass

def require(d, key, location):
    if key not in d:
        raise configError(f"{location}: missing '{key}'")
    return d[key]

# load logic
def loadCondition(path):
    with open(path) as f: # opening file
        raw = json.load(f)
    
    condition = require(raw,"condition", path) # checking if condition is present
    if condition not in {"early", "late", "even"}: 
        raise configError(f"{path}: unknown condition '{condition}'")
    waves = require(raw, "waves", path) # checking if waves is present

    # practice wave
    practiceWave = require(raw, "practiceWave", path)
    practiceLocation = f"{path} practice"
    if require(practiceWave, "waveIndex", practiceLocation) != -1: 
        raise configError(f"{practiceLocation}: waveIndex must be -1")
    if not require(practiceWave, "isPractice", practiceLocation):
        raise configError(f"{practiceLocation}: must be in practice mode")
            
    for zone in require(practiceWave, "zones", practiceLocation):
        zoneLocaton = f"{practiceLocation} {zone.get('zoneId', '?')}"
        zoneID = require(zone, "zoneId", zoneLocaton)
        if zoneID not in VALID_ZONES:
            raise configError(f"{zoneLocaton}: unknown zone {zoneID}")
        actual = require(zone, "trueJiangshiCount", zoneLocaton)
        skew = require(zone, "skew", zoneLocaton)
        require(zone, "humansInZone", zoneLocaton)
        if skew != 0:
            raise configError(f"{zoneLocaton}: practice skews need to = 0 not {skew}")
        if actual + skew < 0:
            raise configError(f"Can't do a negative value ({zoneLocaton})")



    if len(waves) != 10:
        raise configError(f"{path}: expected 10 waves, there is {len(waves)} present")
    
    for i, wave in enumerate(waves):
        location = f"{path}, wave[{i}]" # tracks location
        if require(wave, "waveIndex", location) != i: # checks if wave index matches position
            raise configError(f"{location}: waveIndex doesn't match its position")
        require(wave, "duration", location)
        
        for zone in require(wave, "zones", location):
            zoneLocaton = f"{location} {zone.get('zoneId', '?')}"
            zoneID = require(zone, "zoneId", zoneLocaton)
            if zoneID not in VALID_ZONES:
                raise configError(f"{zoneLocaton}: unknown zone {zoneID}")
            actual = require(zone, "trueJiangshiCount", zoneLocaton)
            skew = require(zone, "skew", zoneLocaton)
            require(zone, "humansInZone", zoneLocaton)
            if skew not in VALID_SKEWS:
                raise configError(f"{zoneLocaton}: skew {skew} invalid")
            if actual + skew < 0:
                raise configError(f"Can't do a negative value ({zoneLocaton})")
    return raw

if __name__ == "__main__":
    data = loadCondition("Assets/StreamingAssets/WaveConfig/early.json")
    for wave in data["waves"]:
        for zone in wave["zones"]:
            report = zone["trueJiangshiCount"] + zone["skew"]
            print(f"wave {wave['waveIndex']} in {zone['zoneId']}. Actual = {zone['trueJiangshiCount']}, oracle says {report}")