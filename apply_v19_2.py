#!/usr/bin/env python3
"""AURORA V19.2: eliminate C# array initializer ldtoken unsupported by IFix.

Patch only two UI methods: MzPanel and MzEspList. No license, proxy or
protection logic is touched. Supports --check and --apply.
"""
import argparse
import datetime
from pathlib import Path
import shutil
import sys

TAB_PAIR = '''            int[] tabs={0,1,2,3,4};
            int[] icons={1,0,2,3,5};'''
TAB_REPLACE = '''            // Avoid C# static data initializers: IFix cannot translate ldtoken.
            // The tab index itself is 0..4; icons are computed individually.''' 
ACTIVE_OLD = 'float sy=y+18+i*94;bool active=MzTab==tabs[i];'
ACTIVE_NEW = 'float sy=y+18+i*94;bool active=MzTab==i;'
ICON_OLD = 'else MzGlassUiIcon(icons[i],x+32,sy+16,41,active?o:.60f*o);'
ICON_NEW = 'else MzGlassUiIcon(MzGlassTabIcon(i),x+32,sy+16,41,active?o:.60f*o);'
TAP_OLD = 'if(MzTap(x+7,sy-6,94,87)){MzTab=tabs[i];MzDragged=false;}'
TAP_NEW = 'if(MzTap(x+7,sy-6,94,87)){MzTab=i;MzDragged=false;}'
HEADER_OLD = 'else MzGlassUiTintIcon(icons[tab],x+127,y+36,28,new Color(c.r,c.g,c.b,o));'
HEADER_NEW = 'else MzGlassUiTintIcon(MzGlassTabIcon(tab),x+127,y+36,28,new Color(c.r,c.g,c.b,o));'
METHOD_ANCHOR = '        public static void MzPanel()'
METHOD_ADD = '''        // Equivalent to the old 5-element icon array without ldtoken/InitializeArray.
        public static int MzGlassTabIcon(int tab)
        {
            return tab==0?1:tab==1?0:tab==2?2:tab==3?3:5;
        }
'''
ESP_IDS_OLD = '            int[] ids={1,10,7,4,5,6,2,3,8,9};'
ESP_IDS_NEW = '''            // IFix-safe equivalent of the 10-element feature ID array.
            // Avoid a compiled static initializer (ldtoken/RuntimeHelpers).
            // Preserve the original feature order and corresponding labels.'''
ESP_LOOP_OLD = 'for(int i=0;i<ids.Length;i++){'
ESP_LOOP_NEW = 'for(int i=0;i<10;i++){'
ESP_CALL_OLD = 'MzGlassEspSwitch(ids[i],x,at,names[i]);'
ESP_CALL_NEW = 'MzGlassEspSwitch(MzGlassEspFeatureId(i),x,at,names[i]);'
ESP_COUNT_OLD = 'ids.Length*rowGap'
ESP_COUNT_NEW = '10*rowGap'
ESP_METHOD_ANCHOR = '        public static void MzEspList(float x,float y)'
ESP_METHOD_ADD = '''        public static int MzGlassEspFeatureId(int index)
        {
            return index==0?1:index==1?10:index==2?7:index==3?4:
                index==4?5:index==5?6:index==6?2:index==7?3:index==8?8:9;
        }
'''


def safe_replace(text, old, new, title):
    count = text.count(old)
    if count == 1:
        return text.replace(old, new, 1), 'CHANGE: '+title
    if count == 0 and new in text:
        return text, 'EXISTS: '+title
    raise RuntimeError('%s: found %s old and %s replacement matches; source differs, aborting.' % (title,count,text.count(new)))


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    action = ap.add_mutually_exclusive_group(required=True)
    action.add_argument('--check', action='store_true')
    action.add_argument('--apply', action='store_true')
    ap.add_argument('--project', default='/root/AuroraBuild/menu')
    a = ap.parse_args()
    project = Path(a.project).resolve()
    path1 = project/'source'/'Aurora.cs'
    path2 = project/'source'/'AuroraScroll.cs'
    if not path1.is_file() or not path2.is_file():
        sys.exit('ERROR: expected source/Aurora.cs and source/AuroraScroll.cs')
    old1=path1.read_text(encoding='utf-8')
    old2=path2.read_text(encoding='utf-8')
    new1,new2=old1,old2
    results=[]
    try:
        for old,new,title in [
            (TAB_PAIR,TAB_REPLACE,'menu fixed-size tab arrays'),
            (ACTIVE_OLD,ACTIVE_NEW,'selected tab comparison'),
            (ICON_OLD,ICON_NEW,'sidebar icon mapping'),
            (TAP_OLD,TAP_NEW,'sidebar input tab mapping'),
            (HEADER_OLD,HEADER_NEW,'header icon mapping'),
        ]:
            new1,msg=safe_replace(new1,old,new,title)
            results.append(msg)
        if 'public static int MzGlassTabIcon(int tab)' in new1:
            results.append('EXISTS: menu icon helper')
        else:
            new1,msg=safe_replace(new1,METHOD_ANCHOR,METHOD_ADD+METHOD_ANCHOR,'menu icon helper')
            results.append(msg)
        for old,new,title in [
            (ESP_IDS_OLD,ESP_IDS_NEW,'ESP feature ID array'),
            (ESP_LOOP_OLD,ESP_LOOP_NEW,'ESP iteration count'),
            (ESP_CALL_OLD,ESP_CALL_NEW,'ESP feature ID mapping'),
                    ]:
            new2,msg=safe_replace(new2,old,new,title)
            results.append(msg)
        if 'public static int MzGlassEspFeatureId(int index)' in new2:
            results.append('EXISTS: ESP feature helper')
        else:
            new2,msg=safe_replace(new2,ESP_METHOD_ANCHOR,ESP_METHOD_ADD+ESP_METHOD_ANCHOR,'ESP feature helper')
            results.append(msg)
        # The option row and dropdown offset both used ids.Length.
        count = new2.count(ESP_COUNT_OLD)
        if count == 2:
            new2 = new2.replace(ESP_COUNT_OLD, ESP_COUNT_NEW)
            results.append('CHANGE: ESP list dimensions (2)')
        elif count == 0 and new2.count(ESP_COUNT_NEW) >= 2:
            results.append('EXISTS: ESP list dimensions (2)')
        else:
            raise RuntimeError('ESP list dimensions: expected 2 old entries or 2 new entries')
        if 'ids.Length' in new2 or 'tabs[i]' in new1 or 'icons[tab]' in new1 or 'icons[i]' in new1:
            raise RuntimeError('Found unconverted old array access, refusing partial fix')
        if 'int[] tabs=' in new1 or 'int[] icons=' in new1 or 'int[] ids=' in new2:
            raise RuntimeError('Found old array declarations, refusing partial fix')
    except RuntimeError as exc:
        sys.exit('ERROR: '+str(exc))
    for line in results:
        print(line)
    print('PASS: expected V19 array-init anchors and IFix-safe replacements checked.')
    if a.check:
        return
    if new1==old1 and new2==old2:
        print('Already applied, no modifications.')
        return
    backup=project/('backup-v19-2-'+datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%d_%H%M%S'))
    backup.mkdir(mode=0o700)
    for p,old,new in [(path1,old1,new1),(path2,old2,new2)]:
        if old!=new:
            shutil.copy2(p,backup/p.name)
            p.write_text(new,encoding='utf-8')
    print('PATCHED: V19.2 IFix-safe UI array access. Backup:', backup)
    print('NEXT: node source/build.cjs toolchain && node source/package.cjs')


if __name__ == '__main__':
    main()
