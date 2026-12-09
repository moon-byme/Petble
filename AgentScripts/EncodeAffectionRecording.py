"""Encode real Unity GPU frames with their measured timestamps (no interpolation)."""
import argparse
import json
from pathlib import Path
import subprocess

parser=argparse.ArgumentParser()
parser.add_argument('--ffmpeg',required=True)
parser.add_argument('--frames',default='Artifacts/Affection/FramesJpeg')
parser.add_argument('--output',default='Docs/Recordings/Affection/AffectionFull.mp4')
args=parser.parse_args()
folder=Path(args.frames).resolve()
frames=json.loads((folder/'frames.json').read_text())
if len(frames)<2:
    raise RuntimeError('At least two real frames required')
lines=[]
for i,frame in enumerate(frames):
    path=folder/frame['file']
    if not path.is_file():
        raise FileNotFoundError(path)
    # Paths are serialized to ffconcat format, never passed through a shell.
    escaped=path.as_posix().replace("'", "'\\''")
    lines.append("file '"+escaped+"'")
    duration=frames[i+1]['seconds']-frame['seconds'] if i+1<len(frames) else .08
    lines.append(f'duration {duration:.9f}')
lines.append(lines[-2])
manifest=folder/'frames.ffconcat'
manifest.write_text('\n'.join(lines)+'\n',encoding='utf-8')
output=Path(args.output);output.parent.mkdir(parents=True,exist_ok=True)
subprocess.run([args.ffmpeg,'-y','-hide_banner','-loglevel','error','-safe','0','-f','concat','-i',str(manifest),
    '-vf','vflip,format=yuv420p','-vsync','vfr','-c:v','libx264','-crf','20','-preset','fast','-movflags','+faststart',str(output)],check=True)
metadata={'source':'real Unity Game View, synthetic pointer','width':960,'height':540,'frames':len(frames),
    'seconds':frames[-1]['seconds']-frames[0]['seconds'], 'interpolation':False,'audio':False,
    'orientation':'GPU readback vertical inversion corrected during encoding',
    'focusedFrames':sum(1 for f in frames if f.get('focused') is True)}
Path('Docs/Validation/AffectionRecording.json').write_text(json.dumps(metadata,indent=2),encoding='utf-8')
print(json.dumps(metadata))
