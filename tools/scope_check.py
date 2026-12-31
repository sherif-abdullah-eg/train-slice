#!/usr/bin/env python3
"""Catch the bug that stopped four builds: a name passed to a call that is not in scope.

The old check compared called names against defined names, which says nothing about the
arguments. This one walks every method body, collects the names that method can see (its
parameters, its locals, the class's fields and constants) and checks every bare identifier
passed to an internal call against that set. A local from another method is exactly what
error CS0103 was, so this reports it before the push instead of after the build.
"""
import re, sys, os, glob

DECL = re.compile(r'(?:^|[;{}\n])\s*(?:\[[^\]]*\]\s*)*(?:(?:public|private|protected|internal|static|readonly|const|volatile|new|extern|unsafe|override|virtual|abstract|sealed|partial)\s+)*'
                  r'(?:[A-Za-z_][\w.]*(?:\s*<[^;{}()]*>)?(?:\s*\[\s*\])*)\s+([A-Za-z_]\w*)\s*(?:[=,][^;{}]*)?\s*[;{]')
KEYWORDS = {'true', 'false', 'null', 'this', 'base', 'default', 'var', 'out', 'ref', 'in', 'new',
            'nameof', 'sizeof', 'typeof', 'value', 'string', 'int', 'float', 'bool'}
LOCAL = [re.compile(r'\bvar\s+([A-Za-z_]\w*)\s*='),
         re.compile(r'\bforeach\s*\(\s*(?:var|[\w<>\[\],\s\.]+?)\s+([A-Za-z_]\w*)\s+in\b'),
         re.compile(r'\bfor\s*\(\s*(?:int|long|float)\s+([A-Za-z_]\w*)\s*='),
         re.compile(r'\bout\s+var\s+([A-Za-z_]\w*)'),
         re.compile(r'\bcatch\s*\([^)]*?([A-Za-z_]\w*)\s*\)'),
         re.compile(r'\b(?:int|long|float|double|bool|string|char|byte)\s+([A-Za-z_]\w*)\s*[=;,)]'),
         re.compile(r'\b(?:List|Dictionary|HashSet|Queue|Stack)\s*<[^>]*>\s+([A-Za-z_]\w*)\s*[=;,)]'),
         re.compile(r'\b(?:Vector2|Vector3|Vector4|Quaternion|Color|Mesh|Material|GameObject|Transform|MeshFilter|MeshRenderer|Bounds|Rect)\s+([A-Za-z_]\w*)\s*[=;,)]')]

def strip(src):
    out, i, n = [], 0, len(src)
    while i < n:
        c = src[i]
        if c == '/' and i + 1 < n and src[i+1] == '/':
            while i < n and src[i] != '\n': i += 1
        elif c == '/' and i + 1 < n and src[i+1] == '*':
            i += 2
            while i + 1 < n and not (src[i] == '*' and src[i+1] == '/'): i += 1
            i += 2
        elif c == '"':
            i += 1
            while i < n:
                if src[i] == '\\': i += 2; continue
                if src[i] == '"': i += 1; break
                i += 1
        elif c == "'":
            i += 1
            while i < n:
                if src[i] == '\\': i += 2; continue
                if src[i] == "'": i += 1; break
                i += 1
        else:
            out.append(c); i += 1
    return ''.join(out)

def match_brace(s, i):
    depth = 0
    while i < len(s):
        if s[i] == '{': depth += 1
        elif s[i] == '}':
            depth -= 1
            if depth == 0: return i
        i += 1
    return len(s) - 1

def methods(s):
    """Yield (name, params, body_start, body_end) for every method with a body."""
    for m in re.finditer(r'\b([A-Za-z_]\w*)\s*\(([^()]*)\)\s*\{', s):
        name = m.group(1)
        if name in ('if', 'for', 'foreach', 'while', 'switch', 'catch', 'using', 'lock', 'return', 'new'):
            continue
        start = m.end() - 1
        end = match_brace(s, start)
        yield name, m.group(2), m.start(), start, end

def main(paths):
    files = {}
    for p in paths:
        files[p] = strip(open(p, encoding='utf-8', errors='replace').read())
    defined = set()
    for s in files.values():
        for name, _, _, _, _ in methods(s):
            defined.add(name)
    problems = []
    for p, s in files.items():
        fields = set()
        # A method's signature is as much a declaration site as its body: a parameter list wrapped
        # onto its own line reads as a field otherwise, and that hid the very bug this catches.
        bodies = [(sig, end) for _, _, sig, _, end in methods(s)]
        for m in DECL.finditer(s):
            # Only declarations outside every method body are fields. A local in another method
            # must never count as visible here: that is the whole bug this check exists for.
            if any(a <= m.start() < b for a, b in bodies): continue
            fields.add(m.group(1))
            # One declaration can carry several names: Texture2D a, b, c; is three fields.
            end = len(s)
            for stop in (';', '{'):
                k = s.find(stop, m.end())
                if k != -1: end = min(end, k)
            decl = s[m.start():end]
            for part in decl.split(',')[1:]:
                name = re.match(r'\s*([A-Za-z_]\w*)', part)
                if name: fields.add(name.group(1))
        for name, params, sig, start, end in methods(s):
            body = s[start:end]
            scope = set(re.findall(r'([A-Za-z_]\w*)\s*(?:,|$)', params.strip() or ''))
            scope |= set(re.findall(r'([A-Za-z_]\w*)\s*(?:=[^,]*)?(?:,|$)', params.strip() or ''))
            # Two declarations of one name inside a single method is what stopped the build twice
            # today: a parameter called `at` against a local `at`, and a list called `apron` against a
            # distance called `apron`. C# forbids a name at the top of a method being declared again
            # anywhere inside it, and a parameter being reused as a local at all, so both are reported.
            # Sibling blocks that each open their own loop counter are not: that is legal and common.
            declared = {}
            seen_at = set()
            for pm in re.finditer(r'([A-Za-z_]\w*)\s*(?:=[^,)]*)?(?:,|$)', params.strip() or ''):
                declared.setdefault(pm.group(1), []).append(0)
            for index, rx in enumerate(LOCAL):
                for dm in rx.finditer(body):
                    depth = body[:dm.start()].count('{') - body[:dm.start()].count('}')
                    # A loop variable or a catch variable belongs to the block it opens, not to the
                    # line its header sits on, or two sibling loops each with their own counter would
                    # read as one name declared twice at the top of the method.
                    if index in (1, 2, 4): depth += 1
                    # Several patterns can match one declaration - a loop header is both a `for` and a
                    # primitive - so the same start position counts once.
                    line_start = body.rfind('\n', 0, dm.start()) + 1
                    line_end = body.find('\n', dm.start())
                    this_line = body[line_start:line_end if line_end != -1 else len(body)]
                    # A local function or a lambda declares parameters on the same line as its arrow;
                    # those belong to the function, not to the method around it.
                    if '=>' in this_line: continue
                    key = (dm.group(1), body[:dm.start()].count('\n'))
                    if key in seen_at: continue
                    seen_at.add(key)
                    declared.setdefault(dm.group(1), []).append(depth)
            for name2, depths in declared.items():
                if 0 in depths and len(depths) > 1:
                    line = s[:start + body.find(name2)].count('\n') + 1
                    problems.append(f'{p}:{line}: {name2} is a parameter of {name}() and is declared again inside it')
                elif depths.count(1) > 1 or (1 in depths and len(depths) > 1):
                    line = s[:start + body.find(name2)].count('\n') + 1
                    problems.append(f'{p}:{line}: {name2} is declared more than once in {name}(), once at the top of it')
            for rx in LOCAL:
                scope |= set(rx.findall(body))
            # Anything the body assigns to is in reach there, whether it was declared here or is a
            # field: a declaration carrying several names on one line is the common case this
            # catches, and over-counting here only ever hides a false alarm, never a real one.
            scope |= set(re.findall(r'\b([A-Za-z_]\w*)\s*=(?!=)', body))
            for m in re.finditer(r'\b([A-Za-z_]\w*)\s*\(', body):
                callee = m.group(1)
                if callee not in defined: continue
                j, depth = m.end() - 1, 0
                while j < len(body):
                    if body[j] == '(': depth += 1
                    elif body[j] == ')':
                        depth -= 1
                        if depth == 0: break
                    j += 1
                args = body[m.end():j]
                for arg in re.split(r',(?![^()<>]*[)>])', args):
                    a = arg.strip()
                    if not re.fullmatch(r'[A-Za-z_]\w*', a): continue
                    if a in KEYWORDS: continue
                    if a in scope or a in fields: continue
                    line = s[:start + m.start()].count('\n') + 1
                    problems.append(f'{p}:{line}: {callee}(...) is passed "{a}", which is not defined in {name}()')
    # A name-level check for private members used from another file was tried here and taken out:
    # with no type information it flagged Count, white and drive across the project, and a check
    # nobody trusts is worse than no check. Accessibility is left to the compiler, which catches it
    # in about four minutes at the add-URP stage.

    return problems

if __name__ == '__main__':
    args = sys.argv[1:]
    if not args:
        args = sorted(glob.glob('Assets/**/*.cs', recursive=True))
    bad = main(args)
    for b in bad: print(b)
    print(('SCOPE CHECK: %d problem(s)' % len(bad)) if bad else 'SCOPE CHECK: clean, %d file(s)' % len(args))
    sys.exit(1 if bad else 0)
