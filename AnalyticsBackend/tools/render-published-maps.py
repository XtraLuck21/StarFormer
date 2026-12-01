"""Render the published build's initial SpriteRenderer geometry, without guessing a source checkout.

No gameplay/Sheet changes. Output coordinates are the actual serialized Unity world coordinates.
Sprite artwork, hierarchy, activation, rotation, tint and drawing order come from the released asset.
Like the existing Unity map exporter, screen canvases, text and dynamic effects are omitted.
"""
from pathlib import Path
from functools import lru_cache
import argparse, json, math, hashlib
import UnityPy
from PIL import Image, ImageChops

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--build',required=True)
parser.add_argument('--publishing-commit',required=True)
parser.add_argument('--bundle',type=Path,required=True)
parser.add_argument('--scene-list',type=Path,required=True)
parser.add_argument('--output',type=Path,required=True)
args=parser.parse_args()
root=args.output.resolve();root.mkdir(parents=True,exist_ok=True)
env=UnityPy.load(str(args.bundle))
scenes=json.loads(args.scene_list.read_text())['scenes']
files={obj.assets_file.name:obj.assets_file for obj in env.objects}
maps=[];evidence=[]

def multiply(a,b):
    return [[sum(a[i][k]*b[k][j] for k in range(len(b))) for j in range(len(b[0]))] for i in range(len(a))]
def identity():return [[1,0,0],[0,1,0],[0,0,1]]
def determinant(m):return m[0][0]*m[1][1]-m[0][1]*m[1][0]
def inverse(m):
    d=determinant(m);a,b,c=m[0];e,f,g=m[1]
    return [[f/d,-b/d,(b*g-f*c)/d],[-e/d,a/d,(e*c-a*g)/d],[0,0,1]]

for index,path in enumerate(scenes):
    if index==0:continue
    level=Path(path).stem
    asset=files['level'+str(index)]
    objects=asset.objects
    trees={}
    def tree(obj):
        if obj.path_id not in trees:trees[obj.path_id]=obj.read_typetree()
        return trees[obj.path_id]
    transforms={};go_transforms={};canvas_go=set()
    for obj in objects.values():
        if obj.type.name in ['Transform','RectTransform']:
            t=tree(obj);transforms[obj.path_id]=t;go_transforms[t['m_GameObject']['m_PathID']]=obj.path_id
        elif obj.type.name=='Canvas':canvas_go.add(tree(obj)['m_GameObject']['m_PathID'])

    @lru_cache(None)
    def transform(ident):
        t=transforms.get(ident)
        if t is None:return identity(),True,0.
        go=tree(objects[t['m_GameObject']['m_PathID']])
        q=t['m_LocalRotation'];angle=2*math.atan2(q['z'],q['w']);c=math.cos(angle);s=math.sin(angle)
        p=t['m_LocalPosition'];scale=t['m_LocalScale']
        local=[[c*scale['x'],-s*scale['y'],p['x']],[s*scale['x'],c*scale['y'],p['y']],[0,0,1]]
        parent=t['m_Father']['m_PathID'];world,active,z=transform(parent)
        return multiply(world,local),active and go['m_IsActive'] and t['m_GameObject']['m_PathID'] not in canvas_go,z+p['z']

    sprite_cache={}
    def sprite_data(obj):
        key=(obj.assets_file.name,obj.path_id)
        if key not in sprite_cache:
            sprite=obj.read();d=obj.read_typetree();image=sprite.image.convert('RGBA')
            # UnityPy returns the texture rectangle. Place a trimmed image back in
            # the original sprite rectangle before applying its pivot.
            w,h=round(d['m_Rect']['width']),round(d['m_Rect']['height'])
            if image.size!=(w,h):
                offset=d.get('m_RD',{}).get('textureRectOffset',{'x':0,'y':0})
                restored=Image.new('RGBA',(w,h));restored.paste(image,(round(offset['x']),h-image.height-round(offset['y'])))
                image=restored
            sprite_cache[key]=(image,d)
        return sprite_cache[key]

    items=[];background=(179,179,179,255)
    for obj in objects.values():
        if obj.type.name=='Camera':
            d=tree(obj)
            if d.get('orthographic'):
                color=d.get('m_BackGroundColor',{})
                if color:background=tuple(round(max(0,min(1,color[k]))*255) for k in ['r','g','b'])+(255,)
        if obj.type.name!='SpriteRenderer':continue
        d=tree(obj);goid=d['m_GameObject']['m_PathID'];world,active,z=transform(go_transforms.get(goid,0))
        if not active or not d['m_Enabled'] or d['m_Sprite']['m_PathID']==0:continue
        # Use the actual referenced ObjectReader (including cross-file sprite atlases).
        sprite_obj=obj.read().m_Sprite.deref()
        image,sd=sprite_data(sprite_obj)
        w,h=image.size;ppu=sd['m_PixelsToUnits'];pivot=sd['m_Pivot']
        sx=1/ppu;sy=1/ppu
        if d.get('m_DrawMode',0):sx=d['m_Size']['x']/w;sy=d['m_Size']['y']/h
        fx=-1 if d.get('m_FlipX') else 1;fy=-1 if d.get('m_FlipY') else 1
        local=[[sx*fx,0,-w*pivot['x']*sx*fx],[0,-sy*fy,h*(1-pivot['y'])*sy*fy],[0,0,1]]
        matrix=multiply(world,local)
        corners=multiply(matrix,[[0,w,0,w],[0,0,h,h],[1,1,1,1]])
        if not all(math.isfinite(v) for values in corners for v in values) or abs(determinant(matrix))<1e-12:continue
        items.append({'matrix':matrix,'corners':corners,'image':image,'tint':d['m_Color'],
            'sort':(d.get('m_SortingLayer',0),d['m_SortingOrder'],-z,obj.path_id)})
    if not items:raise ValueError('No initial scene sprites: '+level)
    minx=min(min(x['corners'][0]) for x in items)-1;maxx=max(max(x['corners'][0]) for x in items)+1
    miny=min(min(x['corners'][1]) for x in items)-1;maxy=max(max(x['corners'][1]) for x in items)+1
    ppu=min(48,4096/max(maxx-minx,maxy-miny));width=max(256,min(4096,math.ceil((maxx-minx)*ppu)));height=max(256,min(4096,math.ceil((maxy-miny)*ppu)))
    worldheight=max(maxy-miny,(maxx-minx)*height/width);worldwidth=worldheight*width/height
    cx=(minx+maxx)/2;cy=(miny+maxy)/2;minx=cx-worldwidth/2;maxx=cx+worldwidth/2;miny=cy-worldheight/2;maxy=cy+worldheight/2
    view=[[width/worldwidth,0,-minx*width/worldwidth],[0,-height/worldheight,maxy*height/worldheight],[0,0,1]]
    canvas=Image.new('RGBA',(width,height),background)
    for item in sorted(items,key=lambda item:item['sort']):
        matrix=multiply(view,item['matrix']);corners=multiply(view,item['corners']);left=max(0,math.floor(min(corners[0])));right=min(width,math.ceil(max(corners[0])));top=max(0,math.floor(min(corners[1])));bottom=min(height,math.ceil(max(corners[1])))
        if right<=left or bottom<=top:continue
        image=item['image'];color=item['tint'];mult=tuple(round(max(0,min(1,color[k]))*255) for k in ['r','g','b','a'])
        if mult!=(255,255,255,255):image=ImageChops.multiply(image,Image.new('RGBA',image.size,mult))
        inv=multiply(inverse(matrix),[[1,0,left],[0,1,top],[0,0,1]])
        tile=image.transform((right-left,bottom-top),Image.Transform.AFFINE,tuple(inv[0]+inv[1]),resample=Image.Resampling.BICUBIC)
        canvas.alpha_composite(tile,(left,top))
    out=root/'Maps'/level;out.mkdir(parents=True,exist_ok=True)
    preview=out/'published-initial-layout.png';rgb=canvas.convert('RGB');rgb.save(preview,optimize=True)
    webp=preview.with_suffix('.webp');rgb.save(webp,format='WEBP',lossless=True,method=6)
    if Image.open(webp).convert('RGB').tobytes()!=rgb.tobytes():raise ValueError('Lossless image check failed: '+level)
    digest=hashlib.sha256(preview.read_bytes()).hexdigest();webp_digest=hashlib.sha256(webp.read_bytes()).hexdigest()
    version='map-'+args.build.lower().replace('.','-')+'-'+level.replace('Level03-','l3-').lower()+'-'+webp_digest[:12]
    maps.append({'level_name':level,'map_version':version,'image_file':str(webp.relative_to(root)),'image_format':'webp',
        'width':width,'height':height,'min_x':minx,'max_x':maxx,'min_y':miny,'max_y':maxy,
        'layout_source':'published-serialized-scene','publishing_commit':args.publishing_commit})
    evidence.append({'level':level,'sprite_renderers':len(items),'width':width,'height':height,'png_sha256':digest,'webp_sha256':webp_digest})
    print(level,len(items),width,height,flush=True)
(root/'published-render-manifest.json').write_text(json.dumps({'maps':maps},indent=2))
(root/'published-render-evidence.json').write_text(json.dumps(evidence,indent=2))
