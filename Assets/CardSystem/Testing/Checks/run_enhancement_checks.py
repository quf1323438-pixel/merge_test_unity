"""Unity Play 모드에서 실행: python3 Assets/CardSystem/Testing/Checks/run_enhancement_checks.py"""
from pathlib import Path
import subprocess
import time

folder = Path(__file__).resolve().parent
project = folder.parents[3]

def evaluate(code):
    result = subprocess.run(['unity', 'command', 'script', 'eval', code,
        '--project-path', str(project), '--format', 'json', '--timeout', '60'],
        capture_output=True, text=True)
    print(result.stdout.strip(), flush=True)
    if result.returncode:
        raise RuntimeError(result.stdout + result.stderr)
    return result.stdout

evaluate('''if(!UnityEngine.Application.isPlaying)throw new System.Exception("Play 모드를 먼저 시작하세요.");
var h=UnityEngine.Object.FindFirstObjectByType<HandManager>();
UnityEngine.Object.FindFirstObjectByType<TurnTestController>().enabled=false;
h.PrepareDeck(CharacterClass.Archer);h.ChangeTurn(BattleTurn.Player);return "prepare suite";''')
for _ in range(30):
    if 'READY' in evaluate('return UnityEngine.Object.FindFirstObjectByType<HandManager>().CanUseCards()?"READY":"WAIT";'):
        break
    time.sleep(.2)
else:
    raise RuntimeError('드로우가 끝나지 않았습니다.')

for name in ['CardEnhancementChecks.cs.txt', 'CardEffectChecks.cs.txt',
             'HoundEffectChecks.cs.txt', 'UpgradeEffectChecks.cs.txt', 'UpgradeInteractionChecks.cs.txt']:
    print(name, flush=True)
    evaluate((folder / name).read_text())

subprocess.run(['python3', str(folder / 'check_card_effect_turns.py')], check=True)
print('ALL ENHANCEMENT + EXISTING CARD/HOUND/TURN CHECKS PASSED', flush=True)
