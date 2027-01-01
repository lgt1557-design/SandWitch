# 후보마다 처음 소리가 나는 때, 가장 큰 때, 0.1초마다의 크기(dB)를 잰다
import subprocess, glob, math, array, os
here = os.path.dirname(os.path.abspath(__file__))
for f in sorted(glob.glob(here + '/*_[0-9].wav')):
    d = array.array('h', subprocess.run(['ffmpeg','-v','error','-i',f,'-ac','1','-ar','48000','-f','s16le','-'],capture_output=True).stdout)
    n = 4800
    r = [20*math.log10(max(1e-5, math.sqrt(sum(x*x for x in d[i:i+n])/n)/32768)) for i in range(0, len(d)-n+1, n)]
    top = max(r)
    pk = max(range(len(d)), key=lambda i: abs(d[i]))
    print(os.path.basename(f), f'{len(d)/48000:.2f}s', '최고', f'{pk/48000:.2f}s', f'{20*math.log10(max(1,abs(d[pk]))/32768):.0f}dB', '|', ' '.join(str(max(0, round(9+(x-top)/4))) for x in r))
