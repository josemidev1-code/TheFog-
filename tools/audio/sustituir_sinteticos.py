"""THE FOG - sustituye los sonidos sintetizados (Audio/Sint, Audio/Inquietante) por grabaciones reales CC0.

Hilo «sonidos reales», 2/12/2026. Las grabaciones (vistas previas HQ de Freesound, CC0) se bajan a una carpeta de
trabajo como <clave>.wav (mono 44,1 kHz); de dónde sale cada una está en tools/audio/FUENTES.md. Este script corta,
hace los bucles sin costura y nivela cada archivo al nivel del sintético al que sustituye (medidas de los originales en
medidas.json: duración, pico y RMS). Uso: python3 sustituir_sinteticos.py   (desde la carpeta de trabajo)
"""
import wave, numpy as np, json, os
from scipy import signal
from scipy.signal import find_peaks
SR=44100
MED=json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),"medidas_sinteticos.json")))
OUT="salida"; os.makedirs(OUT,exist_ok=True)
_cache={}
def leer(f):
    if f not in _cache:
        w=wave.open(f+".wav"); x=np.frombuffer(w.readframes(w.getnframes()),"<i2").astype(float)/32768
        # recorta el silencio digital del final (oggs cortados)
        nz=np.nonzero(np.abs(x)>1e-4)[0]; x=x[:nz[-1]+1] if len(nz) else x
        x=signal.lfilter(*signal.butter(2,30/(SR/2),btype="high"),x)
        _cache[f]=x
    return _cache[f]
def db(v): return 10**(v/20)
def escribir(dest,x):
    p=os.path.join(OUT,dest); os.makedirs(os.path.dirname(p),exist_ok=True)
    with wave.open(p,"wb") as w:
        w.setnchannels(1);w.setsampwidth(2);w.setframerate(SR);w.writeframes((np.clip(x,-1,1)*32767).astype("<i2").tobytes())
def fades(x,a=0.003,b=0.03):
    x=x.copy(); a=int(a*SR); b=min(int(b*SR),len(x)//2)
    if a: x[:a]*=np.linspace(0,1,a)
    if b: x[-b:]*=np.linspace(1,0,b)
    return x
def nivel_pico(dest,x):
    m=MED[dest]; return x/max(1e-9,np.abs(x).max())*db(m["pico"])
def nivel_rms(dest,x):
    m=MED[dest]; r=np.sqrt((x**2).mean()); y=x/max(1e-9,r)*db(m["rms"])
    pk=np.abs(y).max()
    if pk>0.95:  # limitador suave
        lim=0.6; y=np.where(np.abs(y)>lim,np.sign(y)*(lim+(0.95-lim)*np.tanh((np.abs(y)-lim)/(0.95-lim))),y)
    return y
def bucle(x,c=0.3):
    c=int(c*SR); y=x[:-c].copy(); y[:c]=x[:c]*np.linspace(0,1,c)+x[-c:]*np.linspace(1,0,c); return y
def eventos(x,dist=0.12,prom=0.5):
    env=np.sqrt(np.convolve(x**2,np.ones(110)/110,"same"))
    pk,_=find_peaks(env,distance=int(dist*SR),prominence=np.percentile(env,95)*prom)
    # arranque: retrocede hasta que la envolvente cae al 20 % del pico
    on=[]
    for p in pk:
        i=p
        while i>0 and env[i]>env[p]*0.2 and p-i<int(0.05*SR): i-=1
        on.append((i,env[p]))
    return on
def tramo_tranquilo(x,dur,t0=0,t1=None):
    n=int(dur*SR); t1=len(x)-n if t1 is None else min(int(t1*SR),len(x))-n; t0=min(t0,max(0,(len(x)-n)/SR)); best=None
    for i in range(int(t0*SR),max(int(t0*SR)+1,t1),int(0.05*SR)):
        s=x[i:i+n]
        if len(s)<n: break
        cf=np.abs(s).max()/max(1e-9,np.sqrt((s**2).mean()))
        if best is None or cf<best[0]: best=(cf,i)
    if best is None: best=(0,max(0,len(x)-n))
    return x[best[1]:best[1]+n]
def golpes(dest_pat,fuente,n,dur,pre=0.01,dist=0.12,prom=0.5,saltar=0,variar=False,fade=0.03,hp=None):
    x=leer(fuente)
    if hp: x=signal.lfilter(*signal.butter(2,hp/(SR/2),btype="high"),x)
    todos=sorted(i for i,_ in eventos(x,dist,prom))
    ev=eventos(x,dist,prom); ev=[e for e in ev if e[0]-int(pre*SR)>=0 and e[0]+int(dur*SR)<=len(x)]
    ev=sorted(ev,key=lambda e:-e[1])[saltar:]   # los más claros primero
    hechos=0; k=0
    while hechos<n and ev:
        i,_=ev[k%len(ev)]; s=x[i-int(pre*SR):i-int(pre*SR)+int(dur*SR)].copy()
        sig=[j for j in todos if j>i+int(0.06*SR)]
        if sig and sig[0]-i < int(dur*SR):   # corta antes del siguiente golpe y rellena con silencio
            m=sig[0]-int(0.02*SR)-(i-int(pre*SR)); s[m:]=0; s[:m]=fades(s[:m],0.0,min(fade,m/SR/3))
        if k>=len(ev) or variar:
            f=[1.0,0.93,1.07,0.88,1.12,0.97][hechos%6]
            if f!=1.0: s=signal.resample(s,int(len(s)*f))[:int(dur*SR)]
        dest=dest_pat.format(hechos+1); escribir(dest,nivel_pico(dest,fades(s,0.002,fade))); hechos+=1; k+=1
    return hechos
def lazo(dest,fuente,dur,t0=0,t1=None,c=0.3,lp=None):
    x=leer(fuente)
    if lp: x=signal.lfilter(*signal.butter(3,lp/(SR/2)),x)
    s=tramo_tranquilo(x,dur+c,t0,t1); escribir(dest,nivel_rms(dest,bucle(s,c)))
def suelto(dest,fuente,t0,dur,modo="pico",fa=0.005,fb=0.1,factor=1.0):
    x=leer(fuente); s=x[int(t0*SR):int((t0+dur)*SR)].copy()
    if factor!=1.0: s=signal.resample(s,int(len(s)*factor))
    s=fades(s,fa,fb); escribir(dest,nivel_pico(dest,s) if modo=="pico" else nivel_rms(dest,s))

# ------------------------------------------------------------------ el trabajo
S="Sint/"; I="Inquietante/"
# --- Sint
suelto(S+"apagon.wav","apagon",1.75,0.9,fb=0.25)
golpes(S+"boton_clic.wav","boton",1,0.1,pre=0.005,dist=0.5,fade=0.02)
x=leer("dron"); escribir(S+"dron_bucle.wav",nivel_rms(S+"dron_bucle.wav",bucle(x[:int(16.5*SR)],0.5)))
y=signal.lfilter(*signal.butter(3,300/(SR/2)),x[int(16.5*SR):]); escribir(S+"subsuelo_bucle.wav",nivel_rms(S+"subsuelo_bucle.wav",bucle(y[:int(8.4*SR)],0.4)))
lazo(S+"emisora_llamada_bucle.wav","interf",3.0,1.5,4.8)
lazo(S+"estatica_radio_bucle.wav","walkiestat",3.0,3.6,8.6)
suelto(S+"explosion_lejana.wav","explosion",2.95,4.5,fb=1.0)
lazo(S+"gasolina.wav","gasolina",2.4,0.5,7.5,c=0.05)
lazo(S+"generador_bucle.wav","generador",4.0,0,5.3)
golpes(S+"generador_tiron.wav","tiron",1,0.7,pre=0.02,dist=0.4,prom=0.3,fade=0.1)
golpes(S+"golpe_puerta.wav","golpe",1,0.42,pre=0.005,dist=0.3,fade=0.08)
golpes(S+"interruptor_clic.wav","interruptor",1,0.14,pre=0.005,dist=0.2,fade=0.03)
suelto(S+"luz_enciende.wav","luz",0.88,0.5,fb=0.12)
suelto(S+"mision_nueva.wav","lapiz",6.4,0.9,fa=0.02,fb=0.15)
suelto(S+"mision_hecha.wav","lapiz",2.0,0.35,fa=0.01,fb=0.08)
golpes(S+"papel.wav","papel",1,0.35,pre=0.02,dist=0.3,fade=0.08)
golpes(S+"rama_1.wav","rama1",1,0.3,pre=0.005,dist=0.5,fade=0.08)
golpes(S+"rama_2.wav","rama2",1,0.3,pre=0.005,dist=0.5,fade=0.08)
# reloj: cortar justo antes de un tic y terminar justo antes de otro (bucle exacto ~2 s)
x=leer("reloj"); ev=sorted(i for i,_ in eventos(x,0.25,0.4)); 
per=np.median(np.diff(ev)); k=max(1,int(round(2.0*SR/per))); a=ev[1]-int(0.01*SR)
escribir(S+"reloj_bucle.wav",nivel_rms(S+"reloj_bucle.wav",x[a:a+int(round(k*per))]))
suelto(S+"tablet_aviso.wav","stopwatch",0.36,0.35,fa=0.002,fb=0.05)
suelto(S+"tablet_error.wav","pager",3.0,0.39,fa=0.003,fb=0.05,factor=1.25)
suelto(S+"tablet_zumbido.wav","vibra",0.25,0.8,fa=0.01,fb=0.12)
lazo(S+"tele_nieve_bucle.wav","tvnieve",2.0,0,7.0,c=0.15)
z=leer("zumbido"); z2=signal.lfilter(*signal.butter(2,90/(SR/2),btype="high"),z)
escribir(S+"tele_zumbido_bucle.wav",nivel_rms(S+"tele_zumbido_bucle.wav",bucle(z2[int(2.5*SR):int(4.7*SR)],0.2)))
escribir(S+"zumbido_electrico_bucle.wav",nivel_rms(S+"zumbido_electrico_bucle.wav",bucle(z[int(0.2*SR):int(2.4*SR)],0.2)))
lazo(S+"voz_intrusa_bucle.wav","onda",6.0,19.0,26.0,c=0.4)
lazo(S+"voz_radio_bucle.wav","onda",8.0,0,12.0,c=0.4)
suelto(S+"walkie_abrir.wav","walkiestat",2.08,0.22,fa=0.002,fb=0.05)
suelto(S+"walkie_pitido.wav","pager",0.2,0.36,fa=0.003,fb=0.05)
# Sint/brasas_bucle: 8 s de Audio/Real/brasas_bucle (estufa de Yellowstone), nivelado al sintético.
# --- Inquietante
golpes(I+"Agua/gota_{}.wav","goteo",6,0.9,pre=0.01,dist=0.5,prom=0.3,variar=True,fade=0.3)
lazo(I+"Agua/goteo_bucle.wav","goteo",12.0,0,17.0,c=0.5)
lazo(I+"Aire/niebla_rendija_bucle.wav","rendija",3.0,0,3.2,c=0.15)
cr=leer("crmadera"); cr2=leer("crmadera2")
for j,(src,t0,d,f) in enumerate([(cr,0.0,1.5,1.0),(cr,1.3,1.6,1.0),(cr2,0.0,1.9,1.0),(cr,0.0,1.5,0.85),(cr,1.3,1.6,0.88),(cr2,0.0,1.9,0.8)],1):
    s=src[int(t0*SR):int((t0+d)*SR)]; s=signal.resample(s,int(len(s)/f)) if f!=1 else s
    dest=I+f"Crujidos/madera_{j}.wav"; escribir(dest,nivel_pico(dest,fades(s,0.02,0.3)))
for j,(src,t0) in enumerate([("crmetal",0.8),("crmetal",5.5),("crmetal2",0.5),("crmetal2",5.6),("crmetal",3.0),("crmetal2",3.0)],1):
    dest=I+f"Crujidos/metal_{j}.wav"; suelto(dest,src,t0,5.0,fa=0.2,fb=0.8)
for j,t0 in enumerate([0.3,2.6,4.6],1): suelto(I+f"Cuerpos/respiracion_{j}.wav","respira",t0,2.6 if t0>4 else 4.6,fa=0.05,fb=0.3)
lazo(I+"Cuerpos/respiracion_bucle.wav","respira",6.0,0.2,6.5,c=0.4)
for j,t0 in enumerate([2.8,11.0,17.0],1): suelto(I+f"Cuerpos/tarareo_{j}.wav","tararea",t0,8.2,fa=0.3,fb=0.8)
lazo(I+"Maquinas/extractores_bucle.wav","extractor",8.0,0,18.5,c=0.5)
golpes(I+"Pasos/grava_pesada_{}.wav","pgrava",6,0.8,pre=0.01,dist=0.35,prom=0.4,fade=0.2)
golpes(I+"Pasos/hojas_pesada_{}.wav","phojas",6,0.85,pre=0.01,dist=0.35,prom=0.4,fade=0.2)
golpes(I+"Pasos/hormigon_pesada_{}.wav","phorm",6,0.8,pre=0.01,dist=0.35,prom=0.4,fade=0.2)
golpes(I+"Pasos/madera_pesada_{}.wav","pmadera",6,0.95,pre=0.01,dist=0.5,prom=0.4,fade=0.25)
golpes(I+"Pasos/metal_pesada_{}.wav","pmetal",6,1.7,pre=0.01,dist=0.3,prom=0.4,variar=True,fade=0.6)
for j,t0 in enumerate([2.8,5.6,8.3,10.6],1): suelto(I+f"Pasos/arrastre_{j}.wav","arrastre",t0,1.65,fa=0.03,fb=0.3)
suelto(I+"Pueblo/persiana_1.wav","persiana",0.4,3.2,fa=0.1,fb=0.5)
suelto(I+"Pueblo/persiana_2.wav","persiana",3.9,3.2,fa=0.1,fb=0.5)
lazo(I+"Pueblo/campana_viento.wav","campana",9.0,0,17.0,c=0.1)
g2=leer("golpe2"); g=leer("golpe")
def doble(dest,a,b,hueco):
    s=np.zeros(int(2.53*SR)); s[:len(a)]+=a; i=int(hueco*SR); s[i:i+len(b)]+=b[:len(s)-i]; escribir(dest,nivel_pico(dest,fades(s,0.002,0.3)))
doble(I+"Puertas/golpe_doble_1.wav",g2[int(0.68*SR):int(1.25*SR)],g2[int(1.55*SR):int(2.0*SR)],0.9)
doble(I+"Puertas/golpe_doble_2.wav",g[int(0.24*SR):int(0.52*SR)],g[int(0.24*SR):int(0.52*SR)]*0.8,0.5)
doble(I+"Puertas/golpe_doble_3.wav",g2[int(0.3*SR):int(0.66*SR)],g2[int(1.0*SR):int(1.5*SR)],1.2)
golpes(I+"Ropa/roce_{}.wav","ropa",8,0.33,pre=0.03,dist=0.4,prom=0.3,fade=0.1,hp=180)
golpes(I+"Ropa/ropa_humeda_{}.wav","ropah",6,0.34,pre=0.03,dist=0.3,prom=0.3,variar=True,fade=0.1,hp=120)
