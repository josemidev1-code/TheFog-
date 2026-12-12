"""Blender 5.2 en segundo plano. Desde la raíz de Unity: blender -b --factory-startup -P ArtSource/Plaza/plaza.py -- .
Coordenadas Blender en metros. El frente mira a -Y, equivalente a +Z glTF. No modifica escenas de Unity."""
import bpy,bmesh,sys,struct,json,math,random
from pathlib import Path
from math import sin,cos,pi,radians,sqrt
from mathutils import Vector, Matrix
raiz=Path(sys.argv[sys.argv.index('--')+1]).resolve()
dest=Path(__file__).resolve().parents[2]/'Assets/Models/Retro/Valdara/Plaza'
dest.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mats={}; escala={}; tint={}; fotos={}
def material(n,tex,c,l=2,r=.82,metal=0):
    m=bpy.data.materials.new(n);m.use_nodes=True
    nodos=m.node_tree.nodes
    bs=nodos.get('Principled BSDF')
    bs.inputs['Roughness'].default_value=r;bs.inputs['Metallic'].default_value=metal
    if tex:
        if tex not in fotos:
            ruta=next((raiz/'Assets/Art/Retro/Materiales'/tex).glob('*_Color.jpg'))
            im=bpy.data.images.load(str(ruta));im.scale(512,512);im.pack();fotos[tex]=im
        a=nodos.new('ShaderNodeTexImage');a.image=fotos[tex]
        m.node_tree.links.new(a.outputs['Color'],bs.inputs['Base Color'])
    tint[n]=[v**2.2 for v in c]+[1]
    mats[n]=m;escala[n]=l
    return n
cal=material('Cal vieja','Plaster007',(.80,.79,.72),3.7)
s=material('Caliza','Concrete031',(.91,.855,.73),1.6)
p=material('Piedra de sombra','Concrete031',(.68,.65,.56),1.9)
h=material('Verdin','Rock030',(.54,.57,.46),1.1)
hierro=material('Forja','Metal053B',(.25,.26,.24),.7,.58,.34)
br=material('Bronce','Metal053B',(.65,.535,.363),.55,.58,.36)
m=material('Nogal','Wood062',(.74,.59,.48),1.45)
osc=material('Madera mojada','Wood062',(.42,.36,.33),1.25)
ve=material('Verde botella','PaintedWood007A',(.37,.49,.43),1.65)
vid=material('Vidrio ahumado',None,(.115,.159,.159),1,.27,.15)
agua=material('Agua estancada','Metal053B',(.21,.32,.31),2.6,.18,.18)
tej=material('Teja cocida','RoofingTiles006',(.73,.65,.57),1.7)
iv=material('Marfil','Plaster007',(.99,.924,.758),.75)
V=[];F=[];M=[]
def pieza(mat,vs,fs):
    k=len(V);V.extend(vs)
    for f in fs:F.append(tuple(k+i for i in f));M.append(mat)
def extr(mat,perfil,y0,y1):
    n=len(perfil)
    pieza(mat,[(x,y,z) for y in (y0,y1) for x,z in perfil],[list(range(n)),list(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)])
def tabla(mat,x,y,z,w,d,a,b=0):
    # Sección con cantos cortados
    u=w/2;v=a/2;b=min(b,u*.8,v*.8)
    pts=[(-u,-v),(u,-v),(u,v),(-u,v)] if b==0 else [(-u+b,-v),(u-b,-v),(u,-v+b),(u,v-b),(u-b,v),(-u+b,v),(-u,v-b),(-u,-v+b)]
    extr(mat,[(x+i,z+j) for i,j in pts],y-d/2,y+d/2)
def giro(mat,base,perfil,n=12,eje=(0,0,1),ang=0):
    q=Vector((0,0,1)).rotation_difference(Vector(eje).normalized())
    vs=[];fs=[]
    for r,z in perfil:
        for i in range(n):
            t=i*2*pi/n+ang;vs.append(Vector(base)+q@Vector((r*cos(t),r*sin(t),z)))
    for k in range(len(perfil)-1):
        for i in range(n):
            a=k*n+i;b=k*n+(i+1)%n;fs.append((a,b,b+n,a+n))
    fs.extend([list(range(n)),list(range(len(vs)-n,len(vs)))])
    pieza(mat,vs,fs)
def vara(mat,A,B,r,n=7):
    d=Vector(B)-Vector(A);giro(mat,A,[(r,0),(r,d.length)],n,d)
def arco(mat,x,y,z,ri,ro,a,b,d,n=16):
    for i in range(n):
        t=a+(b-a)*i/n;u=t+(b-a)/n
        extr(mat,[(x+r*cos(k),z+r*sin(k)) for r,k in [(ri,t),(ro,t),(ro,u),(ri,u)]],y,y+d)
def disco(mat,x,y,z,r,d,n=32):
    giro(mat,(x,y,z),[(r,0),(r,d)],n,(0,1,0))
def exportar(nombre):
    mesh=bpy.data.meshes.new(nombre)
    mesh.from_pydata(V,[],F);mesh.update()
    assert not mesh.validate(), nombre
    usados=list(dict.fromkeys(M))
    for mat in usados:mesh.materials.append(mats[mat])
    for f,t in zip(mesh.polygons,M):f.material_index=usados.index(t)
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bmesh.ops.triangulate(bm,faces=list(bm.faces))
    bm.to_mesh(mesh);bm.free();mesh.update()
    uv=mesh.uv_layers.new()
    for f in mesh.polygons:
        k=max(range(3),key=lambda j:abs(f.normal[j]));a,b=[(1,2),(0,2),(0,1)][k]
        l=escala[usados[f.material_index]]
        for j in f.loop_indices:
            pt=mesh.vertices[mesh.loops[j].vertex_index].co
            uv.data[j].uv=(pt[a]/l,pt[b]/l)
    ob=bpy.data.objects.new(nombre,mesh);bpy.context.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
    path=dest/(nombre+'.glb')
    bpy.ops.export_scene.gltf(filepath=str(path),use_selection=True,export_format='GLB',export_image_format='JPEG',export_jpeg_quality=90,export_yup=True,export_cameras=False,export_lights=False)
    raw=path.read_bytes();jlen=struct.unpack_from('<I',raw,12)[0];doc=json.loads(raw[20:20+jlen])
    for ma in doc['materials']:
        ma['pbrMetallicRoughness']['baseColorFactor']=tint[ma['name']]
        ma['doubleSided']=False
    datos=json.dumps(doc,ensure_ascii=False,separators=(',',':')).encode();datos+=b' '*(-len(datos)%4);binario=raw[20+jlen:]
    path.write_bytes(struct.pack('<4sIII4s',b'glTF',2,20+len(datos)+len(binario),len(datos),b'JSON')+datos+binario)
    print(nombre,len(mesh.polygons),'triangulos',list(ob.dimensions))
    V.clear();F.clear();M.clear()
def pilon():
    # Anillos octogonales con juntas radiales y gotas de cal.
    for o,i,z,t,mat in [(1.74,.01,-.16,.22,p),(1.72,1.43,.06,.10,h),(1.69,1.45,.16,.32,p),(1.735,1.40,.48,.055,h),(1.775,1.39,.535,.095,s),(1.736,1.41,.63,.035,s)]:
        for j in range(8):
            a=j*pi/4
            vs=[]
            for zz in [z,z+t]:
                for r,b in [(i,-1),(o,-1),(o,1),(i,1)]:
                    k=b*(r*.41421356-.003)
                    vs.append((r*cos(a)-k*sin(a),r*sin(a)+k*cos(a),zz))
            pieza(mat,vs,[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
    giro(agua,(0,0,0),[(1.56,.425),(1.56,.45)],8,ang=pi/8)
    for mat,pf in [(h,[(.57,.05),(.57,.48),(.47,.54)]),(s,[(.47,.54),(.47,.66),(.39,.73),(.39,.8),(.35,.82),(.32,1.58),(.36,1.61),(.36,1.68),(.44,1.73),(.44,1.81)]),(p,[(.45,1.81),(.45,1.86),(.36,1.89),(.26,2),(.18,2.01)]),(s,[(.19,2.01),(.2,2.07),(.14,2.10),(.125,2.16),(.177,2.22),(.19,2.29),(.165,2.38),(.102,2.44),(.02,2.47)])]:
        giro(mat,(0,0,0),pf,8,ang=pi/8)
    for j in range(4):
        a=j*pi/2;e=Vector((cos(a),sin(a),0));v=Vector((0,0,1.36))
        giro(br,v,[(.145,.285),(.15,.333),(.12,.355),(.11,.38),(.068,.4),(.054,.46),(.048,.64),(.07,.66),(.07,.71),(.045,.717)],10,e)
        vara(hierro,v+e*.716,v+e*.722,.039)
        for k in [-1,0,1]:
            q=v+e*.301+Vector((-sin(a),cos(a),0))*k*.065
            vara(h,q-Vector((0,0,.115)),q-Vector((0,0,.3+.11*cos(j+k))),.012)
    exportar('FuenteOchavada')
pilon()

def letras(txt,z,y,w):
    # Rótulo de caracteres trazados, sin fuentes externas.
    trazos={'A':'00 24 40|11 31','Y':'04 22 44|22 20','U':'04 01 10 30 41 44','N':'00 04 40 44','T':'04 44|24 20','M':'00 04 22 44 40','I':'04 44|24 20|00 40','E':'44 04 00 40|02 32','O':'01 03 14 34 43 41 30 10 01'}
    u=w/(len(txt)*6-2)
    for i,c in enumerate(txt):
        for trozo in trazos[c].split('|'):
            pts=[(-w/2+i*6*u+int(a)*u,y,z+(int(b)-2)*u*1.35) for a,b in trozo.split()]
            for a,b in zip(pts,pts[1:]):vara(iv,a,b,.012,5)
def moldura(x,z,w,a,mat,prof=-.13):
    for k in (-1,1):
        tabla(mat,x+k*(w/2+.074),prof/2,z,.147,-prof,a+.06)
    tabla(mat,x,prof/2,z+a/2+.095,w+.36,-prof,.19,.02)
    tabla(s,x,prof*.66,z+a/2+.191,w+.47,-prof*1.33,.056)
    tabla(p,x,prof*.67,z-a/2-.055,w+.38,-prof*1.4,.11)
def ventana(x,z,w,a,alta=False):
    moldura(x,z,w,a,p)
    tabla(vid,x,.095,z,w+.015,.055,a+.02)
    for i in (-1,0,1):tabla(ve,x+i*(w/2-.036),.02,z,.072,.126,a)
    for i in range(5 if alta else 4):tabla(ve,x,.01,z-a/2+.033+(a-.066)*i/(4 if alta else 3),w,.08,.066 if i==0 else .045)
    if alta:
        for i in (-1,1):
            xx=x+i*(w/2+.394)
            tabla(ve,xx,-.078,z,.436,.06,a,.022)
            for k in range(12):tabla(osc,xx,-.119,z-.98+.175*k,.344,.034,.045)
            for k in (-1,1):tabla(hierro,xx,-.15,z+.83*k,.393,.02,.055)
    else:
        for j in range(7):
            xx=x+(j-3)*.131
            vara(hierro,(xx,-.153,z-a/2),(xx,-.153,z+a/2),.016,6)
            giro(hierro,(xx,-.153,z),[(.017,-.09),(.038,0),(.017,.09)],5)
        for k in (-1,1):tabla(hierro,x,-.15,z+k*.42,w+.14,.042,.043)
def puerta(ancho,base,tope,redonda):
    w=ancho/2
    for i in range(16):
        x=(i-7.5)*ancho/16
        b=tope+(sqrt(max(0,w*w-x*x)) if redonda else 0)
        tabla(m if i%4 else osc,x,.015,(base+b)/2,ancho/16-.003,.15,b-base)
    for k in (-1,1):
        for x in [k*(w-.055),k*.054]:
            tabla(osc,x,-.078,(tope+base)/2,.106,.064,tope-base)
        for v in [.1,.45,1.35,2.1]:
            tabla(osc,k*w*.5,-.083,base+v,w-.015,.067,.117)
            for j in (.14,.83):disco(br,k*w*j,-.139,base+v,.026,.037,7)
        arco(br,.165*k,-.186,base+1.18,.065,.09,0,2*pi,.028,12)
        disco(br,.165*k,-.192,base+1.26,.045,.112,8)
    tabla(osc,0,.119,(base+tope)/2,ancho,.05,tope-base)
def muro(huecos,H,mat):
    alturas=sorted(set([-.12,H]+[z for _,_,b,t in huecos for z in [b,t]]))
    for a,b in zip(alturas,alturas[1:]):
        x=-4.4
        for c,w,l,r in sorted(huecos):
            if a>=l and b<=r:
                t=c-w/2
                if t>x:tabla(mat,(x+t)/2,.106,(a+b)/2,t-x,.22,b-a)
                x=c+w/2
        tabla(mat,(x+4.4)/2,.106,(a+b)/2,4.4-x,.22,b-a)
def ayuntamiento():
    muro([(0,1.6,0,2.8)]+[(x,.9,1,2.2) for x in [-2.816,2.816]]+[(x,1,3.4,5.7) for x in [-2.64,0,2.64]],7,cal)
    for k in (-1,1):
        tabla(p,k*2.675,-.038,.386,3.45,.105,.94)
        tabla(h,k*2.675,-.092,.07,3.45,.058,.24)
        for i in range(15):
            w=.43+.19*(i%2)
            tabla(s if i%3 else p,k*(4.42-w/2),-.048,.232+i*.45,w,.122,.442,.014)
        ventana(k*2.816,1.6,.9,1.2)
        vara(hierro,(k*4.06,-.148,.06),(k*4.06,-.148,6.82),.056,8)
        for z in [.4,2.7,5.75]:giro(hierro,(k*4.06,-.148,z),[(.078,0),(.078,.06)],8)
    for x in [-2.64,0,2.64]:ventana(x,4.55,1,2.3,True)
    puerta(1.6,0,2.8,False);moldura(0,1.4,1.6,2.8,s,-.18)
    for x in [-3.48,-1.98,-.84,.84,1.98,3.48]:
        tabla(p,x,-.18,3.2,.22,.38,.195,.02)
        vara(hierro,(x,-.12,2.88),(x,-.57,3.32),.036)
    for a,z,b,d,mat in [(8.86,3.25,.13,.22,p),(7.7,3.36,.1,.69,s),(8.86,6.64,.12,.19,p),(8.93,6.78,.16,.28,s),(8.97,6.9,.09,.39,m)]:
        tabla(mat,0,-d/2,z,a,d,b)
    # Balcón de forja con fiadores y rosetas
    for z in [3.49,4.18,4.32]:tabla(hierro,0,-.644,z,7.63,.062,.048)
    for i in range(43):
        x=(i-21)*.18
        vara(hierro,(x,-.644,3.4),(x,-.644,4.35),.026 if i%7==0 else .014,5)
        if i%2==1:
            extr(hierro,[(x-.068,3.84),(x,3.98),(x+.068,3.84),(x,3.70)],-.664,-.623)
            disco(br,x,-.676,3.84,.03,.032,6)
    for k in (-1,1):
        for i in range(5):
            y=-.644+i*.15
            vara(hierro,(k*3.78,y,3.4),(k*3.78,y,4.33),.022,5)
        tabla(hierro,k*3.78,-.32,4.32,.052,.66,.054)
    tabla(osc,0,-.092,6.295,3.01,.19,.48,.06)
    tabla(ve,0,-.2,6.295,2.94,.04,.405,.045)
    letras('AYUNTAMIENTO',6.295,-.24,2.62)
    for i in range(25):tabla(p,(i-12)*.35,-.17,6.573,.144,.23,.124)
    extr(cal,[(-1.35,6.82),(1.35,6.82),(1.35,8.64),(0,9.42),(-1.35,8.64)],-.435,.25)
    for k in [-1,1]:
        tabla(p,k*1.214,-.45,7.76,.203,.20,1.78)
        for z in [6.97,8.55]:tabla(s,k*1.214,-.478,z,.319,.242,.19)
        extr(s,[(0,9.35),(1.51*k,8.5),(1.51*k,8.7),(0,9.55)],-.62,.32)
        extr(tej,[(0,9.55),(1.57*k,8.67),(1.57*k,8.78),(0,9.66)],-.66,.38)
    # Reloj detenido a las cuatro durante el apagón.
    disco(iv,0,-.515,7.844,.666,.13)
    for r,t,mat in [(.664,.096,p),(.598,.063,hierro),(.579,.02,br)]:arco(mat,0,-.575,7.844,r,r+t,0,2*pi,.13,32)
    for i in range(12):
        t=i*pi/6
        vara(hierro,(.434*sin(t),-.55,7.844+.434*cos(t)),(.542*sin(t),-.55,7.844+.542*cos(t)),.023,5)
    vara(hierro,(0,-.59,7.844),(0,-.59,8.28),.026)
    vara(hierro,(0,-.59,7.844),(.311,-.59,7.664),.038)
    disco(br,0,-.65,7.844,.063,.071,10)
    exportar('CasaConsistorial')
ayuntamiento()

def iglesia():
    muro([(0,2,.15,3.4),(0,1.0,5.2,6.6)],8.5,p)
    for k in (-1,1):
        tabla(h,k*2.88,-.078,.47,3.06,.14,1.05)
        tabla(s,k*2.88,-.102,1.02,3.06,.24,.14)
        for i in range(17):
            w=.58+.24*(i%2)
            tabla(p if i%4==0 else s,k*(4.42-w/2),-.068,.25+i*.50,w,.175,.491,.024)
        for i in range(7):
            tabla(s if i%3 else p,k*1.221,-.165,.35+i*.339,.428,.355,.331,.014)
        for z in [.385,2.50]:tabla(s,k*1.226,-.202,z,.594,.45,.273,.035)
        for x in [2.876]:
            tabla(p,k*x,-.128,4.21,.432,.27,6.26)
            tabla(s,k*x,-.165,4.21,.31,.277,6.22)
            for z in [1.32,7.36]:tabla(s,k*x,-.188,z,.57,.386,.283,.02)
    # Dovelas independientes con clave resaltada.
    puerta(2,.19,2.52,True)
    disco(osc,0,.107,2.51,1.0,.07)
    for j in range(15):
        a,b=j*pi/15+.003,(j+1)*pi/15-.003
        arco(s if j%3 or j==0 else p,0,-.415 if j==7 else -.334,2.52,.994,1.529 if j==7 else 1.438,a,b,.445,2)
    arco(p,0,-.375,2.52,1.415,1.53,0,pi,.399,30)
    arco(osc,0,-.102,2.52,.918,1.005,0,pi,.19,28)
    tabla(p,0,-.18,4.189,3.53,.39,.147,.036)
    tabla(s,0,-.265,4.312,3.81,.535,.115)
    # Rosetón: fondo opaco de piedra fuera del círculo, celosía sobre el vidrio de la escena.
    for j in range(32):
        a,b=j*pi/16,(j+1)*pi/16
        def punto(t,r):return r*cos(t),5.9+r*sin(t)
        def margen(t):return .827/max(abs(cos(t)),abs(sin(t)))
        extr(p,[punto(a,.625),punto(b,.625),punto(b,margen(b)),punto(a,margen(a))],-.127,.04)
    for ri,ro,y,mat in [(.79,1.012,-.19,s),(.705,.799,-.278,p),(.624,.726,-.33,s),(.128,.199,-.301,s)]:
        arco(mat,0,y,5.9,ri,ro,0,2*pi,.346,32)
    for j in range(8):
        t=j*pi/4
        arco(s,.419*cos(t),-.272,5.9+.419*sin(t),.127,.17,0,2*pi,.124,12)
        vara(p,(.155*cos(t),-.212,5.9+.155*sin(t)),(.667*cos(t),-.212,5.9+.667*sin(t)),.033,6)
    for z,b,w,y,mat in [(7.47,.15,8.85,-.172,p),(7.63,.18,8.93,-.201,s),(8.38,.191,8.9,-.15,p)]:
        tabla(mat,0,y,z,w,.37,b)
    for i in range(-12,13):tabla(s,.34*i,-.133,8.024,.162,.22,.435,.048)
    for k in (-1,1):
        extr(s,[(0,10.64),(4.416*k,8.28),(4.416*k,8.495),(0,10.856)],-.338,.028)
    extr(p,[(-4.4,8.46),(4.4,8.46),(0,10.81)],-.064,.018)
    tabla(hierro,0,-.22,9.211,.08,.096,1.05)
    tabla(hierro,0,-.25,9.346,.642,.077,.081)
    exportar('PortadaIglesia')
    # Chapitel y campana: el anclaje es el pie del campanario.
    for z,r,r2,d,mat in [(12.76,3.05,3.05,.182,p),(12.942,3.13,3.13,.124,s),(13.066,3.13,2.971,.21,p),(16.76,2.971,3.171,.189,s),(16.949,3.171,3.171,.196,p),(17.145,3.32,2.317,.39,tej),(17.535,2.317,.161,1.966,tej)]:
        giro(mat,(0,0,0),[(r,z),(r2,z+d)],4,ang=pi/4)
    for j in range(4):
        k=len(V)
        for sig in [-1,1]:
            for i in range(8):
                w=.33+.15*(i%2)
                tabla(s if i%3 else p,sig*(2.14-w/2),-2.117,13.43+i*.435,w,.115,.427,.013)
        for x in [-.71,.71]:
            tabla(s,x,-2.16,14.48,.21,.211,1.736)
            tabla(s,x,-2.174,15.28,.306,.258,.16)
        arco(s,0,-2.264,15.31,.60,.827,0,pi,.252,15)
        # Remate que cierra las esquinas del hueco rectangular.
        for sig in [-1,1]:
            for i in range(8):
                t=i*pi/16;u=(i+1)*pi/16
                extr(p,[(sig*.6*cos(t),15.31+.6*sin(t)),(sig*.6*cos(u),15.31+.6*sin(u)),(sig*.6*cos(u),16.01),(sig*.6*cos(t),16.01)],-2.103,-1.82)
        rot=Matrix.Rotation(j*pi/2,3,'Z')
        V[k:]=[rot@Vector(v) for v in V[k:]]
    tabla(osc,0,0,15.47,4,.28,.236)
    giro(br,(0,0,0),[(.485,14.15),(.521,14.217),(.424,14.3),(.338,14.55),(.294,14.91),(.258,15.053),(.13,15.12),(.1,15.427)],18)
    vara(hierro,(0,0,13.988),(0,0,14.162),.06)
    giro(hierro,(0,0,0),[(.036,13.96),(.091,14.012),(.053,14.093)],8)
    giro(br,(0,0,0),[(.16,19.45),(.16,19.558),(.076,19.65),(.109,19.73),(.059,19.83)],8)
    vara(hierro,(0,0,19.71),(0,0,20.78),.045)
    vara(hierro,(-.367,0,20.417),(.367,0,20.417),.044)
    exportar('Campanas')
iglesia()

def bar():
    # Frente del bar de 7,80 m. El vidrio, las sillas y el acceso son del constructor.
    rojo=material('Lona granate','Plaster007',(.49,.19,.15),1.2)
    for x,w in [(-3.005,1.79),(1.445,4.91)]:
        tabla(ve,x,-.051,.419,w,.118,.864)
        tabla(p,x,-.077,.087,w,.124,.198)
        tabla(s,x,-.088,.865,w,.137,.072)
        n=round(w/.283)
        for i in range(1,n):tabla(osc,x-w/2+w*i/n,-.115,.5,.012,.02,.626)
    for x,w,b in [(-1.56,1.1,0),(1.716,2.2,.9)]:
        for lado in [-1,1]:
            tabla(osc,x+lado*(w/2+.033),-.05,(b+2.2)/2,.114,.19,2.2-b,.016)
            tabla(ve,x+lado*(w/2-.025),.067,(b+2.2)/2,.055,.12,2.2-b)
        tabla(osc,x,-.056,2.24,w+.197,.18,.13)
        tabla(ve,x,.056,1.946,w,.106,.064)
        tabla(ve,x,.072,b+.04,w,.14,.08)
        if b>0:
            for i in [-1,1]:tabla(ve,x+i*.363,.06,1.55,.058,.099,1.3)
            tabla(m,x,-.104,.879,2.43,.271,.075)
        else:
            tabla(ve,x,.031,.22,1.058,.09,.43,.018)
            tabla(br,x+.39,-.066,1.15,.048,.045,.346,.012)
            for z in [1.01,1.28]:vara(br,(x+.39,-.068,z),(x+.39,.244,z),.018)
    # Toldo con caída, faldón festoneado y brazos.
    for i in range(15):
        x=1.716+(i-7)*.235
        mat=rojo if i%2==0 else iv
        extr(mat,[(x-.1175,2.386),(x+.1175,2.386),(x+.1175,2.235),(x+.073,2.191),(x,2.174),(x-.073,2.191),(x-.1175,2.235)],-1.10,-1.074)
        k=len(V);tabla(mat,x,-.55,2.565,.235,1.147,.038)
        V[k:]=[(a,b,2.565+(c-2.565)+.336*(b+.55)) for a,b,c in V[k:]]
    for x in [.12,3.312]:
        vara(hierro,(x,-.015,1.868),(x,-1.06,2.355),.028)
        vara(hierro,(x,-.015,2.731),(x,-1.06,2.355),.026)
    tabla(osc,-1.56,-.075,2.662,1.94,.194,.641,.079)
    tabla(rojo,-1.56,-.179,2.662,1.834,.045,.548,.055)
    for x in [-2.341,-.779]:disco(br,x,-.222,2.657,.043,.05,8)
    for pts in [[(0,0),(0,4),(2,4),(3,3),(2,2),(0,2),(2,2),(3,1),(2,0),(0,0)],[(5,0),(6.5,4),(8,0)],[(5.5,1.34),(7.5,1.34)],[(10,0),(10,4),(12,4),(13,3),(12,2),(10,2)],[(11,2),(13,0)]]:
        ps=[(-1.56+(a-6.5)*.084,-.222,2.662+(b-2)*.091) for a,b in pts]
        for a,b in zip(ps,ps[1:]):vara(iv,a,b,.026,6)
    tabla(m,0,-.106,3.128,7.84,.246,.151)
    for x in [-3.71,3.71]:
        vara(hierro,(x,-.137,.034),(x,-.137,3.233),.056)
        for z in [.45,2.76]:giro(hierro,(x,-.137,z),[(.082,0),(.082,.055)],8)
    exportar('FrenteBar')
bar()
