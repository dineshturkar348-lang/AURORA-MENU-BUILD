#!/usr/bin/env python3
"""Restore three missing V19 symbols without replacing any other project source."""
from __future__ import annotations

import argparse
import datetime
from pathlib import Path
import re
import shutil
import sys

TWO_METHODS = '''        // AURORA V19.1: restore menu-mode support for legacy IFix builds.
        // Reflection avoids a compile-time dependency on InputLegacyModule.
        public static System.Reflection.MethodInfo MzTouchCountMethod,MzTouchGetMethod,MzTouchPhaseMethod;
        public static bool MzTouchApiChecked;
        public static void MzSetMenuMode(int mode)
        {
            MzMenuMode=mode==0?0:1;MzGestureTapCount=0;MzGestureHeld=false;
            try{PlayerPrefs.SetString("Aurora.MenuMode",MzMenuMode==0?"0":"1");}catch(Exception){}
        }
        public static void MzMenuGestureTick()
        {
            if(MzMenuMode!=0)return;
            try{
                if(!MzTouchApiChecked){
                    MzTouchApiChecked=true;
                    Type input=Type.GetType("UnityEngine.Input, UnityEngine.InputLegacyModule",false);
                    if(input==null)input=Type.GetType("UnityEngine.Input, UnityEngine.CoreModule",false);
                    Type touch=Type.GetType("UnityEngine.Touch, UnityEngine.InputLegacyModule",false);
                    if(touch==null)touch=Type.GetType("UnityEngine.Touch, UnityEngine.CoreModule",false);
                    if(input!=null){
                        MzTouchCountMethod=input.GetMethod("get_touchCount",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
                        MzTouchGetMethod=input.GetMethod("GetTouch",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
                    }
                    if(touch!=null)MzTouchPhaseMethod=touch.GetMethod("get_phase",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance);
                }
                if(MzTouchCountMethod==null||MzTouchGetMethod==null||MzTouchPhaseMethod==null)return;
                int count=Convert.ToInt32(MzTouchCountMethod.Invoke(null,null));
                if(count>=4){
                    bool began=false;
                    for(int i=0;i<count;i++){
                        object touch=MzTouchGetMethod.Invoke(null,new object[]{i});
                        if(touch!=null&&Convert.ToInt32(MzTouchPhaseMethod.Invoke(touch,null))==0){began=true;break;}
                    }
                    if(!MzGestureHeld&&began){
                        float now=Time.realtimeSinceStartup;
                        if(now-MzGestureLast>.9f)MzGestureTapCount=0;
                        MzGestureHeld=true;MzGestureLast=now;MzGestureTapCount++;
                        if(MzGestureTapCount>=3){MzOpen=!MzOpen;MzGestureTapCount=0;MzGestureHeld=false;MzDragMode=0;}
                    }
                }else MzGestureHeld=false;
            }catch(Exception){MzGestureHeld=false;}
        }
'''


def has_declaration(text: str, symbol: str) -> bool:
    return bool(re.search(r'\b(?:public|private|internal|protected)\s+static\s+[\w.<>\[\]]+\s+' + re.escape(symbol) + r'\s*(?:\(|[=;,])', text))


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument('--check', action='store_true')
    mode.add_argument('--apply', action='store_true')
    parser.add_argument('--project', default='/root/AuroraBuild/menu', help='Full menu project directory')
    args = parser.parse_args()
    project = Path(args.project)
    source = project / 'source'
    input_file = source / 'AuroraNativeInput.cs'
    scroll_file = source / 'AuroraScroll.cs'
    if not input_file.is_file() or not scroll_file.is_file():
        raise SystemExit('ERROR: project missing source/AuroraNativeInput.cs or source/AuroraScroll.cs')

    inp = input_file.read_text(encoding='utf-8')
    scr = scroll_file.read_text(encoding='utf-8')
    methods = ['MzMenuGestureTick', 'MzSetMenuMode']
    found = {n: has_declaration(inp, n) for n in methods}
    if any(found.values()) and not all(found.values()):
        raise SystemExit('ERROR: only one menu method exists. Refusing to patch partially; inspect source first.')
    needed_methods = not all(found.values())
    needed_counter = not has_declaration(scr, 'MzEnemyCounterEnabled')
    print('MzMenuGestureTick:', 'EXISTS' if found['MzMenuGestureTick'] else 'MISSING')
    print('MzSetMenuMode:', 'EXISTS' if found['MzSetMenuMode'] else 'MISSING')
    print('MzEnemyCounterEnabled:', 'EXISTS' if not needed_counter else 'MISSING')

    if needed_methods:
        anchor = '        public static float MzPressX,MzPressY;'
        if inp.count(anchor) != 1:
            raise SystemExit('ERROR: MzNativeInput.cs anchor changed; refusing risky patch')
        inp = inp.replace(anchor, anchor + '\n' + TWO_METHODS.rstrip(), 1)
    if needed_counter:
        anchor = '        public static float MzHeadChance;'
        if scr.count(anchor) != 1:
            raise SystemExit('ERROR: AuroraScroll.cs anchor changed; refusing risky patch')
        scr = scr.replace(anchor, anchor + '\n        public static bool MzEnemyCounterEnabled=true;', 1)

    if args.check:
        print('PASS: anchors verified. Run --apply to restore missing declarations.')
        return
    if not needed_methods and not needed_counter:
        print('Already patched: no changes made.')
        return
    backup = project / ('backup-v19-1-' + datetime.datetime.now().strftime('%Y%m%d_%H%M%S'))
    backup.mkdir(mode=0o700)
    if needed_methods:
        shutil.copy2(input_file, backup / input_file.name)
        input_file.write_text(inp, encoding='utf-8')
    if needed_counter:
        shutil.copy2(scroll_file, backup / scroll_file.name)
        scroll_file.write_text(scr, encoding='utf-8')
    assert has_declaration(input_file.read_text(encoding='utf-8'), 'MzMenuGestureTick')
    assert has_declaration(input_file.read_text(encoding='utf-8'), 'MzSetMenuMode')
    assert has_declaration(scroll_file.read_text(encoding='utf-8'), 'MzEnemyCounterEnabled')
    print('PATCHED: missing V19 declarations restored.')
    print('Backups:', backup)
    print('NEXT: node source/build.cjs toolchain && node source/package.cjs')


if __name__ == '__main__':
    main()
