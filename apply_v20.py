#!/usr/bin/env python3
"""AURORA V20 UI polish for an existing, already working V19.2 project.

The script verifies exact source anchors and stages all edits before writing.
It does not replace existing license, IP verification, or gateway modules.
"""
from __future__ import annotations
import argparse
import base64
from datetime import datetime, timezone
import os
from pathlib import Path
import re
import shutil
import sys

FILES = ('Aurora.cs','AuroraScroll.cs','AuroraAppearance.cs','AuroraLicense.cs','AuroraNativeInput.cs','AuroraGameplay.cs','AuroraLanguage.cs')
ICON_IDS = {0:'eye', 1:'reticle', 2:'gamepad', 3:'tools', 5:'account'}


def change(text, old, new, label, count=1):
    found=text.count(old)
    if found==count:
        return text.replace(old,new,count)
    if found==0 and text.count(new)>=count:
        return text  # repeat installation
    raise ValueError('%s: expected %d source anchor(s); found %d' % (label,count,found))


def inject_png_icons(text, icon_dir):
    begin='            string[] data=new string[]{'
    end='            for(int i=0;i<data.Length;i++){'
    if text.count(begin)!=1 or text.count(end)!=1:
        raise ValueError('source/AuroraAppearance.cs icon data section changed')
    start=text.index(begin)+len(begin)
    stop=text.index(end,start)
    segment=text[start:stop]
    matches=list(re.finditer(r'"([A-Za-z0-9+/=]{100,})"',segment))
    if len(matches)!=9:
        raise ValueError('Expected exactly 9 Aurora icon PNGs, got %d' % len(matches))
    for i in sorted(ICON_IDS, reverse=True):
        data=(icon_dir/(ICON_IDS[i]+'.png')).read_bytes()
        if not data.startswith(b'\x89PNG\r\n\x1a\n'):
            raise ValueError('Invalid PNG icon %s' % ICON_IDS[i])
        b64=base64.b64encode(data).decode('ascii')
        m=matches[i]
        segment=segment[:m.start()]+'"'+b64+'"'+segment[m.end():]
    return text[:start]+segment+text[stop:]


def patch(src, icons):
    o={k:v for k,v in src.items()}
    # A) Rounded, reference-style sidebar symbols and consistent sizing.
    s=o['AuroraAppearance.cs']
    s=inject_png_icons(s,icons)
    o['AuroraAppearance.cs']=s
    s=o['Aurora.cs']
    s=change(s,
        'if(i==2)MzGlassGamepadIcon(x+36,sy+19,active?o:.63f*o);\n                else MzGlassUiIcon(MzGlassTabIcon(i),x+32,sy+16,41,active?o:.60f*o);',
        'MzGlassUiIcon(MzGlassTabIcon(i),x+32,sy+16,41,active?o:.86f*o);','sidebar icons')
    s=change(s,
        'if(tab==2)MzGlassGamepadIcon(x+127,y+37,o);\n            else MzGlassUiTintIcon(MzGlassTabIcon(tab),x+127,y+36,28,new Color(c.r,c.g,c.b,o));',
        'MzGlassUiTintIcon(MzGlassTabIcon(tab),x+127,y+36,28,new Color(c.r,c.g,c.b,o));','header icons')

    # B) Cards stop 10px short of the scroll thumb, taps match drawn card bounds.
    s=change(s,'MzGlassCard(x,y,314,56,selected);','MzGlassCard(x,y,298,56,selected);','main feature card')
    s=change(s,'MzGlassCard(x,y,314,56,false);','MzGlassCard(x,y,298,56,false);','target and line card',count=2)
    s=change(s,'MzRefCheck(x+267,y+13,selected);','MzRefCheck(x+257,y+13,selected);','toggle placement')
    s=change(s,'MzText(x+21,y+14,239,label);','MzText(x+21,y+14,224,label);','card label width')
    s=change(s,'MzCenter(x+186,y+13,94,28,','MzCenter(x+171,y+13,94,28,','target and line value',count=2)
    s=change(s,'MzTap(x,y,314,56)','MzTap(x,y,298,56)','feature card taps',count=3)
    # This pinched menu button must disappear in 4-finger x3 mode.
    s=change(s,'if(MzAuthorized())MzBadge();','if(MzAuthorized()&&MzMenuMode==1)MzBadge();','menu bubble visibility')
    s=change(s,
        'if(!panel&&new Rect(MzBubbleX-4,MzBubbleY-4,96,96).Contains(p))',
        'if(MzMenuMode==1&&!panel&&new Rect(MzBubbleX-4,MzBubbleY-4,96,96).Contains(p))','bubble drag prevention')

    # C) MISC contains no duplicate Autofire; Aimbot retains it.
    s=change(s,'float content=62+8*48+12;','float content=62+7*48+12;','misc content length')
    s=change(s,'            if(MzSwitch[15])content+=26;\n','', 'misc autofire status space')
    s=change(s,
        '            if(MzRowVisible(p,40,top,bottom))MzToggle(15,x,p,"Autofire");\n'
        '            p+=48;\n'
        '            if(MzSwitch[15]){if(MzRowVisible(p,26,top,bottom))MzAutoStatus(x,p);p+=26;}\n',
        '', 'misc duplicate autofire row')
    # D) Independent ESP range, shown inside the Visual/ESP page.
    s=change(s,
        'MzFov=150;MzRange=150;MzHeadChance=100;',
        'MzFov=150;MzRange=150;MzEspRange=150;'
        'try{int r;if(Int32.TryParse(PlayerPrefs.GetString("Aurora.ESP.Range.V1","150"),out r))MzEspRange=Mathf.Clamp(r,30,500);}catch(Exception){}'
        'MzHeadChance=100;', 'initialize ESP range')
    o['Aurora.cs']=s

    sc=o['AuroraScroll.cs']
    if 'public static float MzEspRange=150f;' not in sc:
        sc=change(sc,'        public static float MzHeadChance;',
        '        public static float MzHeadChance;\n        public static float MzEspRange=150f;', 'ESP range field')
    sc=change(sc,'MzTap(x,y,314,56)','MzTap(x,y,298,56)','ESP feature hitbox')
    sc=change(sc,'float content=105f+10f*rowGap+68f+extra;',
        'float content=105f+10f*rowGap+142f+extra;', 'ESP list scroll extent')
    sc=change(sc,'MzGlassCard(x,at,314,56,false);','MzGlassCard(x,at,298,56,false);','ESP dropdown card')
    sc=change(sc,'MzTap(x,at,314,56)','MzTap(x,at,298,56)','ESP dropdown tap')
    if 'if(MzRowVisible(rangeY,58,top,bottom))MzEspRangeSlider(x,rangeY);' not in sc:
        sc=change(sc,
        '                }\n            }\n            MzScrollAfter(x,y,height,content);\n        }\n        public static void MzAimList',
        '                }\n            }\n'
        '            float rangeY=y+106f+10f*rowGap+68f+extra-offset;\n'
        '            if(MzRowVisible(rangeY,58,top,bottom))MzEspRangeSlider(x,rangeY);\n'
        '            MzScrollAfter(x,y,height,content);\n        }\n        public static void MzAimList', 'ESP range row')
    method='''        // Separate visual range: does not modify Aimbot Aim Range.\n        public static void MzEspRangeSlider(float x,float y)\n        {\n            float min=30f,max=500f,value=Mathf.Clamp(MzEspRange,min,max);\n            var e=Event.current;\n            if(MzUiPaint){MzTint(.96f,.96f,.98f,MzOpenAnim);MzText(x+6,y,280,"ESP Range  "+((int)value).ToString()+" m");}\n            if(MzOpen&&e.type==EventType.MouseDown&&new Rect(x,y+24,284,33).Contains(MzPointer))MzDragMode=10;\n            if(MzDragMode==10&&(e.type==EventType.MouseDown||e.type==EventType.MouseDrag||e.type==EventType.MouseUp)){\n                value=min+Mathf.Clamp((MzPointer.x-x)/284f,0,1)*(max-min);\n                MzEspRange=value;MzNextEsp=0;\n                if(e.type==EventType.MouseUp){MzDragMode=0;PlayerPrefs.SetString("Aurora.ESP.Range.V1",((int)value).ToString());}\n                e.Use();\n            }\n            float fill=284f*(value-min)/(max-min);\n            MzTrack(x,y+38,284f,fill,MzMenuAccent.r,MzMenuAccent.g,MzMenuAccent.b);\n            MzKnob(x+fill,y+41,MzMenuAccent.r,MzMenuAccent.g,MzMenuAccent.b);\n        }\n'''
    if 'public static void MzEspRangeSlider(float x,float y)' not in sc:
        sc=change(sc,'        public static void MzAimList(float x,float y)',method+'        public static void MzAimList(float x,float y)','ESP slider helper')
    o['AuroraScroll.cs']=sc

    gp=o['AuroraGameplay.cs']
    gp=change(gp,'if(!MzFinite(distance)||distance>MzRange)continue;',
        'if(!MzFinite(distance)||distance>MzEspRange)continue;','independent ESP sampling distance')
    o['AuroraGameplay.cs']=gp

    # E) Badge tap unavailable in gesture mode, even after closing the menu.
    ni=o['AuroraNativeInput.cs']
    ni=change(ni,'bool badge=new Rect(MzBubbleX-4,MzBubbleY-4,96,96).Contains(MzPointer);',
        'bool badge=MzMenuMode==1&&new Rect(MzBubbleX-4,MzBubbleY-4,96,96).Contains(MzPointer);', 'native badge hitbox')
    o['AuroraNativeInput.cs']=ni

    # F) Version label and smaller Account top gap. Keep credential code untouched.
    li=o['AuroraLicense.cs']
    li=change(li,'"This build is version 1.3.0"','"This build is version 1.4.0"','account build version')
    li=change(li,'row=y+289-offset;', 'row=y+276-offset;','language section position')
    li=change(li,'row=y+341+i*40-offset;', 'row=y+328+i*40-offset;','expanded language options position')
    # Ignore the line if V12 had already removed its dropdown chevron.
    li=li.replace('            MzChevron(x+286,y+15,MzChooseLanguage);\n','')
    o['AuroraLicense.cs']=li
    lg=o['AuroraLanguage.cs']
    lg=lg.replace('This build is version 1.3.0','This build is version 1.4.0')
    lg=lg.replace('1.3.0','1.4.0')
    o['AuroraLanguage.cs']=lg
    # Verify all expected output properties before caller writes anything.
    assert 'MzGlassUiIcon(MzGlassTabIcon(i),x+32' in o['Aurora.cs']
    assert 'MzEspRangeSlider(x,rangeY)' in o['AuroraScroll.cs']
    assert 'if(!MzFinite(distance)||distance>MzEspRange)continue;' in o['AuroraGameplay.cs']
    assert 'MzToggle(15,x,p,"Autofire")' not in o['Aurora.cs']
    assert '"Auto Fire"' in o['Aurora.cs']
    assert 'MzBadge();' in o['Aurora.cs']
    return o


def main():
    ap=argparse.ArgumentParser(description=__doc__)
    opts=ap.add_mutually_exclusive_group(required=True)
    opts.add_argument('--check',action='store_true')
    opts.add_argument('--apply',action='store_true')
    ap.add_argument('--project',default='/root/AuroraBuild/menu')
    args=ap.parse_args()
    root=Path(args.project).resolve()
    folder=root/'source'
    script=Path(__file__).resolve().parent
    icons=script/'v20_icons'
    old={}
    for name in FILES:
        path=folder/name
        if not path.is_file():
            sys.exit('ERROR: missing '+str(path))
        old[name]=path.read_text('utf-8')
    try:
        new=patch(old,icons)
    except (ValueError,AssertionError,FileNotFoundError) as exc:
        sys.exit('STOP: source version differs or icon missing: '+str(exc))
    edited=[name for name in FILES if new[name]!=old[name]]
    print('PASS: V19.2 source anchors and V20 UI changes checked.')
    print('Changed:',', '.join(edited) if edited else 'none')
    if args.check:return
    if not edited:return
    backup=root/('backup-v20-'+datetime.now(timezone.utc).strftime('%Y%m%d_%H%M%S'))
    backup.mkdir(mode=0o700)
    for name in edited:shutil.copy2(folder/name,backup/name)
    for name in edited:
        target=folder/name
        temp=target.with_suffix('.cs.v20tmp')
        temp.write_text(new[name],encoding='utf-8')
        temp.replace(target)
    print('APPLIED: V20. Original files backed up to',backup)
    print('NEXT: node source/build.cjs toolchain && node source/package.cjs')

if __name__=='__main__':main()
