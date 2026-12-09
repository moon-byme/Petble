"""Inspect actual hand positions captured from the Game View after confirmation."""
import json
from pathlib import Path
frames=json.loads(Path('Artifacts/Affection/FramesJpeg/frames.json').read_text())
samples=[f for f in frames if f.get('handVisible') and f.get('stroking') and 1<=f.get('reactionAge',-1)<=3.5]
xs=[f['handRelativeX'] for f in samples];ys=[f['handRelativeY'] for f in samples]
def turns(values):
 signs=[1 if b-a>0.1 else -1 if b-a<-.1 else 0 for a,b in zip(values,values[1:])]
 signs=[s for s in signs if s];return sum(a!=b for a,b in zip(signs,signs[1:]))
result={'source':'real Game View hand position relative to head; synthetic input',
 'samples':len(samples),'focusedFrames':sum(f.get('focused') is True for f in frames),'frames':len(frames),
 'horizontalSpan':max(xs)-min(xs) if xs else 0,'verticalSpan':max(ys)-min(ys) if ys else 0,'horizontalTurns':turns(xs),'verticalTurns':turns(ys)}
result['passed']=len(samples)>=8 and result['horizontalSpan']<1 and result['verticalSpan']>10 and result['verticalTurns']>=2
Path('Artifacts/PettingPolish').mkdir(parents=True,exist_ok=True)
Path('Artifacts/PettingPolish/motion.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
print(json.dumps(result))
if not result['passed']:raise SystemExit('Petting motion not sufficiently captured; inspect visibility/focus and video')
