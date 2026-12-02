using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

class QMenuPatch {
    static readonly byte[] Original = {0xbe,1,0,0,0};
    static readonly byte[] Patched = {0x6a,1,0x5e,0xeb,0x0a};
    static readonly Regex Line = new Regex(@"^\s*([0-9a-f]+):\s+(?:[0-9a-f]{2}\s+)+([a-z][^\r\n]*)$");
    static readonly Regex Address = new Regex(@"\b0x([0-9a-f]+) <poll_merged\+");
    static long Destination(string instruction, string opcode) {
        if (!instruction.StartsWith(opcode + " ")) return -1;
        var match = Address.Match(instruction);
        return match.Success ? Convert.ToInt64(match.Groups[1].Value,16) : -1;
    }
    static SortedDictionary<long,string> Disassemble(string tool, string file) {
        var result = new SortedDictionary<long,string>();
        var info = new ProcessStartInfo(tool, "-d --disassemble-symbols=poll_merged \"" + file + "\"");
        info.UseShellExecute = false;
        info.RedirectStandardOutput = true;
        info.CreateNoWindow = true;
        using (var proc = Process.Start(info)) {
            string line;
            while ((line = proc.StandardOutput.ReadLine()) != null) {
                var m = Line.Match(line);
                if (m.Success) result.Add(Convert.ToInt64(m.Groups[1].Value,16),
                    Regex.Replace(m.Groups[2].Value.Trim(), @"\s+", " "));
            }
            proc.WaitForExit();
            if (proc.ExitCode != 0) throw new IOException("Cannot inspect the input function.");
        }
        return result;
    }
    static long Locate(SortedDictionary<long,string> code) {
        Func<long,string> at = address => code.ContainsKey(address) ? code[address] : "";
        var matches = new List<long>();
        foreach (var ins in code) {
            if (ins.Value != "testb $0x40, %sil") continue;
            long p = Destination(at(ins.Key+4),"jne");
            if (p < 0 || !at(p+5).StartsWith("callq ") || !at(p+5).EndsWith("<menu_cursor_shortcut>")) continue;
            if (at(p+10) != "testl %eax, %eax" || at(p+12) != "cmovel %eax, %esi" || at(p+15) != "movl %esi, %edx") continue;
            long next = Destination(at(p+17),"jmp");
            if (next < 0 || !at(next).StartsWith("leaq ") || !at(next).EndsWith(", %r15") ||
                at(next+8) != "movq %r15, %rcx" || !at(next+11).StartsWith("callq ") || !at(next+11).EndsWith("<mouse_camera>")) continue;
            matches.Add(p);
        }
        if (matches.Count != 1) throw new IOException("Unrecognized or ambiguous Q-menu code. No patch applied.");
        return matches[0];
    }
    static long FileOffset(BinaryReader reader, long address) {
        var s = reader.BaseStream;
        s.Position = 60;
        s.Position = reader.ReadInt32();
        if (reader.ReadUInt32()!=0x4550 || reader.ReadUInt16()!=0x8664) throw new IOException("Expected a Windows x64 executable.");
        int n = reader.ReadUInt16();
        s.Position += 12;
        int optionalSize = reader.ReadUInt16();
        s.Position += 2;
        long opt = s.Position;
        if (reader.ReadUInt16()!=0x20b) throw new IOException("Unknown executable format.");
        s.Position = opt+24;
        long rva = address-reader.ReadInt64();
        for (int i=0;i<n;i++) {
            s.Position=opt+optionalSize+40*i+8;
            uint size=reader.ReadUInt32(), start=reader.ReadUInt32(), rawSize=reader.ReadUInt32(), raw=reader.ReadUInt32();
            s.Position+=12;
            uint flags=reader.ReadUInt32();
            long delta=rva-start;
            if ((flags & 0x20000000)!=0 && delta>=0 && delta+5<=Math.Min(size,rawSize) && raw+delta+5<=s.Length) return raw+delta;
        }
        throw new IOException("Input code outside the expected section.");
    }
    static string Apply() {
        string root=AppDomain.CurrentDomain.BaseDirectory, game=Path.Combine(root,"totk.exe");
        string tool=Path.Combine(root,@"build-kit\llvm\bin\llvm-objdump.exe");
        if (!File.Exists(game) || !File.Exists(tool)) throw new IOException("Extract beside totk.exe in an installation containing the LLVM build kit.");
        string tmp=Path.Combine(root,Guid.NewGuid().ToString("N")+".tmp");
        string backup=game+".qmenu-original.bak";
        using (var guard=new FileStream(game,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)) {
            var code=Disassemble(tool,game);
            long address=Locate(code);
            var reader=new BinaryReader(guard);
            long offset=FileOffset(reader,address);
            guard.Position=offset;
            byte[] before=reader.ReadBytes(5);
            if (before.SequenceEqual(Patched)) return "Already patched.";
            if (!before.SequenceEqual(Original)) throw new IOException("Q-menu instructions have changed. No patch applied.");
            if (File.Exists(backup)) backup=game+".qmenu-"+Guid.NewGuid().ToString("N")+".bak";
            try {
                using (var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)) {
                    guard.Position=0;
                    guard.CopyTo(output);
                    output.Position=offset;
                    output.Write(Patched,0,Patched.Length);
                }
                var after=Disassemble(tool,tmp);
                if (Locate(after)!=address || Destination(after[address+3],"jmp")!=address+15) throw new IOException("Verification failed.");
                File.Replace(tmp,game,backup);
                return "Installed. Start totk.exe normally. Backup: "+Path.GetFileName(backup);
            } finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
    }
    static int Main() {
        int status=0;
        try { Console.WriteLine(Apply()); }
        catch (Exception e) { Console.WriteLine(e.Message); status=1; }
        if (!Console.IsInputRedirected) { Console.WriteLine("Press Enter to close."); Console.ReadLine(); }
        return status;
    }
}
