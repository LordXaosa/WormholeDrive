"""The wormhole drive block's definitions, complete (not partial), for the content project. Run by make_content.py."""
import sys,os,json,re,uuid
H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H)
import flat,parts
OUT=sys.argv[1]; ICON=sys.argv[2]; os.makedirs(OUT,exist_ok=True)
NS=uuid.UUID('6c0f3d52-7d0e-4d0f-9a51-5e2f1c9b7a10')
G=lambda n:str(uuid.uuid5(NS,n))
VRM="C:/Program Files (x86)/Steam/steamapps/common/SpaceEngineers2/GameData/Vanilla/Content/Blocks/JumpDrive/750/Model/Base/Fractured/JumpDrive_750_Fractured.vrm"
BODY='{G}cd86f328-603a-4a6f-b825-661a74d232ce'; FRACT='{G}4bd22091-cf7c-44c6-8a1d-1b7c3c6f8339'; DEFORM='{G}6ca37fdd-dbd3-4043-9c93-79ba16350cdb'
ROT={'RotorMain':'9dee210b-81b9-4728-bfe4-0aa6196f817f','Rotor1':'a019e942-5b99-450b-9cde-c20fd1f4197b','Rotor2':'f0ccd56e-8689-449e-9e4d-8f4f2779829d','Rotor3':'304c6dec-f67e-4a3d-a3d8-4d09d5febe93'}
index=[]
def unq(d): return {json.loads(k):v for k,v in d.items()}
def write(name,typ,val):
    val={'Guid':G(name),**{k:v for k,v in val.items() if k!='Guid'}}
    bundles={'System.Runtime':'1.0.0.0','VRage':'4.1.1.97'}
    s=json.dumps(val)
    if 'Game2:' in s or typ.startswith('Game2:'): bundles['Game2']='4.1.1.97'
    if 'WormholeDrive:' in s or typ.startswith('WormholeDrive:'): bundles['WormholeDrive']='1.0.0.0'
    path=os.path.join(OUT,name+'.def')
    json.dump({'$Bundles':dict(sorted(bundles.items())),'$Type':typ,'$Value':val},open(path,'w',newline='\n'),indent=2)
    json.dump({'$Bundles':{'System.Runtime':'1.0.0.0','VRage':'4.1.1.97'},'$Type':'VRage:Keen.VRage.ContentPipeline.Metafiles.MetaData','$Value':{'AssetID':G(name),'InternalItems':[]}},open(path+'.meta','w',newline='\n'),indent=2)
    index.append((G(name),'Blocks/WormholeDrive/'+name+'.def',typ))
def base(g): 
    v,_=flat.flat(g,[]); return flat.clean(v)
CB='Game2:Keen.Game2.Simulation.WorldObjects.CubeBlocks.'
# --- dummies types + sub parts
for r in ROT: write('WormholeDrive_'+r+'_DummyType','VRage:Keen.VRage.Core.Model.DummyTypeDefinitionObjectBuilder',{})
names=[x for x in dict.fromkeys(parts.parts(VRM)) if re.fullmatch(r'Fracture_\d\d(_[A-Za-z]+)?-[A-Za-z0-9_]+',x) and x.count('Fracture_')==1]
rotorParts=[n for n in names if int(n[9:11])>=9]
write('WormholeDrive_ConditionalSubParts','Game2:Keen.Game2.Client.WorldObjects.CubeBlocks.Effects.ConditionalSubPartsDefinitionObjectBuilder',
 {'SubParts':{G('WormholeDrive_'+r+'_DummyType'):p for r,p in ROT.items()},
  'MeshPartsToHideWhenActive':[{'Key':G('hide'+n),'Value':n} for n in rotorParts]})
# --- model
def dummy(name,typ,pos,scale=(1,1,1),euler=(0,0,0),q=(0,0,0,1),fr=None):
    v=lambda t,k='XYZW':dict(zip(k,t))
    return {'Key':G('dummy'+name),'Value':{'Name':name,'Transform':{'Transform':{'Position':v(pos),'Orientation':v(q)},'EulerHint':v(euler)},'Scale':v(scale),'Type':typ,
      'SupportingFracture':({'Id':fr} if fr else None),'HighlightSection':{'Id':name}}}
TERMINAL='b15d441f-88d0-4722-a377-7adfd75579e7'
dummies=[dummy(r,G('WormholeDrive_'+r+'_DummyType'),(0.125,0.125,0.125)) for r in ROT]+[
 dummy('Particles','e9f28118-a0cf-4c6c-b6ad-2e0719e6cf5a',(0.125,0.125,0.125)),
 dummy('ConstructionParticles','82c73d56-c77f-4ba7-a0a5-7f1438dd576b',(0.125,0.125,0.125)),
 dummy('ExplosionCentre','71e91ef6-11a4-4ba2-b034-9c8f77bee482',(0.125,0.125,0.125)),
 # TODO in game / editor: exact spot of the terminal panel on the body (Terminal_LOD0 object of the fbx)
 dummy('Terminal_01',TERMINAL,(0.125,0.125,-3.6),(0.6,0.6,0.2))]
SKIN=('PaintedMetalColorable','PaintedMetalDarker','BrushedMetal','Chrome','MetalDull')
def change(n,stage,show=None,mat=None,dmg=False): return {'Key':G(f'{stage}{n}{show}{mat}'),'Value':{'MeshPart':n,'ShowPart':show,'SetMaterial':mat,'ResetToSkinMaterial':False,'ApplyOnlyWhenDamaged':dmg}}
def suffix(n): m=re.match(r'Fracture_\d\d(_[A-Za-z]+)?-(.*)',n); return m.group(1) or '',m.group(2).replace('_Subpart','')
shell=[n for n in names if suffix(n)[0]=='' and suffix(n)[1] in SKIN]
metal={0.1:'d5d7f641-9756-4776-abb5-ffd52f2f80a8',0.2:'9f97552e-a56c-4f5a-8c6c-3be96ab453f5',0.3:'857c023a-0cbb-43e0-9af4-5ce18d9ab587',0.5333:'f49fee87-8abf-4faf-89d1-d49b9ef46a0b',0.7667:'851d4d6e-9ec8-467f-87a5-06ef06e97336'}
flatm=json.load(open('C:/Program Files (x86)/Steam/steamapps/common/SpaceEngineers2/GameData/Vanilla/Content/Blocks/Reactor/Reactor/750/Reactor750_BlockModelDefinition.def',encoding='utf-8-sig'))['$Value']
st0=flatm['BuildProgressModels'][0]['Value']['PartChanges']['_data']
m0=next(d['Value']['SetMaterial'] for d in st0 if (d['Value']['SetMaterial'] or '').startswith('2a8225c1')); sup0=next(d['Value']['SetMaterial'] for d in st0 if (d['Value']['SetMaterial'] or '').startswith('4050183d'))
st3=flatm['BuildProgressModels'][3]['Value']['PartChanges']['_data']; sup3=next(d['Value']['SetMaterial'] for d in st3 if (d['Value']['SetMaterial'] or '').startswith('0c3be477'))
sup=[n for n in names if suffix(n)[0]=='_Support']
stages=[(0,FRACT,[change(n,0,False) for n in names if suffix(n)[0]=='_Hide']+[change(n,0,None,m0) for n in shell]+[change(n,0,None,sup0) for n in sup])]
for r,m in metal.items(): stages.append((r,None,[change(n,r,None,m) for n in shell]+([change(n,r,None,sup3) for n in sup] if r==0.3 else [])))
stages.append((1,BODY,[]))
write('WormholeDrive_BlockModel','Game2:Keen.Game2.Simulation.WorldObjects.CubeBlocks.Models.BlockModelComponentDefinitionObjectBuilder',
 {'Model':BODY,'Dummies':dummies,'FractureModel':FRACT,'DamagedModel':DEFORM,
  'BuildProgressModels':[{'Key':G('stage%s'%r),'Value':{'BuildRatioLowerBound':r,'Model':m,'PartChanges':{'_data':c}}} for r,m,c in stages],
  'DamagedReplacementModels':[],'FractureReplacementModels':[]})
write('WormholeDrive_Breakable',CB+'BreakableBlockDefinitionObjectBuilder',{'CriticalFractures':[{'Id':'Fracture_14'},{'Id':'Fracture_15'}]})
# --- build menu + recipe + block definition
# A tile in the G menu is a block group, and its search reads the group's own name only: the drive needs a group of its own.
SUBCATEGORY=sys.argv[3]
CATEGORIES='Game2:Keen.Game2.Simulation.StreamedUI.Categories.'
write('WormholeDrive_BlockGroup',CATEGORIES+'BlockGroupDefinitionObjectBuilder',{'Name':'WormholeDrive','Order':0,'Subcategories':[{'Key':G('sub'),'Value':SUBCATEGORY}],'BlockKinds':[]})
write('WormholeDrive_BlockKind',CATEGORIES+'BlockKindDefinitionObjectBuilder',{'Name':'WormholeDrive','Description':'WormholeDriveDescription','OrderingPriority':0,'BlockGroups':[{'Key':G('grp'),'Value':G('WormholeDrive_BlockGroup')}]})
COSTS=json.load(open(os.path.join(H,'recipes.json'),encoding='utf-8'))
def recipe(name,cost):
    c=COSTS[cost]; line=lambda part:[{'Key':G(name+part+n),'Value':{'Item':COSTS['items'][n],'Amount':a}} for n,a in c[part].items()]
    write(name,CB+'CubeBlockRecipeDefinitionObjectBuilder',{'CriticalItems':line('critical'),'OptionalItems':line('optional'),'BuildTimePerItem':round(c['seconds']*1e6)})
recipe('WormholeDrive_Recipe','Large')
b=base('b3c2c4c7-3ebe-44b7-9ebf-a9906897621f')
b.update({'UIData':{'Name':'WormholeDrive','Icon':'{G}'+ICON},'Recipe':G('WormholeDrive_Recipe'),'BlockKind':G('WormholeDrive_BlockKind'),'PCU':100,
 'ConsumedResource':{'Type':'bcded093-f5c0-4997-af3a-a6fbd853ad66','Amount':50},'ConsumptionPriority':{'Priority':4},'MountPointsGroupsPerDirection':{}})
write('WormholeDrive_Block',CB+'PowerableBlockDefinitionObjectBuilder',b)
# --- compositions and prefabs
SLOT_BLOCK,SLOT_MODEL,SLOT_BREAK='4f2bc5f9-6a6d-4347-a1eb-5937cbce6727','d358358e-30b3-484a-b8b8-2e5568c7298b','bc5652a0-1296-4040-adc3-a2b9c35d5afc'
PERM,OURS,ANIM,SUB=G('slotPermissions'),G('slotDrive'),G('slotAnim'),G('slotSubparts')
def comp(name,baseg,extra):
    v=base(baseg); slots=unq(v['TagSlots'])
    for e in v['Components']:
        d={SLOT_BLOCK:'WormholeDrive_Block',SLOT_MODEL:'WormholeDrive_BlockModel',SLOT_BREAK:'WormholeDrive_Breakable'}.get(e['Key'])
        if d: e['Value']['Definition']=G(d)
    for k,t,d,tag in extra: v['Components'].append({'Key':k,'Value':{'Definition':d,'Type':t}}); slots[tag]=k
    v['TagSlots']=[{'$Key':k,'$Value':x} for k,x in slots.items()]; write(name,'VRage:Keen.VRage.DCS.Definitions.EntityCompositeDefinitionObjectBuilder',v)
anim=(ANIM,'Game2:Keen.Game2.Simulation.GameSystems.RigidAnimations.FunctionalBlockAnimationControllerComponent',None,'FunctionalBlockAnimationControllerComponent')
comp('WormholeDrive_ServerComposition','d6b1a072-ef93-47fe-836d-165b00dac2dc',[(PERM,CB+'BlockPermissionsComponent',None,'BlockPermissionsComponent'),anim])
comp('WormholeDrive_ClientComposition','5931874e-15e7-4b21-aee9-68a125b76778',[(SUB,'Game2:Keen.Game2.Client.WorldObjects.CubeBlocks.Effects.ConditionalSubPartsComponent',G('WormholeDrive_ConditionalSubParts'),'ConditionalSubPartsComponent'),anim])
ob=(OURS,{'$Type':'WormholeDrive:WormholeDrive.Game.Drive.WormholeDriveObjectBuilder','JumpKm':500,'GateMetres':25,'GateId':'','PartnerId':'','GateOpen':False,'StoredKj':0,'CooldownLeft':0})
STALE={'PreviewOnly','DecalOverrideDefinition'}  # members old template files still carry; removed in 4.1.1
def strip(v):
    if isinstance(v,dict): return {k:strip(x) for k,x in v.items() if k not in STALE}
    return [strip(x) for x in v] if isinstance(v,list) else v
def prefab(name,baseg,composition,extra):
    v=strip(base(baseg)); v['_entity']['Definition']=G(composition)
    for k,o in extra: v['_entity']['ObjectBuilders'].append({'Key':k,'Value':o})
    write(name,'VRage:Keen.VRage.Core.Game.Definitions.PrefabDefinitionObjectBuilder',v)
prefab('WormholeDrive_Server','1fa87190-7256-4125-9fda-29ce92b98f86','WormholeDrive_ServerComposition',[(PERM,{'$Type':CB+'BlockPermissionsObjectBuilder','AccessType':None,'AccessGroup':None}),(ANIM,None)])
prefab('WormholeDrive_Client','57ffe0a6-678c-4090-afc8-b344b970f474','WormholeDrive_ClientComposition',[(SUB,None),(ANIM,None)])
write('WormholeDrive','VRage:Keen.VRage.Multiplayer.Data.PrefabBindingDefinitionObjectBuilder',{'ServerComposite':G('WormholeDrive_ServerComposition'),'ClientPrefab':G('WormholeDrive_Client'),'ReplicatedData':None})
# --- the small and the station drive: two blocks of the game's own, whole, with what they do taken out and the drive put in
STATION='WormholeStation'
write(STATION+'_BlockGroup',CATEGORIES+'BlockGroupDefinitionObjectBuilder',{'Name':STATION,'Order':0,'Subcategories':[{'Key':G('sub'+STATION),'Value':SUBCATEGORY}],'BlockKinds':[]})
write(STATION+'_BlockKind',CATEGORIES+'BlockKindDefinitionObjectBuilder',{'Name':STATION,'Description':STATION+'Description','OrderingPriority':0,'BlockGroups':[{'Key':G('grp'+STATION),'Value':G(STATION+'_BlockGroup')}]})
OUT_OF_IT=('.GyroscopeComponent','.GravityGeneratorComponent','.LcdMultiPanelComponent','.LcdPanelSurfaceRenderComponent')
def variant(name,cost,kind,donor):
    block,server,client,serverPrefab,clientPrefab=donor
    recipe(name+'_Recipe',cost)
    d=strip(base(block)); d.update({'UIData':{'Name':name,'Icon':d['UIData']['Icon']},'Recipe':G(name+'_Recipe'),'BlockKind':G(kind),'PCU':100,
      'ConsumedResource':{**d['ConsumedResource'],'Amount':50},'ConsumptionPriority':{'Priority':4}})
    d.pop('PlacerDefinition',None); write(name+'_Block',CB+'PowerableBlockDefinitionObjectBuilder',d)
    for end,c,p in (('Server',server,serverPrefab),('Client',client,clientPrefab)):
        v=strip(base(c)); gone={e['Key'] for e in v['Components'] if e['Value']['Type'].endswith(OUT_OF_IT)}
        v['Components']=[e for e in v['Components'] if e['Key'] not in gone]
        for e in v['Components']:
            if e['Key']==SLOT_BLOCK: e['Value']['Definition']=G(name+'_Block')
        v['TagSlots']=[{'$Key':k,'$Value':x} for k,x in unq(v['TagSlots']).items() if x not in gone]
        write(f'{name}_{end}Composition','VRage:Keen.VRage.DCS.Definitions.EntityCompositeDefinitionObjectBuilder',v)
        o=strip(base(p)); o['_entity']['Definition']=G(f'{name}_{end}Composition')
        o['_entity']['ObjectBuilders']=[e for e in o['_entity']['ObjectBuilders'] if e['Key'] not in gone]
        write(f'{name}_{end}','VRage:Keen.VRage.Core.Game.Definitions.PrefabDefinitionObjectBuilder',o)
    write(name,'VRage:Keen.VRage.Multiplayer.Data.PrefabBindingDefinitionObjectBuilder',{'ServerComposite':G(name+'_ServerComposition'),'ClientPrefab':G(name+'_Client'),'ReplicatedData':None})
variant('WormholeDriveSmall','Small','WormholeDrive_BlockKind',('eb548712-a5ee-4816-88fc-363be4ca2a27','467d7f80-fa63-4dfe-8c20-eabd29d0778d','4fe29788-1c11-4cf5-922e-ced377b7482d','4465b025-4193-407f-9a2e-b04f0e51271c','44b6257b-7d9f-41e4-bbfc-0257a52719ca'))
variant('WormholeDriveStation','Station',STATION+'_BlockKind',('7e25572d-dd59-41a4-be37-39c0ff481a14','6ed8c36c-a9db-49f7-b8db-682d0b702a47','5b4610ba-e79b-45f5-bd17-f3c01ab0e76c','ab50f673-55e2-4888-afc5-84e8e8a63e22','e85957ec-ab65-47f7-8be1-990f972173f2'))
print('blocks:',{n:G(n+'_Block') for n in ('WormholeDrive','WormholeDriveSmall','WormholeDriveStation')})
print('drive slot',OURS); print(len(names),'mesh parts',len(shell),'shell',len(sup),'support',len(rotorParts),'rotor;',len(index),'files')
