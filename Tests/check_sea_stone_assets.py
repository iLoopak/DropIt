"""Offline cross-check of shipped URP assets and the normal K-mode wiring (no Unity required)."""
from pathlib import Path
import struct,re,hashlib
R=Path(__file__).resolve().parents[1]
src=R/'Game/Assets/DropIt/Runtime'
assets=R/'Game/Assets/DropIt/Resources/DropIt/PetrifiedCut'
names='slate marl chlorite sandstone calcite coquina'.split()
guid=lambda p:re.search(r'(?m)^guid: ([0-9a-f]{32})$',p.read_text()).group(1)
ids=set();pathkeys=set();raw=0;maps=set();spec=[]
for p in assets.iterdir():
    if p.suffix=='.meta':continue
    assert p.stem not in pathkeys,p  # No ambiguous Unity resource lookups across file types.
    pathkeys.add(p.stem);g=guid(Path(str(p)+'.meta'));assert g not in ids;ids.add(g)
for rock in names:
    mat=(assets/(rock+'-surface.mat')).read_text();assert '933532a4fcc9baf4fa0491de14d08ed7' in mat
    assert 'm_ValidKeywords:\n  - _NORMALMAP' in mat
    assert 'r: 1, g: 1, b: 1, a: 1' in mat and '- _Metallic: 0' in mat
    spec.append(float(re.search(r'- _Smoothness: (.+)',mat).group(1)))
    for prop,suffix,normal in [('_BaseMap','',False),('_BumpMap','-n',True)]:
        path=assets/(rock+suffix+'.png');data=path.read_bytes();raw+=len(data);maps.add(hashlib.sha256(data).digest())
        meta=Path(str(path)+'.meta');info=meta.read_text()
        assert ('- '+prop+':\n        m_Texture: {fileID: 2800000, guid: '+guid(meta)+', type: 3}') in mat
        assert data[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack('>II',data[16:24])==(256,256)
        assert 'enableMipMap: 1' in info and 'wrapU: 0' in info and 'wrapV: 0' in info
        assert ('textureType: '+str(int(normal))) in info and ('sRGBTexture: '+str(int(not normal))) in info
assert len(maps)==12 and len(ids)==18 and max(spec)-min(spec)>.45
def code(file):return (src/file).read_text()
assert 'KeyCode.K)){SelectPlayerMode(DropItModeMenu.Mode.Campaign)' in code('DropGamePlayerMode.cs')
assert 'NaturalGeology=>NaturalCampaign' in code('DropGame.cs')
assert 'frames[0].Bay.PrepareSea(petrifiedSea)' in code('StreamedCutaway.cs')
assert 'hideSlab:target,sea:petrifiedSea?.Covers(row.Storey)==true?petrifiedSea:null' in code('StreamedCutaway.cs')
assert 'tiles[i].Surface(sea,storey,i,layout.Material)' in code('Miniature.cs')
assert 'Resources.Load<Material>("DropIt/PetrifiedCut/"+Names[i]+"-surface")' in code('SeaStoneSkin.cs')
assert 'SetPropertyBlock' in code('Miniature.cs') and 'new Collider' not in code('SeaStoneSkin.cs')
print(f"PASS: ordinary K wiring; 6 unique lit materials + 12 colour/normal maps, {raw:,} bytes in source. Distinct resource keys and retained normal shader variant. No Unity Player ran.")
