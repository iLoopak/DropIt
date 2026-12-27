#!/usr/bin/env python3
"""Unity silently drops a source asset if its .meta identifier is malformed."""
from pathlib import Path
import re
import sys


def check(root):
    seen, errors = {}, []
    for path in sorted(root.rglob('*.meta')):
        fields = re.findall(r'^guid:[^\S\n]*([^\n]*)$', path.read_text(), re.M)
        if len(fields) != 1 or not re.fullmatch(r'[0-9a-f]{32}', fields[0]):
            errors.append(f'{path}: expected one 32-digit lowercase hexadecimal guid')
            continue
        guid = fields[0]
        if guid in seen:
            errors.append(f'{path}: duplicate of {seen[guid]}')
        seen[guid] = path
    if not seen and not errors:
        errors.append(f'{root}: no asset metadata found')
    return len(seen), errors


if __name__ == '__main__':
    root = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[1] / 'Game/Assets'
    assets, errors = check(root)
    if errors:
        sys.exit('\n'.join(errors))
    print(f'PASS {assets} unique, importable Unity asset identifiers')
