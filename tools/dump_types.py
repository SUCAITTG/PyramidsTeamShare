"""Dump type/member map from a .NET assembly (Unity Mono build) using dnfile.

Usage: python dump_types.py <assembly.dll> [--full <outfile>]
"""
import sys
import collections

import dnfile


def full_name(row) -> str:
    ns = row.TypeNamespace or ""
    return f"{ns}.{row.TypeName}" if ns else row.TypeName


def main() -> int:
    path = sys.argv[1]
    pe = dnfile.dnPE(path)
    md = pe.net.mdtables

    typedefs = list(md.TypeDef)
    n_methods = len(md.MethodDef.rows)
    n_fields = len(md.Field.rows)

    by_ns = collections.Counter()
    rows = []

    for td in typedefs:
        ns = str(td.TypeNamespace or "")
        name = str(td.TypeName or "")
        m_count = len(td.MethodList or [])
        f_count = len(td.FieldList or [])
        base = ""
        try:
            ext = td.Extends
            if ext is not None:
                base = full_name(ext) if hasattr(ext, "TypeName") else str(ext)
        except Exception:
            base = ""
        by_ns[ns or "<global>"] += 1
        rows.append((ns, name, m_count, f_count, base))

    print(f"=== {path}")
    print(f"TypeDefs={len(typedefs)}  MethodDefs={n_methods}  Fields={n_fields}")
    print("\n=== namespaces by type count ===")
    for ns, c in by_ns.most_common():
        print(f"{c:5d}  {ns}")

    lines = []
    for ns, name, mc, fc, base in sorted(rows):
        prefix = f"{ns}." if ns else ""
        line = f"{prefix}{name}\t{mc}m/{fc}f" + (f"\t: {base}" if base else "")
        lines.append(line)

    if "--full" in sys.argv:
        dest = sys.argv[sys.argv.index("--full") + 1]
        with open(dest, "w", encoding="utf-8") as fh:
            fh.write(f"# {path}\n")
            fh.write(f"# TypeDefs={len(typedefs)} MethodDefs={n_methods} Fields={n_fields}\n\n")
            fh.write("\n".join(lines))
        print(f"\nfull list -> {dest}")
    else:
        for line in lines:
            print(line)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
