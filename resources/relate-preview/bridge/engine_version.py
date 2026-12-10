"""Qualified CLI identity for the integration; frozen labs keep their own baseline."""
RELATE_VERSION = '1.2.0'
RELATE_VERSION_LINE = 'Relate v' + RELATE_VERSION

def qualified_relate(returncode, stdout):
    lines = stdout.splitlines()
    return returncode == 0 and bool(lines) and lines[0] == RELATE_VERSION_LINE
