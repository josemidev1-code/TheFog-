import wave, numpy as np, os
from scipy import signal
SR=44100
def leer(f):
    w=wave.open(f+".wav"); return np.frombuffer(w.readframes(w.getnframes()),"<i2").astype(float)/32768
def guardar(nombre,x,pico=0.8,fadein=0.002,fadeout=0.03):
    x=x-np.mean(x)
    x=signal.lfilter(*signal.butter(2,40/(SR/2),btype="high"),x)
    a=int(fadein*SR); b=int(fadeout*SR)
    if a: x[:a]*=np.linspace(0,1,a)
    if b: x[-b:]*=np.linspace(1,0,b)
    x=x/max(1e-9,np.abs(x).max())*pico
    os.makedirs("salida",exist_ok=True)
    with wave.open("salida/"+nombre+".wav","wb") as w:
        w.setnchannels(1);w.setsampwidth(2);w.setframerate(SR);w.writeframes((np.clip(x,-1,1)*32767).astype("<i2").tobytes())
def onsets(x, umbral_rel=6.0, sep=0.06):
    env=np.sqrt(np.convolve(x**2,np.ones(88)/88,"same"))
    piso=np.percentile(env,20)+1e-6
    on=[];i=0;n=len(x)
    while i<n:
        if env[i]>piso*umbral_rel:
            on.append(i); i+=int(sep*SR)
        else: i+=1
    return on, env, piso
def aislados(x, antes=0.12, despues=0.2, umbral=6.0):
    on,env,piso=onsets(x,umbral)
    r=[]
    for k,o in enumerate(on):
        p=on[k-1] if k>0 else -10**9; s=on[k+1] if k+1<len(on) else 10**9
        if o-p>antes*SR and s-o>despues*SR: r.append(o)
    return r, env
def bucle(x, cruce=0.4):
    c=int(cruce*SR); y=x[:-c].copy()
    y[:c]=x[:c]*np.linspace(0,1,c)+x[-c:]*np.linspace(1,0,c)
    return y
