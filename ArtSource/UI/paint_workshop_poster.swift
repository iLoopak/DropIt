// Original DropIt service-poster illustration. No downloaded raster/brushes.
// From the repo root: swift ArtSource/UI/paint_workshop_poster.swift "$PWD"
import CoreGraphics
import CoreText
import Foundation
import ImageIO
import UniformTypeIdentifiers

let root=URL(fileURLWithPath:CommandLine.arguments[1],isDirectory:true)
let assets=root.appendingPathComponent("Game/Assets/DropIt/Resources/DropIt/")
let wit=root.appendingPathComponent("Proof/")
let renderW=1200.0, renderH=800.0
typealias XY=(Double,Double)
func p(_ v: XY)->CGPoint{CGPoint(x:v.0,y:v.1)}
func hex(_ n: Int, _ a: Double=1)->CGColor {
    CGColor(srgbRed:Double((n>>16)&255)/255,green:Double((n>>8)&255)/255,blue:Double(n&255)/255,alpha:a)
}
let cobalt=0x1128C0, dark=0x120E39, linen=0xFFEBCC, bright=0xFFF4DC
let orange=0xFF9C54, rust=0xA44227, shade=0x465DE8, faded=0xD6DAF5
var rng: UInt64=6210471
func rand()->Double {
    rng ^= rng << 13; rng ^= rng >> 7; rng ^= rng << 17
    return Double(rng&0xFFFFFF)/16777216.0
}
func canvas(_ scale: Double)->CGContext {
    let c=CGContext(data:nil,width:Int(renderW*scale),height:Int(renderH*scale),bitsPerComponent:8,bytesPerRow:0,
        space:CGColorSpace(name:CGColorSpace.sRGB)!,bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue)!
    c.translateBy(x:0,y:renderH*scale)
    c.scaleBy(x:scale,y:-scale)
    return c
}
func png(_ g: CGContext, _ dest: URL) {
    let dst=CGImageDestinationCreateWithURL(dest as CFURL,UTType.png.identifier as CFString,1,nil)!
    CGImageDestinationAddImage(dst,g.makeImage()!,nil)
    precondition(CGImageDestinationFinalize(dst))
}
func path(_ pts: [XY])->CGPath {
    let m=CGMutablePath();m.move(to:p(pts[0]))
    for q in pts.dropFirst(){m.addLine(to:p(q))}
    m.closeSubpath();return m
}
func fill(_ c: CGContext,_ v: [XY],_ color: Int,_ a: Double=1) {
    c.setFillColor(hex(color,a));c.addPath(path(v));c.fillPath()
}
func rect(_ c: CGContext,_ x:Double,_ y:Double,_ w:Double,_ h:Double,_ color:Int,_ a:Double=1) {
    c.setFillColor(hex(color,a));c.fill(CGRect(x:x,y:y,width:w,height:h))
}
func line(_ c: CGContext,_ v:[XY],_ color:Int,_ width:Double,_ a:Double=1) {
    c.setStrokeColor(hex(color,a));c.setLineWidth(width);c.setLineCap(.round);c.setLineJoin(.round)
    c.beginPath();c.move(to:p(v[0]));for q in v.dropFirst(){c.addLine(to:p(q))};c.strokePath()
}
func curve(_ c: CGContext, _ v:[XY],_ color:Int,_ width:Double,_ a:Double=1,_ dashed:Bool=false) {
    c.setStrokeColor(hex(color,a));c.setLineWidth(width);c.setLineCap(.round)
    c.setLineDash(phase:0,lengths:dashed ? [8,8] : [])
    c.beginPath();c.move(to:p(v[0]));c.addCurve(to:p(v[3]),control1:p(v[1]),control2:p(v[2]))
    c.strokePath();c.setLineDash(phase:0,lengths:[])
}
func circle(_ c:CGContext, _ x:Double,_ y:Double,_ r:Double,_ color:Int,_ width:Double=0,_ a:Double=1) {
    let b=CGRect(x:x-r,y:y-r,width:r*2,height:r*2)
    if width>0{c.setLineWidth(width);c.setStrokeColor(hex(color,a));c.strokeEllipse(in:b)}
    else {c.setFillColor(hex(color,a));c.fillEllipse(in:b)}
}
func ragged(_ corners:[XY])->[XY] {
    var result:[XY]=[]
    for i in corners.indices {
        let a=corners[i], b=corners[(i+1)%corners.count]
        let n=max(1,Int(hypot(a.0-b.0,a.1-b.1)/16))
        let dx=b.0-a.0,dy=b.1-a.1, d=hypot(dx,dy)
        for k in 0..<n {
            let t=Double(k)/Double(n), f=k==0 ? 0 : (rand()-0.45)*9
            result.append((a.0+t*dx+dy/d*f,a.1+t*dy-dx/d*f))
        }
    }
    return result
}
let icons:[XY]=[(88,300),(904,235),(907,374),(858,529)]
func pictogram(_ c:CGContext,_ idx:Int,_ color:Int) {
    let at=icons[idx]
    func stroke(_ v:[XY],_ w:Double=3.4){line(c,v.map{($0.0+at.0,$0.1+at.1)},color,w)}
    func quadratic(_ v:[XY]){curve(c,v.map{($0.0+at.0,$0.1+at.1)},color,3.0)}
    switch idx {
    case 0:
        // Two bearing slabs with the aim direction through their middle gap.
        stroke([(-23,9),(-23,15),(-6,15),(-6,9),(-23,9)],2.8)
        stroke([(23,9),(23,15),(6,15),(6,9),(23,9)],2.8)
        stroke([(0,-20),(0,5),(-6,-3)],3.8);stroke([(0,5),(6,-3)],3.8)
        stroke([(-19,-8),(-19,-14),(-12,-14)],2.3);stroke([(19,-8),(19,-14),(12,-14)],2.3)
    case 1:
        // A short rightward impulse: double kick plus a drawn-on arrowhead.
        stroke([(-23,0),(24,0),(10,-12)],4);stroke([(24,0),(10,12)],4)
        stroke([(-23,9),(-13,9)],2.7);stroke([(-18,-9),(-6,-9)],2.7)
        stroke([(-18,17),(-13,17)],2.0)
    case 2:
        // Two offset towers. An arc, rather than a sixth generic arrow icon.
        stroke([(-22,19),(-22,-7),(-8,-7),(-8,19)],2.8)
        stroke([(8,19),(8,1),(22,1),(22,19)],2.8)
        stroke([(-22,3),(-9,3)],2.0);stroke([(-22,11),(-9,11)],2.0);stroke([(8,10),(22,10)],2.0)
        quadratic([(-15,-12),(-8,-29),(9,-28),(16,-5)])
        stroke([(10,-8),(16,-5),(18,-13)],2.7)
    default:
        // Slanted springboard, outlined support and a rebound leaving the board.
        stroke([(-22,13),(20,1)],4)
        stroke([(-4,8),(2,20),(11,6)],2.6)
        stroke([(-18,-6),(-9,2),(4,-11),(17,-19),(7,-19)],3)
        stroke([(17,-19),(15,-9)],3)
    }
}
func marks(_ c:CGContext,_ alt:Bool) {
    rng=6210471
    let field=alt ? 0x09104E : cobalt
    rect(c,0,0,renderW,renderH,field)
    // A shadow plane and a paper tear give the floating washer a comic-print depth.
    fill(c,[(277,244),(792,111),(871,162),(816,548),(502,606),(360,502)],0x0C196D,0.82)
    let cut=ragged([(347,256),(522,185),(791,137),(811,176),(805,487),(713,513),(469,572),(366,509)])
    fill(c,cut,alt ? 0xFBD3A1 : linen)
    c.saveGState();c.addPath(path(cut));c.clip()
    fill(c,[(395,545),(855,270),(896,494),(528,621)],0xFF9C54,0.65)
    // Uninked flecks and dot-screen belong only to the non-reading stock.
    for i in 0..<980 {
        let x=325+530*rand(),y=131+448*rand()
        if (x+y>1010)||(x<457)||(y<210) {rect(c,x,y,0.7+1.6*rand(),0.45+1.1*rand(),0xAD5B37,0.12+0.13*Double(i%3))}
    }
    for y in stride(from:164.0,to:549.0,by:9.5) {
        for x in stride(from:352.0,to:817.0,by:9.5) {
            let g=(x-380)/528 + (y-155)/579
            if g>0.72 {circle(c,x,y,min(2.15,(g-0.7)*5.0),rust,0,0.28)}
        }
    }
    c.restoreGState()
    // Low-contrast field halftone concentrated away from nodes.
    for y in stride(from:146.0,to:593.0,by:12) {
        for x in stride(from:34.0,to:1166.0,by:12) {
            let left=max(0,(246-x)/250)*max(0,(y-421)/160)
            let right=max(0,(x-976)/208)*max(0,(179-y)/83)
            let g=max(left,right)
            if g>0.16 {circle(c,x,y,1.3+2.6*g,0xF4A564,0,0.17+g*0.23)}
        }
    }
    // Ink registration marks and illustrated notation, used only in the margins.
    line(c,[(33,152),(219,152),(232,152)],orange,3,0.88)
    line(c,[(33,157),(128,157)],bright,1,0.6)
    for (x,y) in [(279.0,484.0),(824,124),(768,568),(312,182)] {
        line(c,[(x-10,y),(x+10,y)],bright,1.4,0.50)
        line(c,[(x,y-10),(x,y+10)],bright,1.4,0.50)
    }
    for i in 0..<9 {
        let y=401.0+Double(i)*14
        line(c,[(36,y),(36+(i%4==0 ? 22 : 13),y)],bright,1.4,0.37)
    }
    line(c,[(36,400),(36,515)],bright,1.2,0.37)
    for i in 0..<3 {
        let x=787.0+Double(i)*14
        fill(c,[(x,117),(x+22,111),(x+10,134),(x-8,138)],orange,0.55)
    }
    // Empty tails and a solid bracket communicate the real radial routes (B1→B2).
    curve(c,[(116,330),(219,430),(286,381),(444,369)],bright,2.4,0.71,true)
    curve(c,[(866,235),(813,204),(800,228),(741,267)],bright,2.4,0.71,true)
    curve(c,[(908,274),(915,295),(911,317),(907,335)],bright,2.4,0.75,true)
    curve(c,[(827,507),(787,460),(771,474),(713,484)],bright,2.4,0.72,true)
    // Numbered pictograms sit in separate circular plates, never card boxes.
    for (i,q) in icons.enumerated() {
        circle(c,q.0+3,q.1+4,39,0x0D1C77)
        circle(c,q.0,q.1,39,alt ? 0x251A57 : 0x1632B3)
        circle(c,q.0,q.1,37.5,bright,1.7,0.80)
        for angle in [Double(i)*0.4+0.5, Double(i)*0.5+3.1] {
            let x=q.0+37*cos(angle),y=q.1+37*sin(angle)
            circle(c,x,y,2.5,orange,0,1.0)
        }
        pictogram(c,i,bright)
    }
    // Only one tactile, clean ink field underneath actual text/action.
    let strip=[(28.0,625.0),(87,622),(204,624),(323,622),(492,624),(637,622),(802,624),(961,622),
               (1172,625),(1170,742),(1140,745),(981,742),(812,747),(673,744),(512,746),(321,744),(170,745),(28,741)]
    fill(c,strip.map{($0.0+4,$0.1+6)},0x0B1551,0.66)
    fill(c,strip,linen)
    rect(c,45,641,2.5,89,rust,0.80)
    for i in 0..<8 {rect(c,919,635+Double(i)*14,2,6,rust,0.48)}
    // Small human print registration, not a series of empty dashboard rectangles.
    line(c,[(40,774),(119,774)],orange,2.1,0.87)
    line(c,[(1080,774),(1158,774)],orange,2.1,0.87)
}
func readImage(_ url:URL)->CGImage? {
    guard let src=CGImageSourceCreateWithURL(url as CFURL,nil) else{return nil}
    return CGImageSourceCreateImageAtIndex(src,0,nil)
}
func draw(_ c:CGContext,_ img:CGImage,_ x:Double,_ y:Double,_ w:Double,_ h:Double){
    c.saveGState()
    c.translateBy(x:x,y:y+h)
    c.scaleBy(x:1,y:-1)
    c.draw(img,in:CGRect(x:0,y:0,width:w,height:h))
    c.restoreGState()
}
let regular=CGFont(CGDataProvider(url:assets.appendingPathComponent("SpaceMono-Regular.ttf") as CFURL)!)!
let bold=CGFont(CGDataProvider(url:assets.appendingPathComponent("SpaceMono-Bold.ttf") as CFURL)!)!
func type(_ c:CGContext,_ s:String,_ x:Double,_ baseline:Double,_ size:Double,_ color:Int,_ weight:Bool=false,_ ui:Bool=false) {
    let f=ui ? CTFontCreateWithName("ArialMT" as CFString,size,nil) : CTFontCreateWithGraphicsFont(weight ? bold : regular,size,nil,nil)
    let at=NSAttributedString(string:s,attributes:[
        NSAttributedString.Key(rawValue:kCTFontAttributeName as String):f,
        NSAttributedString.Key(rawValue:kCTForegroundColorAttributeName as String):hex(color)
    ])
    c.saveGState();c.translateBy(x:x,y:baseline);c.scaleBy(x:1,y:-1);c.textPosition=CGPoint.zero
    CTLineDraw(CTLineCreateWithAttributedString(at),c);c.restoreGState()
}

let c=canvas(1.35);marks(c,false);png(c,assets.appendingPathComponent("Workshop-Poster.png"))
if FileManager.default.fileExists(atPath:wit.path), let poster=readImage(assets.appendingPathComponent("Workshop-Poster.png")),
   let hero=readImage(assets.appendingPathComponent("Workshop-Washer.png")) {
    let wip=canvas(1)
    draw(wip,poster,0,0,1200,800)
    draw(wip,hero,346,107,533,533)
    type(wip,"DROP IT / SERVISNÍ PLAKÁT",37,44,19,bright)
    type(wip,"DÍLNA",34,119,76,bright,true)
    type(wip,"ÚPRAVY PRO DALŠÍ PÁD",291,117,19,faded)
    type(wip,"ZŮSTATEK",856,57,17,faded)
    type(wip,"8 Cr",854,91,31,bright,true)
    line(wip,[(1036,40),(1162,40),(1171,48),(1171,98),(1036,98),(1036,40)],bright,2.5,0.8)
    type(wip,"Zpět",1051,74,24,bright,true);type(wip,"ESC",1121,73,18,orange)
    let left:[Double]=[144,954,955,906], ys:[Double]=[277,218,360,516]
    let cats=["A1 / MÍŘENÍ","B1 / MANÉVRY","B2 / MANÉVRY","C1 / RÁZ"]
    let names=["Průsvit","Boční impuls","Přeskok věže","Cílený odraz"]
    for i in 0..<4 {
        let x=left[i],y=ys[i]
        type(wip,cats[i],x,y,18,i==0 ? orange : faded)
        type(wip,names[i],x,y+36,29,bright,true)
        type(wip,i==0 ? "8 Cr · DOSTUPNÝ" : "V PLÁNU",x,y+64,18,i==0 ? orange : faded)
    }
    circle(wip,icons[0].0,icons[0].1,45,orange,3.8)
    fill(wip,[(132,294),(141,301),(132,308)],orange)
    fill(wip,[(509,551),(728,551),(721,590),(497,590)],dark)
    type(wip,"00 / PRAČKA",522,577,24,bright,true)
    type(wip,"A1 / MÍŘENÍ",62,655,17,rust)
    type(wip,"Průsvit",61,699,38,dark,true)
    type(wip,"DOSTUPNÝ",64,725,18,rust,true)
    type(wip,"Při míření ukáže spáry prvních dvou výztuh.",360,673,24,dark,false,true)
    type(wip,"Směr ani sílu pádu nemění.",360,706,24,dark,false,true)
    rect(wip,944,644,204,62,orange)
    type(wip,"Koupit za 8 Cr",956,681,22,dark,true)
    type(wip,"Enter",1006,727,18,rust)
    type(wip,"Šipky / Tab: výběr",141,780,20,bright)
    type(wip,"03 / Koncept · ne snímek Unity",479,780,18,faded)
    type(wip,"Esc / P: zpět",902,780,18,bright)
    png(wip,wit.appendingPathComponent("Workshop-Poster-WIP.png"))
}

// A second torn sheet over the same cobalt stock. No text or extra slots are
// baked here; the actual current branch supplies the connector and leaf set.
func foldout(_ c: CGContext) {
    rng=30112217
    rect(c,0,0,renderW,renderH,cobalt)
    let deck=[(31.0,210.0),(126,166),(390,134),(704,155),(752,218),(724,524),(658,585),
              (336,608),(82,582),(38,521)]
    fill(c,deck.map{($0.0+9,$0.1+10)},0x0C196D,0.84)
    let paper=ragged(deck)
    fill(c,paper,linen)
    c.saveGState();c.addPath(path(paper));c.clip()
    fill(c,[(280,626),(772,372),(813,536),(495,659)],orange,0.70)
    for i in 0..<1070 {
        let x=25+730*rand(),y=131+490*rand()
        if x>514||y>511||y<215||x<125 {rect(c,x,y,0.7+1.6*rand(),0.45+1.1*rand(),rust,0.11+0.12*Double(i%3))}
    }
    for x in stride(from:47.0,to:732.0,by:34) {
        line(c,[(x,133),(x,604)],rust,0.65,0.13)
    }
    for y in stride(from:147.0,to:598.0,by:34) {
        line(c,[(27,y),(755,y)],rust,0.65,0.13)
    }
    for i in 0..<12 {
        let x=51.0+Double(i)*15
        line(c,[(x,566),(x,566+(i%4==0 ? 13 : 7))],rust,1.0,0.35)
    }
    c.restoreGState()
    let strip=[(28.0,625.0),(87,622),(204,624),(323,622),(492,624),(637,622),(802,624),(961,622),
               (1172,625),(1170,742),(1140,745),(981,742),(812,747),(673,744),(512,746),(321,744),(170,745),(28,741)]
    fill(c,strip.map{($0.0+4,$0.1+6)},0x0B1551,0.66)
    fill(c,strip,linen)
    rect(c,45,641,2.5,89,rust,0.80)
    for i in 0..<8 {rect(c,919,635+Double(i)*14,2,6,rust,0.48)}
    line(c,[(40,774),(119,774)],orange,2.1,0.87)
    line(c,[(1080,774),(1158,774)],orange,2.1,0.87)
    for (x,y) in [(751.0,133.0),(782,585),(1143,162),(1169,593)] {
        line(c,[(x-9,y),(x+9,y)],bright,1.4,0.51)
        line(c,[(x,y-9),(x,y+9)],bright,1.4,0.51)
    }
    line(c,[(43,145),(180,145)],bright,1.5,0.65)
    line(c,[(43,151),(126,151)],orange,2.4,0.73)
}
let leaf=canvas(1.35);foldout(leaf);png(leaf,assets.appendingPathComponent("Workshop-Foldout.png"))
