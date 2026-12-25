import wave,numpy as np
w=wave.open('녹음_꿀꺽_원본.wav');r=w.getframerate();a=np.frombuffer(w.readframes(-1),np.int16)/32768;n=int(r*.02)
print(len(a)/r,'peak',abs(a).max())
for i in range(0,len(a)-n,n*50):
    s=a[i:i+n*50];print(f'{i/r:5.1f}',''.join(' .:-=+*#%@'[int(max(0,min(9,(20*np.log10(np.sqrt((s[j:j+n]**2).mean())+1e-7)+72)/6)))] for j in range(0,len(s)-n+1,n)))
