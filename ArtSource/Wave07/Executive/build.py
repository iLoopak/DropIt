from pathlib import Path
src=Path(__file__).resolve().parent
exec(compile((src/'meshkit.py').read_text(),str(src/'meshkit.py'),'exec'))
extra={
    'ExecLoungeHide':('#315951',.24,0), 'ExecLoungeStitch':('#60917A',.28,0),
    'ExecLoungeCushion':('#C08C67',.27,0), 'ExecLoungeSky':('#A5BABD',.16,0),
    'ExecLoungeCloud':('#C5C6B3',.18,0), 'ExecLoungeAmber':('#A8724E',.33,.07),
    'ExecLoungeBooks':('#B18E75',.20,0),
    'HotelPeach':('#D3AC8D',.22,0), 'HotelPlaster':('#BF947D',.20,0),
    'HotelCream':('#E9CEAD',.29,0), 'HotelBedWhite':('#F4E6D0',.26,0),
    'HotelLinen':('#D9C6AE',.22,0), 'HotelSand':('#AD8F78',.18,0),
    'HotelRust':('#A05548',.28,0), 'HotelGarnet':('#713C3C',.25,0),
    'HotelRose':('#C67A64',.29,0), 'HotelWood':('#694338',.26,0),
    'HotelGold':('#C9935A',.44,.37), 'HotelGlint':('#E1B87E',.44,.35),
    'HotelCarry':('#375C67',.35,.02), 'HotelDark':('#313A39',.20,.04),
    'HotelSky':('#90A6BB',.18,0), 'HotelHills':('#65849B',.24,0),

}
for k,(h,s,m) in extra.items():
    ma=bpy.data.materials.new(k);ma.use_nodes=True;ma.diffuse_color=linear(h)
    bs=ma.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=linear(h)
    bs.inputs['Metallic'].default_value=m;bs.inputs['Roughness'].default_value=1-s
    ma.metallic=m;ma.roughness=1-s;mats[k]=ma
(OUT/'palette.json').write_text(json.dumps({'materials':[
    dict(name=k,hex=h,smoothness=s,metallic=m) for k,(h,s,m) in extra.items()]},indent=2)+'\n')
exec(compile((SRC/'suite.py').read_text(),'suite.py','exec'))
assets={}
if 'Executive' in args or 'all' in args:
    assets['ExecutiveKit']=group_export('ExecutiveKit',[architecture(),visitor(),screen_plant(),credenza(),lounge(),side_table()])
if 'Hotel' in args or 'all' in args:
    exec(compile((SRC/'hotel.py').read_text(),'hotel.py','exec'))
    assets['HotelRoom']=group_export('HotelRoom',[hotel_walls(),hotel_bed(),hotel_tv(),luggage(),hotel_lamp()])

path=SRC/'preview.py'
if path.exists() and 'preview' in args:exec(compile(path.read_text(),'preview.py','exec'))
name='UpperFloorKits' if len(assets)==2 else next(iter(assets),'UpperFloorKits')
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/(name+'.blend')),compress=True)
